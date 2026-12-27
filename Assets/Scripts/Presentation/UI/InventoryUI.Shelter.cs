using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;
using SiteState = CavesOfOoo.Core.ShelterSite.State;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        ShelterSite _site;
        static readonly string[] SiteDirections = { "north", "east", "south", "west" };

        void CloseStaleSite()
        {
            _site = null;
            _itemActionPopup = null;
            Rebuild();
            ClampCursor();
            Render();
        }

        void SiteControl(int control)
        {
            if (_site == null) return;
            if (!_site.Current(PlayerEntity, CurrentZone, _itemActionPopup?.Item)) { CloseStaleSite(); return; }
            if (_site.Pending)
            {
                if (control == 0) _site.SaveTrace();
                else if (control == 5) _site.CancelTrace();
            }
            else if (control == 6) _site.Trace();
            else if (control == 7) _site.Flip();
            else if (control == 5) _site = null;
            else if (control == 0) _site.Rotate();
            else if (control is >= 1 and <= 4) _site.Shift(control - 1);
            Render();
        }

        void HandleSiteInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape)) SiteControl(5);
            else if (InputHelper.GetKeyDown(KeyCode.Return)) SiteControl(0);
            else if (InputHelper.GetKeyDown(KeyCode.T) || NativeGamepadInput.GetKeyDown(KeyCode.I)) SiteControl(6);
            else if (InputHelper.GetKeyDown(KeyCode.Tab)) SiteControl(7);
            else if (InputHelper.GetKeyDown(KeyCode.UpArrow)) SiteControl(1);
            else if (InputHelper.GetKeyDown(KeyCode.RightArrow)) SiteControl(2);
            else if (InputHelper.GetKeyDown(KeyCode.DownArrow)) SiteControl(3);
            else if (InputHelper.GetKeyDown(KeyCode.LeftArrow)) SiteControl(4);
        }

        static string SitePart(char mark) => mark switch
        {
            '#' => "Wall", 'D' => "Door", 'A' => "Awning", 'B' => "Box", 'W' => "Bench", _ => "Floor"
        };

        static Color SiteColor(SiteState state) => state switch
        {
            SiteState.Here or SiteState.Stone => LGreen,
            SiteState.Edge or SiteState.Blocked or SiteState.Hazard => LRed,
            SiteState.Add or SiteState.Move => LGold,
            _ => LMuted
        };

        void RenderSite()
        {
            if (!_site.Current(PlayerEntity, CurrentZone, _itemActionPopup?.Item)) { CloseStaleSite(); return; }
            var view = _site.Inspect();
            var frame = new Rect(100, 60, 1080, 680);
            _ledgerModalBounds = LedgerPaintRect(frame);
            LFrame(frame, LBorder, LPanel);
            LBox(new Rect(100, 60, 5, 66), LGold);
            bool pad = NativeGamepadInput.ShowHints;
            string name = _itemActionPopup.Item.GetDisplayName();
            LLabel(new Rect(134, 76, 510, 38), $"{name}    /    {_site.Size} by {_site.Size}", LInk, 30);
            LLabel(new Rect(674, 80, 157, 34), _site.Side, LGold, 22);
            LLabel(new Rect(840, 84, 309, 28), "Preview only · no time spent", LMuted, 18);
            LBox(new Rect(130, 126, 1020, 1), LBorder);
            LLabel(new Rect(132, 148, 224, 31), "Door " + SiteDirections[_site.Turns], LGold, 24);
            var step = view.Approach;
            LLabel(new Rect(355, 152, 286, 26), "Outside step " + step.ToString().ToLowerInvariant(),
                step == SiteState.Open ? LGreen : SiteColor(step));

            int cols = _site.Size;
            float width = 505f / cols, height = 405f / cols;
            for (int y = 0; y < cols; y++)
            for (int x = 0; x < cols; x++)
            {
                var tile = view.Tiles[x,y];
                var state = tile.State;
                var color = SiteColor(state);
                float px = 132 + width * x, py = 196 + height * y;
                LFrame(new Rect(px, py, width - 5, height - 5), tile.Reader ? LGold : LBorder,
                    state is SiteState.Here or SiteState.Stone ? LSelected : LBackground);
                string label = state switch
                {
                    SiteState.Here => tile.ThinShade ? "Torn" : "Built",
                    SiteState.Move => "Step off",
                    SiteState.Add => "Planned",
                    _ => state.ToString()
                };
                LLabel(new Rect(px + 10, py + height / 2 - 27, width - 16, 24),
                    SitePart(tile.Mark), tile.Mark == 'o' ? LMuted : LInk, 19);
                LLabel(new Rect(px + 10, py + height / 2, width - 16, 22),
                    tile.Reader && state == SiteState.Open ? "You" : label, tile.Reader ? LGold : color, 17);
            }

            const float left = 674;
            string summary = $"{view.Here} in place" + (view.Stone > 0 ? $"    ·    {view.Stone} stone" : "");
            LLabel(new Rect(left, 148, 455, 30), summary, LGreen, 24);
            void Row(float y, string part, string total, string here, string pack, string need, Color color, Color needColor)
            {
                LLabel(new Rect(left, y, 165, 26), part, color);
                LLabel(new Rect(860, y, 66, 26), total, color);
                LLabel(new Rect(934, y, 66, 26), here, color);
                LLabel(new Rect(1008, y, 66, 26), pack, color);
                LLabel(new Rect(1082, y, 66, 26), need, needColor);
            }
            Row(207, "Part", "Plan", "Here", "Pack", "Need", LMuted, LMuted);
            LBox(new Rect(left, 244, 470, 1), LBorder);
            int spacing = view.Parts.Count == 5 ? 32 : 40;
            int line = 0, extra = 0;
            bool unknown = false;
            foreach (var (part, here, missing, uncertain) in view.Parts)
            {
                string title = part.Mark == '#' ? "Wall panels" : SitePart(part.Mark);
                Row(255 + spacing * line++, title, part.Needed.ToString(), here.ToString(), part.Packed.ToString(),
                    uncertain ? "?" : missing.ToString(), LInk, missing > 0 ? LGold : LGreen);
                unknown |= uncertain;
                extra += missing;
            }
            LBox(new Rect(left, 427, 470, 1), LBorder);
            string stock = view.Restricted ? "You can’t build in this area."
                : unknown ? "Check unseen squares before buying." : extra == 0 ? "No extra parts needed"
                : $"Short by {extra} " + (extra == 1 ? "part" : "parts") + " for this layout.";
            LLabel(new Rect(left, 447, 476, 30), stock, view.Restricted ? LRed : extra == 0 ? LGreen : LGold, 21);
            string check = view.Restricted ? "Try a clearing outside town."
                : view.WallAtDoor ? "Try moving the wall at the doorway."
                : view.Problems > 0 ? "Shift the plan or clear the marked squares."
                : step == SiteState.Blocked || step == SiteState.Hazard ? "Try another entrance or clear the step."
                : view.Unknown > 0 || step == SiteState.Unseen ? "Move closer to see the rest of the site."
                : "Move the outline to compare sites.";
            if (_site.Pending) check = "Save the layout on the back of this sheet?";
            else if (_site.Message != null) check = _site.Message;
            LLabel(new Rect(left, 504, 476, 30), check, _site.Warning && _site.Message != null ? LGold : LInk, 19);
            if (view.ThinShade || view.LoadedBox)
            {
                string caution = view.ThinShade ? "Torn awning gives shade only." : "";
                if (view.LoadedBox) caution += (view.ThinShade ? "  " : "") + "Includes a loaded box.";
                LLabel(new Rect(left, 542, 476, 26), caution, LGold, 18);
            }
            string hint = view.Restricted ? "Read the plan for the full packing list."
                : pad ? "Interact beside a tile to place each part."
                    : "Use C beside a tile to place each part.";
            if (_site.Pending) hint = _site.OmitsBedroll
                ? "Bedrolls stay off the plan. Nothing moves."
                : "Only positions are copied. All goods stay here.";
            else if (!view.Restricted && !view.ThinShade && !view.LoadedBox)
                LLabel(new Rect(left, 542, 476, 26), "At a working bench, sketch a built room.", LMuted, 18);
            LLabel(new Rect(left, 575, 476, 26), hint, LMuted, 18);
            LBox(new Rect(130, 624, 1020, 1), LBorder);

            void Button(float x, float w, string title, int code)
            {
                var rect = new Rect(x, 654, w, 48);
                LFrame(rect, code == 0 ? LGold : LBorder, code == 0 ? LSelected : LBackground);
                LLabel(new Rect(x + 15, 665, w - 18, 26), title, code == 0 ? LGold : LInk);
                LHit(rect, LedgerHitKind.ShelterControl, code);
            }
            if (_site.Pending)
            {
                LLabel(new Rect(134, 665, 525, 26), "The printed drawing stays on the front.", LMuted);
                Button(715, 248, _site.SaveLabel + (pad ? "   [A]" : "   [Enter]"), 0);
                Button(980, 165, pad ? "B   Cancel" : "Cancel  [Esc]", 5);
                return;
            }
            LLabel(new Rect(134, 665, 86, 26), pad ? "D-pad" : "Arrows", LMuted);
            Button(220, 46, "W", 4);
            Button(272, 46, "N", 1);
            Button(324, 46, "S", 3);
            Button(376, 46, "E", 2);
            Button(440, 178, pad ? "X   Sketch" : "Sketch  [T]", 6);
            if (_site.CanFlip) Button(631, 126, pad ? "Y   Flip" : "Flip  [Tab]", 7);
            Button(770, 194, pad ? "A   Rotate" : "Rotate  [Enter]", 0);
            Button(980, 165, pad ? "B   Back" : "Back  [Esc]", 5);
        }
    }
}
