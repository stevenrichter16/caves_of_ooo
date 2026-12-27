using System;
using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        private string _routeName;
        private bool _routeNameUntouched;
        private Entity _routeNameActor;
        private RecordedRoute _routeToName;

        private void OpenTradeReceipts()
        {
            var document = MarketReceipts.Journal(PlayerEntity);
            OpenDecisionReaderWithPresentation(document.ToPlainText(), document);
        }

        private void OpenRouteJournal()
        {
            RouteRecording.RecordGapIfMoved(PlayerEntity, CurrentZone);
            var journal = RouteRecording.Get(PlayerEntity);
            var options = new List<(string, Action)>();
            if (journal?.Draft is RecordedRoute draft)
            {
                options.Add(("Mark this visit as required", () =>
                {
                    if (RouteRecording.MarkRequired(PlayerEntity, CurrentZone))
                        MessageLog.Add("Marked this visit as a required stop.");
                    else if (CavesOfOoo.Core.WorldMap.IsWorldMapZoneID(CurrentZone?.ZoneID))
                        MessageLog.Add("Return to the ground to mark a stop.");
                    else MessageLog.Add("This visit could not be marked.");
                }));
                options.Add(("Review recording", () => OpenDecisionReader(DescribeRoute(draft))));
                options.Add(("Finish and name this route", () => OpenRouteName(draft)));
                options.Add(("Discard recording…", () => OpenControllerMenu("Discard this recording?",
                    new List<(string, Action)> { ("Keep recording", OpenRouteJournal), ("Discard recording", () =>
                    {
                        RouteRecording.Cancel(PlayerEntity);
                        MessageLog.Add("Route recording discarded.");
                    }) }, false)));
            }
            else
            {
                options.Add(("Start recording here", () =>
                {
                    if (RouteRecording.Start(PlayerEntity, CurrentZone))
                        MessageLog.Add("Recording route. Walk to the destination, then open the route journal to finish.");
                    else MessageLog.Add("You can't start a walking route here.");
                }));
            }

            options.Add(("Trade receipts", OpenTradeReceipts));
            if (journal?.Saved != null)
                foreach (var route in journal.Saved)
                    options.Add((route.Name, () => OpenSavedRoute(route)));
            OpenControllerMenu(RouteJournalTitle(journal?.Draft), options, false);
        }

        private static string RouteJournalTitle(RecordedRoute draft) => draft == null ? "Route journal"
            : draft.Truncated ? "Route journal · Recording limit reached"
            : "Route journal · Recording · " + MeasureWalk(draft).Length;

        private void OpenSavedRoute(RecordedRoute route)
        {
            OpenControllerMenu(route.Name, new List<(string, Action)>
            {
                ("Review this walk", () => OpenDecisionReader(DescribeRoute(route))),
                ("Remove this route…", () => OpenControllerMenu("Remove " + route.Name + "?",
                    new List<(string, Action)> { ("Keep this route", () => OpenSavedRoute(route)),
                        ("Remove route", () => { RouteRecording.Delete(PlayerEntity, route); OpenRouteJournal(); }) }, false)),
                ("Back to route journal", OpenRouteJournal)
            }, false);
        }

        private void OpenRouteName(RecordedRoute route)
        {
            if (AnnouncementUI == null || RouteRecording.Get(PlayerEntity)?.Draft != route) return;
            if (route.Points.Count < 2)
            {
                MessageLog.Add("Walk beyond the starting square before saving a route.");
                return;
            }
            var saved = RouteRecording.Get(PlayerEntity).Saved;
            if (saved.Count >= RouteRecording.MaxRoutes)
            {
                MessageLog.Add("Remove a saved route before adding another.");
                return;
            }

            int number = 1;
            while (saved.Exists(item => string.Equals(item.Name, "Route " + number, StringComparison.OrdinalIgnoreCase))) number++;
            _routeName = "Route " + number;
            _routeNameUntouched = true;
            _routeNameActor = PlayerEntity;
            _routeToName = route;
            _inputState = InputState.RouteNameOpen;
            EnterCenteredPopupOverlayView();
            ShowRouteName();
        }

        private void HandleRouteNameInput()
        {
            bool clicked = AnnouncementUI.TryReadPromptButton(out bool clickedSave);
            if (_routeNameActor != PlayerEntity || RouteRecording.Get(PlayerEntity)?.Draft != _routeToName
                || InputHelper.GetKeyDown(KeyCode.Escape) || (clicked && !clickedSave))
            {
                CloseRouteName();
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter) || clickedSave)
            {
                if (!RouteRecording.Save(PlayerEntity, CurrentZone, _routeName))
                {
                    ShowRouteName(CavesOfOoo.Core.WorldMap.IsWorldMapZoneID(CurrentZone.ZoneID)
                        ? "Return to the ground to save this route."
                        : "Enter a unique name for this route.");
                    return;
                }
                MessageLog.Add("Saved route “" + _routeName.Trim() + "”.");
                CloseRouteName();
                return;
            }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.Backspace))
            {
                if (_routeName.Length > 0) _routeName = _routeName.Substring(0, _routeName.Length - 1);
                _routeNameUntouched = false;
                ShowRouteName();
                return;
            }
            char typed = ReadRouteNameCharacter();
            if (typed == '\0') return;
            if (_routeNameUntouched) _routeName = "";
            _routeNameUntouched = false;
            if (_routeName.Length >= RouteRecording.MaxNameLength) return;
            _routeName += typed;
            ShowRouteName();
        }

        private static char ReadRouteNameCharacter()
        {
            bool uppercase = InputHelper.GetKeyboardKey(KeyCode.LeftShift) || InputHelper.GetKeyboardKey(KeyCode.RightShift);
            for (int i = 0; i < 26; i++)
                if (InputHelper.GetKeyboardKeyDown(KeyCode.A + i)) return (char)((uppercase ? 'A' : 'a') + i);
            for (int i = 0; i < 10; i++)
                if (InputHelper.GetKeyboardKeyDown(KeyCode.Alpha0 + i)) return (char)('0' + i);
            if (InputHelper.GetKeyboardKeyDown(KeyCode.Space)) return ' ';
            if (InputHelper.GetKeyboardKeyDown(KeyCode.Minus)) return '-';
            return InputHelper.GetKeyboardKeyDown(KeyCode.Quote) ? '\'' : '\0';
        }

        private void ShowRouteName(string status = null) => AnnouncementUI.OpenPrompt("Name this route", _routeName + "▏\n\n"
            + (status == null ? "Type a name, or keep the suggested one." : status));

        private void CloseRouteName()
        {
            _routeToName = null;
            _routeNameActor = null;
            AnnouncementUI?.Close();
            _inputState = InputState.Normal;
            ExitCenteredPopupOverlayViewToGameplay();
        }

        private static (string Length, bool Gap, int Crossings) MeasureWalk(RecordedRoute route)
        {
            int steps = 0, crossings = 0;
            bool gap = false;
            foreach (var point in route.Points)
            {
                if (point.Kind == RouteFootfallKind.Crossing) crossings++;
                if (point.Kind == RouteFootfallKind.Gap) gap = true;
                else if (point.Kind is RouteFootfallKind.Walk or RouteFootfallKind.Crossing) steps++;
            }
            return ((steps == 1 ? "1 step" : steps + " steps") + (gap ? " · Gap in walk" : ""), gap, crossings);
        }

        private static string DescribeRoute(RecordedRoute route)
        {
            var points = route.Points;
            var text = new StringBuilder(string.IsNullOrEmpty(route.Name) ? "Recorded walk" : route.Name);
            var walk = MeasureWalk(route);
            text.Append("\n\n").AppendLine(walk.Length);
            if (route.Truncated) text.AppendLine("Recording stopped when the journal reached its step limit.");
            if (walk.Gap)
                text.AppendLine("Porters need a continuous walk. You can still keep this record.");
            else if (!route.Truncated)
            {
                // A personal record may cover any number of areas. Local jobs use
                // a single area and the inter-area delivery supports one crossing.
                text.AppendLine(walk.Crossings switch
                {
                    0 => "Porters need a matching job. For a box pickup, start beside the box.",
                    1 => "Local porters stay in one area. A crossing needs a matching delivery job.",
                    _ => "Travel notes only. No porter job covers multiple crossings."
                });
            }
            text.Append("Start at ").AppendLine(RoutePointText(points[0]));
            int steps = 0;
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (point.Kind is RouteFootfallKind.Walk or RouteFootfallKind.Crossing) steps++;
                if (i > 0 && point.Kind is RouteFootfallKind.Crossing or RouteFootfallKind.Gap)
                {
                    var from = points[i - 1];
                    // Stepping onto and back off the map interrupts one continuous walk.
                    if (CavesOfOoo.Core.WorldMap.IsWorldMapZoneID(point.ZoneId) && !point.Required
                        && i + 1 < points.Count && points[i + 1].Kind == RouteFootfallKind.Gap)
                    {
                        text.AppendLine("\nGap via world map");
                        point = points[++i];
                    }
                    else text.AppendLine(point.Kind == RouteFootfallKind.Crossing ? $"\nCrossing at step {steps}" : "\nGap in walk");
                    text.AppendLine(RoutePointText(from)).Append("→ ").AppendLine(RoutePointText(point));
                }
                if (point.Required)
                {
                    text.Append("\nRequired stop ").AppendLine(point.Kind == RouteFootfallKind.Gap ? "on arrival"
                        : i == 0 ? "at start" : $"at step {steps}").AppendLine(RoutePointText(point));
                }
            }
            return text.Append("\nEnd at ").Append(RoutePointText(points[points.Count - 1])).ToString();
        }

        private static string RoutePointText(RecordedRoutePoint point)
        {
            // Only the transition onto the world map is stored. Its canvas cell isn't
            // the player's departure point on returning to the ground.
            if (CavesOfOoo.Core.WorldMap.IsWorldMapZoneID(point.ZoneId)) return "world map";
            var (x, y, depth) = CavesOfOoo.Core.WorldMap.FromZoneID(point.ZoneId);
            string area = x >= 0 && y >= 0 ? $"map [{x},{y}]" + (depth == 0 ? "" : $", depth {depth}") : point.ZoneId;
            return $"{area} · tile [{point.X},{point.Y}]";
        }
    }
}
