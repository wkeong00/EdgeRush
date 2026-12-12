using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace EdgeRush.EditorTools
{
    /// <summary>Real-screen checks; requires the isolated Play Mode verification save.</summary>
    public static class UiStateChecks
    {
        static int _checks;

        [MenuItem("EdgeRush/Checks/Menu Wallet and Calendar")]
        public static void Run()
        {
            if (!Application.isPlaying || GameApp.I == null || GameApp.I.State != GameState.Menu ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-edgeRushVerification") < 0)
                throw new InvalidOperationException("UI state checks require an idle menu in Play Mode with -edgeRushVerification.");

            var app = GameApp.I;
            var ui = app.UI;
            string original = JsonUtility.ToJson(app.Save);
            var ads = app.Ads;
            _checks = 0;
            try
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SaveData()), app.Save);
                app.Save.Sanitize();
                // Free gifts and calendar changes must work without an ad provider.
                app.Ads = null;
                app.EnterMenu();
                CheckWallet(app, ui);
                CheckDailyRollover(app, ui);
                CheckQuestRollover(app, ui);
                Debug.Log("[Checks] Menu wallet and calendar passed (" + _checks + " assertions).");
            }
            finally
            {
                app.Ads = ads;
                JsonUtility.FromJsonOverwrite(original, app.Save);
                app.EnterMenu();
                app.SaveNow();
            }
        }

        static void CheckWallet(GameApp app, UiRoot ui)
        {
            var wallet = Field<UnityEngine.UI.Text>(ui.Menu, "_coins");
            Require(wallet.text == "0", "fresh menu wallet starts at zero");
            ui.Daily.Show(true);
            var claim = Field<UnityEngine.UI.Button>(ui.Daily, "_claim");
            Require(claim.interactable, "fresh daily claim is enabled");
            claim.onClick.Invoke();
            Require(app.Save.coins == 50 && !claim.interactable, "daily button grants fifty once");
            ui.Daily.Hide(true);
            Require(ui.Menu.Visible && !ui.Daily.Visible && wallet.text == "50", "modal back refreshes the menu wallet");
        }

        static void CheckDailyRollover(GameApp app, UiRoot ui)
        {
            ui.Daily.Show(true);
            var claim = Field<UnityEngine.UI.Button>(ui.Daily, "_claim");
            Require(!claim.interactable, "already-claimed screen is disabled before rollover");
            // Keep yesterday's rendered state while advancing its saved calendar relationship.
            // This models midnight without changing the machine clock or adding a runtime clock seam.
            app.Save.dailyDate = SaveSystem.Yesterday;
            SetField(ui, "_calendarDate", DateTime.Now.Date.AddDays(-1));
            Poll(ui);
            Require(claim.interactable && claim.GetComponentInChildren<UnityEngine.UI.Text>().text == "CLAIM  75",
                "visible daily claim advances to the next gift after midnight");
            Require(app.Save.coins == 50, "calendar refresh never grants a gift automatically");
            ui.Daily.Hide(true);
        }

        static void CheckQuestRollover(GameApp app, UiRoot ui)
        {
            ui.Quests.Show(true);
            var previous = app.Save.quests;
            var q = previous[0];
            q.progress = Progression.QuestById(q.id).target;
            ui.Quests.Refresh();
            var rows = Field<Array>(ui.Quests, "_rows");
            Require(Field<UnityEngine.UI.Button>(rows.GetValue(0), "claim").interactable,
                "completed quest is claimable before midnight");

            app.Save.questDate = SaveSystem.Yesterday;
            SetField(ui, "_calendarDate", DateTime.Now.Date.AddDays(-1));
            Poll(ui);
            Require(app.Save.questDate == SaveSystem.Today && !ReferenceEquals(previous, app.Save.quests),
                "visible mission screen installs today's quest set after midnight");
            for (int i = 0; i < app.Save.quests.Count; i++)
                Require(app.Save.quests[i].progress == 0 && !Field<UnityEngine.UI.Button>(rows.GetValue(i), "claim").interactable,
                    "new-day quest row clears yesterday's progress and claim state " + i);

            var current = app.Save.quests;
            current[0].progress = 1;
            Poll(ui);
            Require(ReferenceEquals(current, app.Save.quests) && current[0].progress == 1,
                "same-day polling preserves quest progress");

            ui.Quests.Hide(true);
            app.Save.questDate = SaveSystem.Yesterday;
            SetField(ui, "_calendarDate", DateTime.Now.Date.AddDays(-1));
            Poll(ui);
            Require(app.Save.questDate == SaveSystem.Yesterday && ReferenceEquals(current, app.Save.quests),
                "calendar polling leaves hidden mission screens alone");
            ui.Quests.Show(true);
            Require(app.Save.questDate == SaveSystem.Today && !ReferenceEquals(current, app.Save.quests),
                "opening a hidden mission screen still installs today's quests");
            ui.Quests.Hide(true);
        }

        static void Poll(UiRoot ui)
        {
            SetField(ui, "_adRefreshTime", -1f);
            typeof(UiRoot).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, null);
        }

        static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(owner);

        static void SetField(object owner, string name, object value) =>
            owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);

        static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException("UI state regression: " + message);
        }
    }
}
