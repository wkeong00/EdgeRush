using System;
using System.IO;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EdgeRush.EditorTools
{
    /// <summary>Exercise real callback routing and game screens without requesting network ads.</summary>
    public sealed class AdCallbackChecks
    {
        sealed class Provider : IAdProvider
        {
            public string Name => "CallbackProbe";
            public AdCallbacks Last;
            public Action<AdCallbacks> DuringShow;
            public bool Disposed, HoldDaily;
            public int InitCount, LoadCount, ClearCount;
            public Action<bool, string> FinishInit, FinishLoad;
            public void Initialize(Action<bool, string> done) { InitCount++; FinishInit = done; }
            public bool IsReady(AdPlacement placement) => !Disposed && (!HoldDaily || placement != AdPlacement.DailyBonus);
            public void Load(AdPlacement placement, Action<bool, string> done) { LoadCount++; FinishLoad = done; }
            public void Clear(AdPlacement placement) { ClearCount++; }
            public void Show(AdPlacement placement, AdCallbacks callbacks)
            {
                Last = callbacks;
                callbacks.Opened();
                callbacks.Impression();
                DuringShow?.Invoke(callbacks);
            }
            public void Dispose() => Disposed = true;
        }

        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly Provider _provider = new Provider();
        readonly GameApp _app = GameApp.I;
        AdManager _ads;
        int _checks;

        [MenuItem("EdgeRush/Checks/Rewarded Ad Callback Order")]
        public static void Run()
        {
            if (!Application.isPlaying || GameApp.I == null || GameApp.I.State != GameState.Menu ||
                GameApp.I.Ads == null || GameApp.I.Ads.IsShowing || GameApp.I.Ads.ProviderName != "MockRewarded" ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-edgeRushVerification") < 0)
                throw new InvalidOperationException("Requires isolated -edgeRushVerification Play Mode at an idle Mock menu.");
            new AdCallbackChecks().Verify();
        }

        void Verify()
        {
            var originalAds = _app.Ads;
            var originalSaver = _app.Saver;
            var originalSummary = _app.LastSummary;
            int sessionRuns = _app.SessionRuns;
            bool doubled = _app.DoubleCoinsUsed;
            string runId = _app.RunId;
            var probe = new GameObject("AdCallbackChecks");
            try
            {
                var path = Path.Combine(Application.dataPath, "../Temp/VerificationSave", Guid.NewGuid().ToString("N"));
                _app.Saver = new SaveSystem(path, "");
                _app.Saver.Load();
                _app.Save.tutorialCompleted = true;
                _app.Save.completedRuns = AdConfiguration.NewPlayerCompletedRuns;
                _ads = probe.AddComponent<AdManager>();
                _ads.Init();
                Field<IAdProvider>(_ads, "_provider").Dispose();
                Set(_ads, "_provider", _provider);
                _app.Ads = _ads;
                _app.EnterMenu();

                CheckOrders();
                CheckInterleavedShows();
                CheckRevive();
                CheckDouble();
                CheckDailyAndGarage();
                CheckLoadRecovery();
                CheckDisposal(probe);
                Debug.Log("[Checks] Rewarded ad callback order passed (" + _checks + " assertions).");
            }
            finally
            {
                if (probe != null) UnityEngine.Object.DestroyImmediate(probe);
                typeof(AdManager).GetProperty(nameof(AdManager.I)).SetValue(null, originalAds);
                _app.Ads = originalAds;
                _app.Saver = originalSaver;
                _app.SessionRuns = sessionRuns;
                _app.DoubleCoinsUsed = doubled;
                _app.LastSummary = originalSummary;
                typeof(GameApp).GetProperty(nameof(GameApp.RunId)).SetValue(_app, runId);
                _app.EnterMenu();
            }
        }

        void Ready()
        {
            Set(_ads, "_lastShownAt", -999f);
            _provider.Last = null;
        }

        void CheckOrders()
        {
            int rewards = 0, closes = 0, cancelled = 0;
            bool earnedAtClose = false;
            AdCompletionGuard Show()
            {
                Ready();
                return _ads.Show(AdPlacement.DailyBonus, earned => { earnedAtClose = earned; closes++; },
                    id => rewards++, () => cancelled++);
            }
            var guard = Show();
            var ad = _provider.Last;
            ad.Reward(); ad.Reward();
            Require(rewards == 1 && closes == 0 && _ads.IsShowing && Ducked, "reward alone keeps presentation active");
            ad.Closed(); ad.Closed(); ad.Failed("after-reward");
            Require(earnedAtClose && closes == 1 && cancelled == 0 && guard.Rewarded && !Ducked, "reward then close once");

            guard = Show();
            ad = _provider.Last;
            ad.Closed(); ad.Closed();
            Require(!earnedAtClose && closes == 2 && !_ads.IsShowing && !Ducked, "native close is not a grant");
            ad.Reward(); ad.Reward();
            Require(guard.Rewarded && rewards == 2 && closes == 2 && _app.Save.totalAdViews == 2, "late reward once");

            guard = Show();
            ad = _provider.Last;
            ad.Failed("before-reward"); ad.Reward(); ad.Closed(); ad.Failed("duplicate");
            Require(guard.Cancelled && !earnedAtClose && rewards == 2 && closes == 3 && cancelled == 1, "failure is final");

            guard = Show();
            ad = _provider.Last;
            ad.Reward(); ad.Failed("after-reward"); ad.Closed();
            Require(guard.Rewarded && !guard.Cancelled && earnedAtClose && rewards == 3 && closes == 4 && cancelled == 1,
                "failure cannot revoke reward");

            guard = Show();
            ad = _provider.Last;
            ad.Skipped(); ad.Reward(); ad.Closed();
            Require(guard.Cancelled && !earnedAtClose && rewards == 3 && closes == 5 && cancelled == 2, "explicit skip seals eligibility");

            guard = Show();
            ad = _provider.Last;
            Call(_ads, "OnApplicationPause", true);
            _ads.RecoverAfterReturn();
            Require(_ads.IsShowing && Ducked, "no recovery while paused");
            Call(_ads, "OnApplicationPause", false);
            _ads.RecoverAfterReturn(); ad.Reward(); ad.Closed();
            Require(guard.Cancelled && rewards == 3 && closes == 6 && cancelled == 3 && !Ducked, "manual recovery seals old show");

            guard = Show();
            ad = _provider.Last;
            var thread = new Thread(() => { ad.Closed(); ad.Reward(); ad.Reward(); });
            thread.Start();
            if (!thread.Join(2000)) throw new TimeoutException("Worker did not return");
            Require(!guard.Closed && !guard.Rewarded, "worker callbacks wait for main thread");
            Call(_ads, "Update");
            Require(guard.Closed && guard.Rewarded && closes == 7 && rewards == 4, "main thread drains callbacks in order");
        }

        void CheckInterleavedShows()
        {
            Ready();
            string firstId = null, secondId = null;
            int firstCount = 0, secondCount = 0;
            _ads.Show(AdPlacement.DailyBonus, null, id => { firstId = id; firstCount++; });
            var a = _provider.Last;
            a.Closed();
            Require(!_ads.Available(AdPlacement.SkinUnlock), "cooldown spans placements");
            Ready();
            _ads.Show(AdPlacement.DailyBonus, null, id => { secondId = id; secondCount++; });
            var b = _provider.Last;
            var denied = _ads.Show(AdPlacement.SkinUnlock, null);
            Require(denied.Cancelled && denied.Closed && _provider.Last == b, "reject concurrent request");
            a.Reward(); a.Closed(); a.Failed("old"); a.Reward();
            Require(_ads.IsShowing && Ducked && firstCount == 1 && secondCount == 0, "A cannot close, reward or unduck B");
            b.Reward(); b.Closed();
            Require(!Ducked && secondCount == 1 && firstId != secondId, "separate identities for consecutive shows");
        }

        void Offer(int coins = 0)
        {
            _app.EnterMenu();
            Ready();
            _app.StartRun();
            typeof(RunSession).GetProperty(nameof(RunSession.Coins)).SetValue(_app.Run, coins);
            Call(_app.Run, "Crash", (object)null);
            Set(_app, "_crashTimer", -1f);
            Call(_app, "TickCrash");
            Require(_app.State == GameState.ReviveOffer && _app.UI.Revive.Visible, "offer after crash");
        }

        void CheckRevive()
        {
            Offer();
            string key = "run:" + _app.RunId + ":revive";
            var screen = _app.UI.Revive;
            var watch = Field<Button>(screen, "_adButton");
            watch.onClick.Invoke();
            var ad = _provider.Last;
            ad.Closed();
            Require(screen.Visible && !watch.interactable && Field<Coroutine>(screen, "_tickRoutine") == null,
                "waiting has no countdown or second watch");
            _app.WatchReviveAd();
            Require(_provider.Last == ad && _app.State == GameState.ReviveOffer, "no reentry");
            ad.Reward(); ad.Reward(); ad.Closed();
            Require(_app.Run.Revived && !_app.Run.Crashed && !screen.Visible && _app.State == GameState.Countdown,
                "delayed reward resumes original offer");
            Require(Progression.HasReceipt(Reload(), key), "revive persisted");

            Offer();
            key = "run:" + _app.RunId + ":revive";
            _app.WatchReviveAd();
            ad = _provider.Last;
            ad.Closed();
            var leave = Field<Text>(screen, "_declineLabel").GetComponentInParent<Button>();
            Require(leave.interactable && leave.gameObject.activeInHierarchy, "results button is reachable");
            leave.onClick.Invoke();
            ad.Reward();
            Require(_app.State == GameState.Results && !_app.Run.Revived && !Progression.HasReceipt(_app.Save, key),
                "leaving cancels the pending revive");

            Offer();
            key = "run:" + _app.RunId + ":revive";
            _app.WatchReviveAd();
            ad = _provider.Last;
            ad.Closed();
            _app.RestartRun();
            ad.Reward();
            Require(_app.State == GameState.Countdown && !_app.Run.Revived && !Progression.HasReceipt(_app.Save, key),
                "no stale revive in next run");

            Offer();
            _provider.DuringShow = callbacks => { callbacks.Closed(); callbacks.Reward(); };
            _app.WatchReviveAd();
            _provider.DuringShow = null;
            Require(_app.Run.Revived && !_ads.IsShowing && Field<AdCompletionGuard>(_app, "_reviveAd") == null,
                "synchronous completion cannot leave a pending guard");

            Offer();
            _app.WatchReviveAd();
            ad = _provider.Last;
            ad.Closed(); ad.Failed("no-reward"); ad.Reward();
            Require(_app.State == GameState.Results && !_app.Run.Revived, "failure after close resolves the offer");

            Offer();
            _app.WatchReviveAd();
            _provider.Last.Skipped();
            Require(_app.State == GameState.Results && !screen.Visible, "explicit skip proceeds to results");
        }

        AdCallbacks CloseDouble(int coins)
        {
            Offer(coins);
            _app.DeclineRevive();
            _app.WatchDoubleCoins();
            var ad = _provider.Last;
            ad.Closed();
            return ad;
        }

        void CheckDouble()
        {
            int start = _app.Save.coins;
            var ad = CloseDouble(7);
            var screen = _app.UI.Results;
            Require(!_app.DoubleCoinsUsed && _app.Save.coins == start + 7, "only base coins on close");
            ad.Reward(); ad.Reward();
            Require(_app.DoubleCoinsUsed && Field<Text>(screen, "_coins").text == "+14" &&
                !Field<Button>(screen, "_doubleButton").interactable, "current results reflect bonus once");
            Require(Reload().coins == start + 14, "double persisted");

            ad = CloseDouble(4);
            _app.QuitToMenu();
            ad.Reward();
            Require(_app.Save.coins == start + 22 && WalletMatches(), "late double updates visible menu");

            ad = CloseDouble(3);
            string oldKey = "run:" + _app.RunId + ":double";
            Offer(5);
            _app.DeclineRevive();
            ad.Reward(); ad.Reward();
            Require(_app.State == GameState.Results && !_app.DoubleCoinsUsed && Field<Text>(screen, "_coins").text == "+5",
                "old bonus cannot mark newer results");
            var saved = Reload();
            Require(saved.coins == start + 33 && Progression.HasReceipt(saved, oldKey), "only captured bonus committed once");
        }

        void CheckDailyAndGarage()
        {
            _app.EnterMenu();
            int before = _app.Save.coins;
            var daily = _app.UI.Daily;
            Ready();
            daily.Show(true);
            _app.WatchDailyAd();
            _provider.Last.Closed();
            _provider.Last.Reward(); _provider.Last.Reward();
            Require(Field<Text>(daily, "_adLabel").text.Contains((Tuning.DailyAdMax - 1) + " LEFT"), "daily counter refreshed");
            Ready();
            _app.WatchDailyAd();
            _provider.Last.Closed();
            daily.Hide(true);
            _provider.Last.Reward();
            var saved = Reload();
            Require(!daily.Visible && WalletMatches() && saved.dailyAdCount == 2 && saved.coins == before + 2 * Tuning.DailyAdCoins,
                "daily reward survives navigation and reload");

            var garage = _app.UI.Garage;
            garage.OpenOn("ghost");
            garage.Show(true);
            var button = Field<Button>(garage, "_adProgressButton");
            for (int n = 1; n <= Tuning.SkinAdCount; ++n)
            {
                Ready();
                garage.Refresh();
                Require(button.interactable && button.gameObject.activeInHierarchy, "skin watch available " + n);
                button.onClick.Invoke();
                _provider.Last.Closed();
                _provider.Last.Reward(); _provider.Last.Reward();
                Require(_app.Save.adSkinProgress == n, "single skin progress " + n);
                if (n < Tuning.SkinAdCount)
                    Require(Field<Text>(garage, "_progressLabel").text.StartsWith(n + " / "), "updated skin label " + n);
            }
            saved = Reload();
            Require(saved.Owns("ghost") && saved.selectedSkin == "ghost" && !button.gameObject.activeSelf,
                "final skin reward unlocks, equips and persists");
            garage.Hide(true);
        }

        void CheckLoadRecovery()
        {
            Ready();
            const AdPlacement daily = AdPlacement.DailyBonus;
            var state = Field<System.Collections.IDictionary>(_ads, "_loads")[daily];
            Set(state, "retryAt", -1f);
            _provider.HoldDaily = true;
            typeof(AdManager).GetProperty(nameof(AdManager.Initialized)).SetValue(_ads, false);
            Set(_ads, "_initAttempts", 0);
            void Tick() => Call(_ads, "Update");
            void AdvanceInit() { Set(_ads, "_initRetryAt", -1f); Tick(); }
            void AdvanceLoad() { Set(state, "retryAt", -1f); Tick(); }

            AdvanceInit();
            var expiredInit = _provider.FinishInit;
            Set(_ads, "_initStarted", -100f);
            Tick(); Tick();
            Require(_provider.InitCount == 1 && !_ads.Initialized, "init timeout backs off");
            for (int attempt = 2; attempt <= 4; attempt++)
            {
                AdvanceInit();
                expiredInit(true, null);
                Require(!_ads.Initialized && _ads.UnavailableReason(daily) == "CONNECTING ADS" &&
                    _provider.InitCount == attempt, "ignore expired init during attempt " + attempt);
                _provider.FinishInit(false, "offline");
            }
            var lastInit = _provider.FinishInit;
            float retryAt = Field<float>(_ads, "_initRetryAt");
            AdvanceInit();
            Require(_provider.InitCount == 4 && _ads.UnavailableReason(daily) == "AD INITIALIZATION FAILED",
                "init retry limit");
            Set(_ads, "_initRetryAt", retryAt);
            Call(_ads, "OnApplicationFocus", false);
            Call(_ads, "OnApplicationPause", true);
            Call(_ads, "OnApplicationFocus", true);
            Require(_ads.UnavailableReason(daily) == "AD INITIALIZATION FAILED", "still paused");
            Call(_ads, "OnApplicationPause", false);
            Tick();
            Require(_provider.InitCount == 4 && _ads.UnavailableReason(daily) == "CONNECTING ADS", "return respects init backoff");
            AdvanceInit();
            lastInit(true, null);
            Require(!_ads.Initialized && _provider.InitCount == 5, "old init cannot win after return");
            _provider.FinishInit(true, null);
            Require(_ads.Initialized && _provider.LoadCount == 1 && _ads.Available(AdPlacement.SkinUnlock),
                "only missing placement loaded");
            var expiredLoad = _provider.FinishLoad;
            Set(state, "started", -100f);
            Tick(); Tick();
            Require(_provider.ClearCount == 1 && _provider.LoadCount == 1, "timeout clears once and backs off");
            for (int attempt = 2; attempt <= 4; attempt++)
            {
                AdvanceLoad();
                expiredLoad(true, null);
                Require(Field<bool>(state, "pending") && _ads.UnavailableReason(daily) == "LOADING AD" &&
                    _provider.LoadCount == attempt, "ignore expired load during attempt " + attempt);
                _provider.FinishLoad(false, "no_fill");
            }
            var lastLoad = _provider.FinishLoad;
            retryAt = Field<float>(state, "retryAt");
            Call(_ads, "OnApplicationFocus", true);
            AdvanceLoad();
            Require(_provider.LoadCount == 4 && _ads.UnavailableReason(daily) == "AD UNAVAILABLE", "no repeat without return");
            Set(state, "retryAt", retryAt);
            Call(_ads, "OnApplicationFocus", false);
            Call(_ads, "OnApplicationFocus", true);
            Tick();
            Require(_provider.LoadCount == 4 && _ads.UnavailableReason(daily) == "LOADING AD", "return respects load backoff");
            AdvanceLoad();
            lastLoad(false, "stale");
            Require(_provider.LoadCount == 5 && Field<bool>(state, "pending"), "old load cannot cancel retry");
            _provider.HoldDaily = false;
            _provider.FinishLoad(true, null);
            Require(_ads.Available(daily) && Field<int>(state, "attempts") == 0 && !Field<bool>(state, "pending"),
                "load recovered after return");
        }

        void CheckDisposal(GameObject probe)
        {
            Ready();
            int views = _app.Save.totalAdViews, rewards = 0;
            _ads.Show(AdPlacement.DailyBonus, null, id => rewards++);
            var previous = _provider.Last;
            previous.Closed();
            Ready();
            _ads.Show(AdPlacement.SkinUnlock, null, id => rewards++);
            var active = _provider.Last;
            UnityEngine.Object.DestroyImmediate(probe);
            previous.Reward(); active.Reward(); active.Closed();
            Require(_provider.Disposed && !Ducked && rewards == 0 && _app.Save.totalAdViews == views,
                "destroyed manager ignores old and active shows");
        }

        SaveData Reload()
        {
            Require(_app.Saver.LastSaveSucceeded, "isolated disk write");
            _app.Saver.Load();
            Require(!_app.Saver.LoadFailed, "isolated disk reload");
            return _app.Save;
        }

        bool WalletMatches() => Field<Text>(_app.UI.Menu, "_coins").text == _app.Save.coins.ToString("N0");
        bool Ducked => Field<bool>(_app.Audio, "_ducked");
        static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Private | BindingFlags.Public).GetValue(o);
        static void Set(object o, string name, object value) => o.GetType().GetField(name, Private | BindingFlags.Public).SetValue(o, value);
        static void Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Private).Invoke(o, args);

        void Require(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException("Rewarded ad regression: " + message);
        }
    }
}
