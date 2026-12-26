using CavesOfOoo.Data;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>Read-only history, independent of the announcement/document queue.
    /// Uses the centered popup viewport and menu input context.</summary>
    public sealed partial class WorldLogHistoryUI : MonoBehaviour
    {
        public Tilemap Tilemap, BgTilemap;
        public Camera PopupCamera;
        internal bool UseLedgerView;
        const int Width=60,Height=35,BodyY=4,BodyRows=26;
        readonly WorldLogHistoryModel model=new WorldLogHistoryModel(Width-4,BodyRows);
        bool open,drawn,lastGamepad;int originX,topY;
        private LedgerModalView _ledgerView;
        private Rect _ledgerOlder, _ledgerNewer, _ledgerClose;
        public bool IsOpen=>open;
        public WorldLogHistoryModel Model=>model;
        public int RenderCount {get;private set;}
        public void Open(){model.Open();open=true;combatPage=0;CombatLogView.Focus(true);Render();}
        public void Close(){ClearRegion();_ledgerView?.Hide();if(open)CombatLogView.Focus(false);open=false;}
        void OnDisable(){Close();}
        public void HandleInput()
        {
            if(!open)return;
            if(InputHelper.GetKeyDown(KeyCode.Escape)){Close();return;}
            if(InputHelper.GetKeyDown(KeyCode.Tab)){SwitchLog();return;}
            if(ViewingCombat){CombatInput();return;}
            bool changed=model.Refresh();
            if((InputHelper.GetKeyDown(KeyCode.Home)||UnityEngine.InputSystem.Keyboard.current?.homeKey.wasPressedThisFrame==true)){model.Oldest();changed=true;}
            else if((InputHelper.GetKeyDown(KeyCode.End)||UnityEngine.InputSystem.Keyboard.current?.endKey.wasPressedThisFrame==true)){model.Latest();changed=true;}
            else if(InputHelper.GetKeyDown(KeyCode.LeftArrow)||InputHelper.GetKeyDown(KeyCode.PageUp)||InputHelper.GetKeyDown(KeyCode.UpArrow))changed=model.Older()||changed;
            else if(InputHelper.GetKeyDown(KeyCode.RightArrow)||InputHelper.GetKeyDown(KeyCode.PageDown)||InputHelper.GetKeyDown(KeyCode.DownArrow)||InputHelper.GetKeyDown(KeyCode.Return)||InputHelper.GetKeyDown(KeyCode.Space))changed=model.Newer()||changed;
            else if (UseLedgerView)
            {
                if (_ledgerView != null && LedgerModalView.ReadPointer(out var pointer)
                    && _ledgerView.TryPoint(pointer, out var point))
                {
                    if (new Rect(640, 12, 184, 42).Contains(point)) { SwitchLog(); return; }
                    if (_ledgerOlder.Contains(point))
                    {
                        if (model.HasOlder) changed |= model.Older();
                    }
                    else if (_ledgerNewer.Contains(point))
                    {
                        if (model.HasNewer) changed |= model.Newer();
                    }
                    else if (_ledgerClose.Contains(point)) { Close(); return; }
                }
            }
            else if (Input.GetMouseButtonDown(0) && CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap,
                Input.mousePosition, out int x, out int y))
            {
                int localX=x-originX,localY=topY-y;
                if(localY==1 && localX>=36){SwitchLog();return;}
                if(localY==31&&localX>=2&&localX<Width-2)
                {
                    if(localX<20)changed=model.Older()||changed;
                    else if(localX<40)changed=model.Newer()||changed;
                    else{Close();return;}
                }
            }
            if(changed||lastGamepad!=NativeGamepadInput.ShowHints)Render();
        }
        void Render()
        {
            if (!open) return;
            lastGamepad = NativeGamepadInput.ShowHints;
            if (ViewingCombat) { PaintCombat(); RenderCount++; return; }
            if (UseLedgerView)
            {
                ClearRegion();
                RenderLedger();
                RenderCount++;
                return;
            }
            _ledgerView?.Hide();
            if (Tilemap == null) return;
            ClearRegion();originX=CenteredPopupLayout.GetCenteredOriginX(Width);topY=CenteredPopupLayout.GetCenteredTopY(Height);
            var block=CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.SolidBlock);
            if(BgTilemap!=null&&block!=null)
                for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
                {var at=new Vector3Int(originX+x,topY-y,0);BgTilemap.SetTile(at,block);BgTilemap.SetTileFlags(at,TileFlags.None);BgTilemap.SetColor(at,Color.black);}
            for(int y=0;y<Height;y++){Char(0,y,CP437TilesetGenerator.BoxVertical,QudColorParser.Gray);Char(Width-1,y,CP437TilesetGenerator.BoxVertical,QudColorParser.Gray);}
            for(int x=0;x<Width;x++){Char(x,0,CP437TilesetGenerator.BoxHorizontal,QudColorParser.Gray);Char(x,Height-1,CP437TilesetGenerator.BoxHorizontal,QudColorParser.Gray);}
            Text(2,1,"World log",QudColorParser.White);
            Text(36,1,lastGamepad ? "[Y] Combat" : "[Tab] Combat",LGold);
            Text(2,2,EntryRange(),QudColorParser.Gray);
            var lines=model.VisibleLines;
            for(int i=0;i<lines.Count&&i<BodyRows;i++)Text(2,BodyY+i,lines[i].Text,lines[i].IsHeader?QudColorParser.BrightCyan:QudColorParser.Gray);
            Text(2,31,"< Older            Newer >             Close",QudColorParser.White);
            Text(2,32,NavigationHint(),QudColorParser.Gray);
            drawn=true;RenderCount++;
        }

        private string EntryRange()
        {
            if (model.TotalEntries == 0) return "No messages yet.";
            var lines = model.VisibleLines;
            int shown = Mathf.Min(lines.Count, BodyRows);
            if (shown == 0) return model.TotalEntries == 1 ? "1 new entry" : $"{model.TotalEntries} new entries";
            int first = lines[0].EntryIndex + 1;
            int last = lines[shown - 1].EntryIndex + 1;
            string range = first == last ? $"Entry {first} of {model.TotalEntries}"
                : $"Entries {first}-{last} of {model.TotalEntries}";
            int newer = model.TotalEntries - last;
            return newer > 0 ? $"{range}  ({newer} newer)" : range;
        }

        private string NavigationHint() => lastGamepad
            ? "[LB/RB] page  [B] close"
            : "[Arrows] page  [Home/End] ends  [Esc] close";

        private void RenderLedger()
        {
            const int width = 848;
            const int inset = 24;
            const int contentWidth = width - inset * 2;
            const int bodyTop = 110;
            var lines = model.VisibleLines;
            int lineCount = Mathf.Min(lines.Count, BodyRows);
            // Keep the full 26-row history inside the gameplay area without losing a line.
            int lineHeight = lineCount > 23 ? 18 : 20;
            int bodyHeight = lineHeight * Mathf.Max(6, lineCount);
            int height = bodyTop + bodyHeight + 96;
            if (_ledgerView == null) _ledgerView = LedgerModalView.Create(transform, "WorldLogLedger");
            _ledgerView.Begin(PopupCamera, width, height);
            _ledgerView.Card("World log", NavigationHint());
            DrawLedgerAction(new Rect(640, 12, 184, 42), lastGamepad ? "Y   Combat" : "Tab   Combat", true);
            _ledgerView.Label(new Rect(inset, 70, contentWidth, 26), EntryRange(), LMuted, 17, bold: true);
            _ledgerView.Box(new Rect(inset, 100, contentWidth, 1), LBorder);

            for (int i = 0; i < lineCount; i++)
            {
                var line = lines[i];
                if (model.IsTurnDivider(line))
                {
                    _ledgerView.Box(new Rect(inset + 12, bodyTop + i * lineHeight + lineHeight / 2, contentWidth - 24, 1), LBorder);
                    continue;
                }
                int x = line.IsHeader ? inset : inset + 12;
                _ledgerView.Label(new Rect(x, bodyTop + i * lineHeight, width - inset - x, lineHeight), line.Text,
                    line.IsHeader ? LGold : LInk, line.IsHeader ? 16 : 18, bold: line.IsHeader, fit: true);
            }

            int actionsY = height - 86;
            _ledgerOlder = new Rect(inset, actionsY, 126, 30);
            _ledgerNewer = new Rect(_ledgerOlder.xMax + 8, actionsY, 126, 30);
            _ledgerClose = new Rect(width - inset - 104, actionsY, 104, 30);
            DrawLedgerAction(_ledgerOlder, "‹  Older", model.HasOlder);
            DrawLedgerAction(_ledgerNewer, "Newer  ›", model.HasNewer);
            DrawLedgerAction(_ledgerClose, "Close", true);
            _ledgerView.End();
        }

        private void DrawLedgerAction(Rect bounds, string text, bool enabled)
        {
            _ledgerView.Frame(bounds, LBorder, enabled ? LSelected : LBackground);
            _ledgerView.Label(bounds, text, enabled ? LInk : LMuted, 16, TextAnchor.MiddleCenter);
        }
        void ClearRegion()
        {
            if(!drawn)return;
            for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
            {var at=new Vector3Int(originX+x,topY-y,0);if(Tilemap!=null)Tilemap.SetTile(at,null);if(BgTilemap!=null)BgTilemap.SetTile(at,null);}
            drawn=false;
        }
        void Text(int x,int y,string value,Color color)
        {if(value==null)return;for(int i=0;i<value.Length&&x+i<Width-2;i++)Char(x+i,y,value[i],color);}
        void Char(int x,int y,char value,Color color)
        {
            if(Tilemap==null)return;var tile=CP437TilesetGenerator.GetUiTile(Cp437.Map(value));if(tile==null)return;
            var at=new Vector3Int(originX+x,topY-y,0);Tilemap.SetTile(at,tile);Tilemap.SetTileFlags(at,TileFlags.None);Tilemap.SetColor(at,color);
        }
    }
}
