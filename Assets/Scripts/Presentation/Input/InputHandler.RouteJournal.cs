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

            if (journal?.Saved != null)
                foreach (var route in journal.Saved)
                    options.Add((route.Name, () => OpenSavedRoute(route)));
            OpenControllerMenu(RouteJournalTitle(journal?.Draft), options, false);
        }

        private static string RouteJournalTitle(RecordedRoute draft) => draft == null ? "Route journal"
            : draft.Truncated ? "Route journal · Recording limit reached"
            : $"Route journal · Recording · {draft.Points.Count - 1} steps";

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

        private static string DescribeRoute(RecordedRoute route)
        {
            var points = route.Points;
            var text = new StringBuilder(string.IsNullOrEmpty(route.Name) ? "Recorded walk" : route.Name);
            text.Append("\n\n").Append(points.Count - 1).AppendLine(" recorded steps");
            if (route.Truncated) text.AppendLine("Recording stopped when the journal reached its step limit.");
            text.Append("Start at ").AppendLine(RoutePointText(points[0]));
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (point.Kind == RouteFootfallKind.Crossing || point.Kind == RouteFootfallKind.Gap)
                    text.Append("\n").Append(point.Kind == RouteFootfallKind.Crossing ? "Crossing" : "Gap in walk")
                        .Append(" after step ").Append(i - 1).Append("\n").Append(RoutePointText(points[i - 1]))
                        .Append(" → ").AppendLine(RoutePointText(point));
                if (point.Required)
                    text.Append("\nRequired stop at step ").Append(i).Append("\n").AppendLine(RoutePointText(point));
            }
            text.Append("\nEnd at ").AppendLine(RoutePointText(points[points.Count - 1]));
            text.Append("\nA record of your walk. A porter still needs a suitable path for their load.");
            return text.ToString();
        }

        private static string RoutePointText(RecordedRoutePoint point)
        {
            if (Core.WorldMap.IsWorldMapZoneID(point.ZoneId))
            {
                string address = Core.WorldMap.CellCoordinateLabel(point.ZoneId, point.X, point.Y);
                return address == null ? "World map" : "World map " + address;
            }
            return $"{point.ZoneId} ({point.X}, {point.Y})";
        }
    }
}
