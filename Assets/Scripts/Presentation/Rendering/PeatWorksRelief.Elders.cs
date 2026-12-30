using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private (int x, int y, int variant) elderSite = (-1, -1, -1);
        internal bool HasElderSite => grove && glade != null && elderSite.variant >= 0;
        private Tile[] trunks, roots, flares;
        internal Tile ElderFlare { get; private set; }
        private bool triedElders;
        internal Tile ElderHere { get; private set; }
        internal Color ElderLight => Color.Lerp(Color.white, new Color(.49f,.56f,.73f), Step / (float)DuskSteps);

        // The widest elder branch reaches 44 pixels from center. At 16 px
        // per cell it grazes column three. Allow one more for a small crown.
        private const int ElderClearance = GrovelandsCompositionPlan.ElderClearance;

        // Rank only isolated trees in the original planting. Felling, fruit,
        // visibility and formation clearances must never promote a replacement.
        internal static (int x, int y, int variant) ElderSite(GrovelandsCompositionPlan plan)
        {
            var site = (-1, -1, -1);
            if (plan != null && plan.Site.Current)
                return plan.Elder is { } root
                    ? (root.x,root.y,(int)(TreeHash(plan,root.x,root.y) >> 30)) : site;
            if (plan == null || plan.Character == "young fringe" ||
                !GrovelandsCompositionPlan.IsWildernessZone(plan.ZoneID)) return site;

            // Only the northernmost tree of a column can have an open backdrop.
            const int lastRow = 16;
            System.Span<int> first = stackalloc int[Zone.Width];
            for (int x=0; x<Zone.Width; ++x)
            {
                int y=2;
                while (y<=lastRow && plan.PlantingAt(x,y)!="Tree") ++y;
                first[x]=y;
            }

            int best = 100;
            for (int x=ElderClearance+1; x<Zone.Width-ElderClearance-1; ++x)
            {
                int y=first[x];
                if (y<6 || y>lastRow) continue;
                int rank=plan.Roll(x,y,397);
                if (rank>=best) continue;
                bool clear=true;
                for (int dx=1; dx<=ElderClearance && clear; ++dx)
                    clear=first[x-dx]>y && first[x+dx]>y;
                // Keep the core of the trunk off the travel lanes.
                for (int row=0; row<=y && clear; ++row)
                    clear=!plan.IsApproach(x-1,row) && !plan.IsApproach(x,row) && !plan.IsApproach(x+1,row);
                if (!clear) continue;
                best=rank;
                site=(x,y,(int)(TreeHash(plan,x,y) >> 30));
            }
            return site;
        }

        // Older saves may have a different planting. Leave both trees ordinary
        // in that case, even when a smaller tree starts outside the field of view.
        private void PrepareElder(Zone zone, GrovelandsCompositionPlan plan)
        {
            elderSite=ElderSite(plan);
            if (elderSite.variant<0) return;
            // Leave the root flare clear of the raised bank and its apron.
            // A portable basket, a passerby or a fallen branch must never
            // change the skyline. Only the installed footprint counts.
            if (zone.UpperLayout is { } layout)
            {
                for (int row=elderSite.y-2; row<=elderSite.y+1; ++row)
                for (int col=elderSite.x-2; col<=elderSite.x+2; ++col)
                    if (layout.TryStair(col,row,out _) || layout.TrySupport(col,row,out _))
                    {
                        elderSite=(-1,-1,-1);
                        return;
                    }
            }
            for (int y=0; y<=elderSite.y; ++y)
            for (int x=elderSite.x-ElderClearance; x<=elderSite.x+ElderClearance; ++x)
            {
                if (x==elderSite.x && y==elderSite.y) continue;
                foreach (var obj in zone.GetCell(x,y).Objects)
                    if (obj.BlueprintName=="Tree")
                    {
                        elderSite=(-1,-1,-1);
                        return;
                    }
            }
        }

        private static uint TreeHash(GrovelandsCompositionPlan plan, int x, int y)
        {
            int worldX=plan.WorldX*Zone.Width+x, worldY=plan.WorldY*Zone.Height+y;
            uint v = unchecked((uint)(worldX*982451653 ^ worldY*961748927) ^ (uint)plan.Seed*0x9e3779b9u);
            v = unchecked((v ^ (v >> 16))*0x7feb352du);
            v = unchecked((v ^ (v >> 15))*0x846ca68bu);
            return v ^ (v >> 16);
        }

        private bool EnsureElders()
        {
            if (triedElders) return trunks != null;
            triedElders = true;
            const int width=96, height=768, count=4;
            var sheet = Resources.Load<Texture2D>("Sprites/Live16x24/grovelands-elders");
            if (!sheet || sheet.width != count*width || sheet.height != height) return false;
            Tile Cut(int left, int w, int h)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = Sprite.Create(sheet, new Rect(left,0,w,h), new Vector2(.5f,12f/h),
                    16,0,SpriteMeshType.FullRect);
                tile.colliderType = Tile.ColliderType.None;
                return tile;
            }
            trunks = new Tile[count];
            roots = new Tile[count];
            flares = new Tile[count];
            for (int i=0; i<count; ++i)
            {
                // The exact center foot also occupies the existing, selectable
                // foreground square. No tall pieces occupy cells farther north.
                trunks[i] = Cut(i*width,width,height);
                flares[i] = Cut(i*width,width,24);
                roots[i] = Cut(i*width+(width-16)/2,16,24);
            }
            return true;
        }

        private Tile ElderAt(out Tile root)
        {
            int index = elderSite.variant;
            root = roots[index];
            ElderFlare = flares[index];
            return trunks[index];
        }

        private void ReleaseElders()
        {
            if (trunks == null) return;
            for (int i=0; i<trunks.Length; ++i)
            {
                PeatWorksPalette.Release(trunks[i].sprite);
                PeatWorksPalette.Release(roots[i].sprite);
                PeatWorksPalette.Release(trunks[i]);
                PeatWorksPalette.Release(roots[i]);
                PeatWorksPalette.Release(flares[i].sprite);
                PeatWorksPalette.Release(flares[i]);
            }
            trunks=roots=flares=null;
            ElderFlare=null;
        }
    }
}
