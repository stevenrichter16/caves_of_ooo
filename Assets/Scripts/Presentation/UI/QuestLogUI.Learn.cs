using System;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using UnityEngine;
using UnityEngine.UI;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class QuestLogUI
    {
        int _section, _lessonIndex;
        const string OpenedKey = "Learn.Opened";
        static readonly string[] Sections = { "Quests", "Field notes", "Learn" };
        static Rect TabBox(int index) => new Rect(24 + index * 154, 72, 147, 35);
        static Rect LessonBox(int index) => new Rect(24, 161 + index * 55, 305, 51);
        static Rect TrackBox => new Rect(354, 405, 240, 42);
        GuidedLesson SelectedLesson => GuidedLesson.All[_lessonIndex];

        void SelectSection(int section)
        {
            _section = section;
            if (section == 2) StoryletPart.LocalPlayer?.SetIntProperty(OpenedKey, 1);
            Rebuild(); Render();
        }
        void SelectLesson(int index)
        { _lessonIndex = Mathf.Clamp(index, 0, GuidedLesson.All.Count - 1); Render(); }
        void ToggleLesson()
        { SelectedLesson.Toggle(StoryletPart.LocalPlayer); _cachedLesson = null; Rebuild(); Render(); }

        bool HandleJournalClick(Vector2 point)
        {
            for (int i = 0; i < Sections.Length; i++)
                if (TabBox(i).Contains(point)) { SelectSection(i); return true; }
            if (_section != 2) return false;
            for (int i = 0; i < GuidedLesson.All.Count; i++)
                if (LessonBox(i).Contains(point)) { SelectLesson(i); return true; }
            if (LessonStatus(SelectedLesson) == "Completed" || !TrackBox.Contains(point)) return false;
            ToggleLesson(); return true;
        }
        void DrawTabs()
        {
            for (int i = 0; i < Sections.Length; i++)
            {
                var tab = TabBox(i); bool selected = i == _section;
                _ledgerView.Frame(tab, selected ? LGold : LBorder, selected ? LSelected : LPanel);
                _ledgerView.Label(tab, Sections[i], selected ? LGold : LInk, 18, TextAnchor.MiddleCenter, bold: selected);
            }
        }

        string LessonStatus(GuidedLesson lesson)
        {
            var journal = StoryletPart.Current;
            if (journal?.IsQuestCompleted(lesson.Id) == true) return "Completed";
            if (GuidedLesson.Tracked(StoryletPart.LocalPlayer) == lesson) return "Following";
            return journal?.IsQuestActive(lesson.Id) == true ? "In progress" : "Available";
        }

        void RenderLearn()
        {
            var lesson = SelectedLesson;
            string status = LessonStatus(lesson);
            string next = status == "Completed" ? lesson.Instructions
                : lesson.Next(StoryletPart.LocalPlayer).Direction;
            next = DeviceHint(next);
            string action = status == "Completed" ? "Completed" : status == "Following" ? "Hide directions"
                : status == "In progress" ? "Show directions" : "Start quest";
            string footer = NativeGamepadInput.ShowHints ? "[Up/Down] lesson    [A] select    [Y] change tab    [B] close"
                : "[Up/Down] lesson    [Enter] select    [Tab] change tab    [Esc] close";
            if (!UseLedgerView)
            {
                if (Tilemap == null) return;
                Tilemap.ClearAllTiles(); DrawText(2,1,"JOURNAL  /  Learn",ColTitle);
                for (int i=0;i<GuidedLesson.All.Count;i++)
                    DrawText(3,4+2*i,(i==_lessonIndex ? "> " : "  ")+GuidedLesson.All[i].Title+"   "+LessonStatus(GuidedLesson.All[i]),i==_lessonIndex?ColCurrent:ColQuest);
                int y = 6 + GuidedLesson.All.Count * 2;
                foreach (var line in WrapJournalText(lesson.Outcome,70)) DrawText(3,y++,line,ColQuest);
                DrawText(3,++y,status == "Completed" ? "How to do this again" : "Next step",ColHeader); y++;
                foreach (var line in WrapJournalText(next,70)) DrawText(3,y++,line,ColQuest);
                DrawText(3,y+2,action,ColCurrent); DrawText(2,H-2,footer,ColDim); return;
            }
            if (_ledgerView == null) _ledgerView = LedgerModalView.Create(transform, "QuestJournalLedger");
            _ledgerView.Begin(GameplayCamera,1024,Mathf.Max(432, 225 + GuidedLesson.All.Count * 55));
            _ledgerView.Card("Journal",footer); DrawTabs();
            _ledgerView.Label(new Rect(24,117,945,30),"Choose a quest to see directions while you play.",LMuted,18);
            for (int i=0;i<GuidedLesson.All.Count;i++)
            {
                var row=LessonBox(i); var choice=GuidedLesson.All[i]; bool selected=i==_lessonIndex;
                _ledgerView.Frame(row,selected?LGold:LBorder,selected?LSelected:LPanel);
                _ledgerView.Label(new Rect(row.x+12,row.y+3,row.width-24,20),choice.Subject+"   ·   "+LessonStatus(choice),LMuted,14);
                _ledgerView.Label(new Rect(row.x+12,row.y+22,row.width-24,25),choice.Title,selected?LGold:LInk,19,bold:true);
            }
            _ledgerView.Box(new Rect(340,161,1,206),LBorder);
            _ledgerView.Label(new Rect(354,153,630,40),lesson.Title,LGold,27,bold:true);
            _ledgerView.Label(new Rect(354,193,620,44),lesson.Outcome,LInk,18,wrap:true);
            _ledgerView.Label(new Rect(354,239,620,24),status=="Completed"?"HOW TO DO THIS AGAIN":"NEXT STEP",LGreen,15,bold:true);
            _ledgerView.Label(new Rect(354,264,620,status=="Completed" ? 260 : 138),next,LInk,19,wrap:true);
            if (status != "Completed")
            {
                _ledgerView.Frame(TrackBox,LGold,LSelected);
                _ledgerView.Label(TrackBox,action,LGold,18,TextAnchor.MiddleCenter,bold:true);
            }
            _ledgerView.End();
        }

        GuidedLesson _cachedLesson;
        Entity _cachedPlayer;
        Cell _cachedOrigin;
        int _cachedTurn;
        LessonStep _step;
        InputHandler _worldInput;
        Canvas _guideCanvas;
        Image _guidePanel;
        Text _guideText;
        readonly Image[] _markerEdges = new Image[4];
        float _discoveryUntil;

        void LateUpdate()
        {
            if (IsOpen || !GameplayCamera || !Tilemap) { HideGuide(); return; }
            var actor = StoryletPart.LocalPlayer;
            var zone = actor?.SpatialZone;
            if (!_worldInput) _worldInput = GetComponent<InputHandler>();
            if (!_worldInput || !_worldInput.CanShowLessonGuide(zone,actor)) { HideGuide(); return; }
            var here = zone?.GetEntityCell(actor);
            if (here == null) { HideGuide(); return; }
            if (actor != _cachedPlayer) { _cachedPlayer=actor; _cachedLesson=null; _discoveryUntil=Time.unscaledTime+10f; }
            var lesson=GuidedLesson.Tracked(actor);
            bool discovery=lesson==null && actor.GetIntProperty(OpenedKey)==0 && Time.unscaledTime<_discoveryUntil;
            if (lesson==null && !discovery) { HideGuide(); return; }
            if (lesson!=null)
            {
                int turn=TurnManager.Active?.TickCount??0;
                if (_cachedLesson!=lesson || _cachedTurn!=turn || _cachedOrigin!=here)
                { _cachedLesson=lesson; _cachedTurn=turn; _cachedOrigin=here; _step=lesson.Next(actor); }
            }
            EnsureGuide();
            Rect view=GameplayCamera.pixelRect;
            float scale=Mathf.Clamp(view.height/800f,.8f,1.6f);
            float width=Mathf.Min(view.width-16, (discovery ? 365 : 625)*scale);
            _guideText.fontSize=Mathf.RoundToInt(17*scale);
            string line=discovery ? (NativeGamepadInput.ShowHints ? "Menu  ›  Quest log  ›  Learn    Supper at Sill and other guided quests." : "Q then L  ›  Learn    Supper at Sill and other guided quests.")
                : lesson.Title+"   ·   "+DeviceHint(_step.Direction);
            if (_guideText.text != line) _guideText.text=line;
            _guideText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width-22*scale);
            float height=Mathf.Ceil(_guideText.preferredHeight)+12*scale;
            var panel=new Rect(view.x+8,view.yMax-height-8,width,height);
            Rect box = default;
            bool mark = false;
            if (!discovery && _step.Target is Cell target && target.ParentZone==zone && target.Explored && target.IsVisible)
            {
                box = ScreenBox(target);
                mark = view.Contains(box.center);
            }

            // An optional reminder can wait. Keep requested directions in view without
            // hiding the traveler, a dive shadow or the square they point to.
            bool Obscured(Rect area) => (mark && area.Overlaps(box)) || ReminderObscuresPlay(area, here);
            if (Obscured(panel))
            {
                if (discovery) { HideGuide(); return; }
                panel.y = view.yMin + 8;
                // A goal and a player can occupy opposite edges. In that case
                // try the intervening rows, leaving the marker even on a tiny view.
                if (Obscured(panel))
                {
                    panel.y = view.yMax - 2 * (height + 8);
                    while (panel.y >= view.yMin && Obscured(panel)) panel.y -= height + 8;
                }
            }
            _guideCanvas.gameObject.SetActive(true);
            _guidePanel.gameObject.SetActive(panel.y >= view.yMin);
            Bounds(_guidePanel.rectTransform,panel.x,panel.y,panel.width,panel.height);
            Bounds(_guideText.rectTransform,11*scale,5*scale,width-22*scale,height-10*scale);
            if (mark)
            {
                float t=Mathf.Max(2,2.5f*scale);
                Bounds(_markerEdges[0].rectTransform,box.x,box.y,box.width,t);
                Bounds(_markerEdges[1].rectTransform,box.x,box.yMax-t,box.width,t);
                Bounds(_markerEdges[2].rectTransform,box.x,box.y,t,box.height);
                Bounds(_markerEdges[3].rectTransform,box.xMax-t,box.y,t,box.height);
            }
            foreach (var edge in _markerEdges) edge.enabled=mark;
        }

        Rect ScreenBox(Cell cell)
        {
            var pos=new Vector3Int(cell.X,Zone.Height-1-cell.Y,0);
            Vector3 a=GameplayCamera.WorldToScreenPoint(Tilemap.CellToWorld(pos));
            Vector3 b=GameplayCamera.WorldToScreenPoint(Tilemap.CellToWorld(pos+new Vector3Int(1,1,0)));
            return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
        }

        bool ReminderObscuresPlay(Rect panel, Cell here)
        {
            if (panel.Overlaps(ScreenBox(here))) return true;
            // A visible shadow can warn of a dive even when the bird is out of sight.
            var zone=here.ParentZone;
            var birds=zone.GetReadOnlyEntitiesWithPart<StoopPart>();
            for (int i=0;i<birds.Count;i++)
            {
                var bird=birds[i];
                if (bird.GetPart<StoopPart>() is not { IsAloft:true } dive || dive.MarkZone!=zone.ZoneID) continue;
                var cell=zone.GetCell(dive.MarkX,dive.MarkY);
                if (cell is { IsVisible:true, Explored:true } && panel.Overlaps(ScreenBox(cell))
                    && bird.GetStatValue("Hitpoints")>0 && !CombatSystem.IsDeathHandled(bird)
                    && dive.Shadows(zone,cell.X,cell.Y)) return true;
            }
            return false;
        }

        static string DeviceHint(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            if (!NativeGamepadInput.ShowHints)
                return line.Replace("Use C on", "Press C then a direction toward").Replace("use C on", "press C then a direction toward");
            return line.Replace("Use C on", "Aim and press A on").Replace("use C on", "aim and press A on")
                .Replace("open the world map (<)", "open the world map (D-pad up)").Replace("Open the world map (<)", "Open the world map (D-pad up)")
                .Replace("go up (<)", "go up (D-pad up)").Replace("(>)", "(D-pad down)").Replace("Open your pack (I)", "Open your pack from the character menu")
                .Replace("pick it up with G", "use Interact to pick it up");
        }

        void HideGuide()
        {
            if (_guideCanvas && _guideCanvas.gameObject.activeSelf) _guideCanvas.gameObject.SetActive(false);
            _cachedLesson=null;
        }

        void EnsureGuide()
        {
            if (_guideCanvas) return;
            var root=new GameObject("Journal directions",typeof(RectTransform),typeof(Canvas));
            root.transform.SetParent(transform,false);
            _guideCanvas=root.GetComponent<Canvas>();
            _guideCanvas.renderMode=RenderMode.ScreenSpaceOverlay;
            _guideCanvas.sortingOrder=75;
            for (int i=0;i<_markerEdges.Length;i++)
            {
                _markerEdges[i]=Graphic<Image>("Target edge",root.transform);
                _markerEdges[i].color=LGold;
            }
            _guidePanel=Graphic<Image>("Next step",root.transform);
            _guidePanel.color=new Color(.025f,.07f,.065f,.95f);
            _guideText=Graphic<Text>("Direction",_guidePanel.transform);
            _guideText.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _guideText.color=LInk;
            _guideText.alignment=TextAnchor.MiddleLeft;
            _guideText.horizontalOverflow=HorizontalWrapMode.Wrap;
            _guideText.verticalOverflow=VerticalWrapMode.Overflow;
        }
        static T Graphic<T>(string name, Transform parent) where T : Graphic
        {
            var node=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T));
            node.transform.SetParent(parent,false);
            var graphic=node.GetComponent<T>();
            graphic.raycastTarget=false;
            var rect=graphic.rectTransform;
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;
            return graphic;
        }
        static void Bounds(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(width,height);
        }
    }
}
