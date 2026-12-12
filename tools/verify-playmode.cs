// Unity Pipeline script eval --file tools/verify-playmode.cs (outside Assets).
// Run only in an isolated, disposable Editor Play Mode session. No screenshots or network ads.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EdgeRush;
using EdgeRush.EditorTools;
using UnityEngine;

var app = GameApp.I;
if (!Application.isPlaying || Array.IndexOf(Environment.GetCommandLineArgs(), "-edgeRushVerification") < 0 ||
    app == null || app.State != GameState.Menu || app.Ads == null || app.Ads.IsShowing ||
    app.Ads.ProviderName != "MockRewarded" || app.Suspended)
    throw new InvalidOperationException("Run in focused, isolated -edgeRushVerification Play Mode at the idle Mock menu.");

var passed = new List<string>();
void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
    passed.Add(label);
}
var ads = app.Ads;
var lastShown = typeof(AdManager).GetField("_lastShownAt", BindingFlags.NonPublic | BindingFlags.Instance);
void ResetCooldown() => lastShown.SetValue(ads, -999f);
var originalSaver = app.Saver;
var delay = MockAdProvider.DelaySeconds;
var outcome = MockAdProvider.NextOutcome;
var firstFrame = Time.frameCount;
try
{
    app.Saver = new SaveSystem(Path.Combine(Application.dataPath, "../Temp/VerificationSave", Guid.NewGuid().ToString("N")), "");
    app.Saver.Load();
    app.EnterMenu();
    await Wait.Until(() => Time.frameCount > firstFrame + 10);
    UiStateChecks.Run();
    AdCallbackChecks.Run();
    Check(app.Ads == ads && AdManager.I == ads && app.State == GameState.Menu, "Probe cleanup");

    app.StartTutorial(true);
    app.Player.Move(-1);
    await Wait.Until(() => app.Player.Lane == 0);
    await System.Threading.Tasks.Task.Delay(400);
    app.Player.Move(1);
    await System.Threading.Tasks.Task.Delay(2000);
    app.Player.Move(-1);
    await Wait.Until(() => app.State == GameState.Menu);
    Check(app.Save.tutorialCompleted && app.Run == null && app.Save.completedRuns == 0, "Tutorial and close call");

    MockAdProvider.DelaySeconds = 0.10f;
    foreach (MockAdOutcome current in Enum.GetValues(typeof(MockAdOutcome)))
    {
        ResetCooldown();
        await Wait.Until(() => ads.Available(AdPlacement.DailyBonus));
        var events = new List<string>();
        MockAdProvider.NextOutcome = current;
        ads.Show(AdPlacement.DailyBonus, earned => events.Add("close"), id => events.Add("reward"));
        await Wait.Until(() => !ads.IsShowing);
        if (current == MockAdOutcome.CloseThenReward) await Wait.Until(() => events.Count == 2);
        string expected = current == MockAdOutcome.Success ? "reward,close" :
            current == MockAdOutcome.CloseThenReward ? "close,reward" : "close";
        Check(string.Join(",", events) == expected, current + " " + expected);
    }

    ResetCooldown();
    for (int i = 0; i < AdConfiguration.NewPlayerCompletedRuns; ++i)
    {
        app.Save.completedRuns = i;
        ads.BeginRun();
        app.Save.completedRuns++;
        Check(!ads.Available(AdPlacement.Revive) && !ads.Available(AdPlacement.DoubleCoins), "Protected run " + (i + 1));
    }
    app.StartRun();
    await Wait.Until(() => app.State == GameState.Playing && app.Run.Elapsed > 0);
    Check(ads.RunAdsEligible && ads.Available(AdPlacement.Revive), "Fourth run eligible");
    app.PauseGame();
    float frozen = app.Run.Elapsed;
    await System.Threading.Tasks.Task.Delay(300);
    Check(app.State == GameState.Paused && app.Run.Elapsed == frozen, "Pause freezes clock");
    app.ResumeGame();
    await Wait.Until(() => app.State == GameState.Playing && app.Run.Elapsed > frozen);
    app.Obstacles.SpawnCoin(app.Player.Lane, app.Player.Y + 0.1f);
    await Wait.Until(() => app.Run.Coins > 0);
    app.Obstacles.Spawn(ObstacleKind.Barrier, app.Player.Lane, app.Player.Y);
    await Wait.Until(() => app.State == GameState.ReviveOffer);
    Check(app.Run.Crashed && app.UI.Revive.Visible, "Coin pickup and real collision");
    string runId = app.RunId;
    MockAdProvider.NextOutcome = MockAdOutcome.CloseThenReward;
    app.WatchReviveAd();
    await Wait.Until(() => !ads.IsShowing);
    Check(app.UI.Revive.Visible && !app.Run.Revived && app.State == GameState.ReviveOffer, "Revive waits after close");
    await Wait.Until(() => app.State == GameState.Playing);
    Check(app.RunId == runId && app.Run.Revived && !app.CanOfferRevive &&
        Progression.HasReceipt(app.Save, "run:" + runId + ":revive"), "Resume same run once");
    Check(!ads.Available(AdPlacement.DoubleCoins), "Shared cooldown");
    int before = app.Save.coins;
    typeof(GameApp).GetMethod("FinishRun", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(app, null);
    int amount = app.LastSummary.coins;
    Check(amount > 0 && app.Save.coins == before + amount, "Base settlement");
    ResetCooldown();
    MockAdProvider.NextOutcome = MockAdOutcome.CloseThenReward;
    app.WatchDoubleCoins();
    await Wait.Until(() => !ads.IsShowing);
    Check(!app.DoubleCoinsUsed && app.Save.coins == before + amount, "Close alone pays nothing");
    await Wait.Until(() => app.DoubleCoinsUsed);
    app.WatchDoubleCoins();
    app.Saver.Load();
    Check(!ads.IsShowing && app.Save.coins == before + amount * 2 &&
        Progression.HasReceipt(app.Save, "run:" + runId + ":double"), "Delayed bonus persisted once");
    return new { firstFrame, lastFrame = Time.frameCount, count = passed.Count, passed };
}
finally
{
    MockAdProvider.NextOutcome = outcome;
    MockAdProvider.DelaySeconds = delay;
    app.Saver = originalSaver;
    app.EnterMenu();
}
