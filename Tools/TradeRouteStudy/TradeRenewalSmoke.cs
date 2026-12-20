// Copy into Assets/Editor of a private test project only. See the verification record.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CavesOfOoo.Editor
{
    [InitializeOnLoad]
    public static class TradeRenewalSmoke
    {
        const string Prefix = "TradeRenewal.Smoke.";
        static TradeRenewalSmoke()
        {
            if (SessionState.GetBool(Prefix + "active", false)) Subscribe();
        }
        public static void Run()
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Requires a private batch project.");
            string token = NativeSaveIsolation.Begin(Prefix, "new-road-marker", true);
            SessionState.SetString(Prefix + "token", token);
            SessionState.SetBool(Prefix + "active", true);
            SessionState.SetFloat(Prefix + "deadline", (float)EditorApplication.timeSinceStartup + 300);
            Subscribe();
            EditorSceneManager.OpenScene("Assets/Scenes/Main/SampleScene.unity");
            EditorApplication.isPlaying = true;
        }

        static string Token => SessionState.GetString(Prefix + "token", "");
        static void Subscribe()
        {
            NativeSaveIsolation.Restore(Prefix, Token, Finish);
            NativeAuditBootstrapSettings.RequestedSeed = 64;
            NativeAuditBootstrapSettings.AllowStartingBuildChoice = true;
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        sealed class Press : IInputProbe
        {
            public KeyCode Key;
            public bool GetKeyDown(KeyCode test) => test == Key;
        }

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            Debug.Log("[TradeSmoke] " + label);
        }

        static void Poll()
        {
            if (!SessionState.GetBool(Prefix + "active", false)) return;
            try
            {
                if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Prefix + "deadline", 0))
                    throw new TimeoutException();
                if (!EditorApplication.isPlaying || !Application.isPlaying) return;
                var input = UnityEngine.Object.FindFirstObjectByType<InputHandler>();
                if (!input) return;
                T Get<T>(string field) => (T)typeof(InputHandler).GetField(field,
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic).GetValue(input);
                var boot = Get<BootMenuController>("_bootMenuController");
                if (!boot.IsActive) return;
                EditorApplication.update -= Poll;
                Check(NativeAuditBootstrapSettings.ResolveSeed() == 64, "Isolated seed 64");
                var saves = Get<ISaveLoadService>("_saveLoadService");
                Check(boot.IsActive, "Boot menu open");
                boot.Tick(new Press { Key = KeyCode.N }, saves, Debug.Log);
                var picker = Get<StartingBuildMenuController>("_buildMenuController");
                if (picker.IsOpen) picker.Tick(new Press { Key = KeyCode.Return });
                Check(!boot.IsActive, "New game selected");
                var world = TurnManager.World;
                Check(world.GetIntProperty("TradeRenewal") == 1 && world.Parts.OfType<TradeServicePart>().Count() == 5
                    && world.HasPart<BarterCircuitPart>(), "Six services with renewal");
                int tick = TurnManager.Active.TickCount;
                int shifts = world.Parts.OfType<GatheringShiftPart>().Count();
                var line = world.Parts.OfType<TradeServicePart>().First(s => s.Departures == 1);
                string order = line.LastOrderID;
                int cursor = line.Worker.GetPart<JourneyPart>().Cursor;
                Check(shifts > 0 && saves.HasQuickSave() && Directory.GetFiles(SaveGameService.SaveRootOverride,
                    "*.gz", SearchOption.AllDirectories).Any(p => new FileInfo(p).Length > 0),
                    $"New game saved at {tick} with {shifts} shifts and {order} at step {cursor}");
                TurnManager.Active.AdvanceClock(120);
                Check(input.TryActivateBootMenu(true), "Reopened Continue menu after advancing");
                boot.Tick(new Press { Key = KeyCode.C }, saves, Debug.Log);
                var loaded = TurnManager.World;
                Check(!boot.IsActive && loaded != world && tick == TurnManager.Active.TickCount
                    && loaded.GetIntProperty("TradeRenewal") == 1 && shifts == loaded.Parts.OfType<GatheringShiftPart>().Count()
                    && cursor == loaded.Parts.OfType<TradeServicePart>().Single(s => s.LastOrderID == order)
                        .Worker.GetPart<JourneyPart>().Cursor, "Continue restored the pending order, cursor and shifts once");
                TurnManager.Active.AdvanceClock(2 * WorldClock.DayLengthTicks - 1 - tick);
                foreach (var s in loaded.Parts.OfType<TradeServicePart>())
                    Check(s.Away.Parts.OfType<CommercialOrderPart>().Any(o => o.Purpose == s.Use && o.UsedAt >= 0),
                        s.ServiceID + " paid and used");
                Check(loaded.GetPart<BarterCircuitPart>().Home.GetPart<ForwardStockPart>().Returns == 1, "Salt returned");
                Check(loaded.GetPart<FieldKitchenPart>().Reclaimed == 1, "Recovered first pry");
                Finish(0);
            }
            catch (Exception ex) { Debug.LogError("[TradeSmoke] " + ex); Finish(1); }
        }

        static void Finish(int code)
        {
            EditorApplication.update -= Poll;
            NativeSaveIsolation.Finish(Prefix, Token, code);
        }
    }
}
