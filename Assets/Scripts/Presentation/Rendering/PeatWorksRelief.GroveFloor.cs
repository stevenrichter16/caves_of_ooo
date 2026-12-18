using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private readonly Texture2D groveGrass = Resources.Load<Texture2D>(FlatPixelGrovelandsMaterialsCatalog.GroundResourcePath);
        private readonly HashSet<int> mendleaf = new HashSet<int>();
        private int[] duff;
        private readonly Tile[] forestFrames = new Tile[4];
        private string gladeID;
        private int gladeSeed;
        private bool raining;
        private int showerWindow = -1;

        // A corner belongs to all four adjoining cells. Soil wear only follows
        // the generator's broad approaches. It cannot describe the current
        // contents of a cell, clear a path or predict whether a route is safe.
        private void PrepareGrove(Zone zone)
        {
            int seed = WorldLocationContext.For(zone).WorldSeed;
            if (gladeID == zone.ZoneID && gladeSeed == seed) return;
            var plan = GrovelandsCompositionPlan.Create(zone.ZoneID, seed);
            const int stride = Zone.Width + 1;
            System.Span<byte> corners = stackalloc byte[stride * (Zone.Height + 1)];
            for (int y=0; y<=Zone.Height; y++)
            for (int x=0; x<=Zone.Width; x++)
            {
                int a = Mathf.Max(0,x-1), b = Mathf.Min(Zone.Width-1,x);
                int c = Mathf.Max(0,y-1), d = Mathf.Min(Zone.Height-1,y);
                int count = (plan.IsApproach(a,c)?1:0) + (plan.IsApproach(b,c)?1:0)
                    + (plan.IsApproach(a,d)?1:0) + (plan.IsApproach(b,d)?1:0);
                // Light grass fringes the track. Larger shaded patches interrupt the glades.
                int wx=plan.WorldX*Zone.Width+x, wy=plan.WorldY*Zone.Height+y;
                int patch=Pattern((wx+wy/4)/5,(wy+wx/6)/3);
                bool cool=patch < 9 || plan.Canopy(x,y)>.56 && patch < 26;
                corners[y*stride+x]=(byte)(count==4 ? 2 : count>0 || !cool ? 1 : 0);
            }
            duff ??= new int[Zone.Width*Zone.Height];
            for (int y=0; y<Zone.Height; y++)
            for (int x=0; x<Zone.Width; x++)
            {
                int i=y*stride+x;
                int code = corners[i]+3*corners[i+1]+9*corners[i+stride]+27*corners[i+stride+1];
                duff[y*Zone.Width+x]=PeatWorksPalette.MossFrame(code,Pattern(x+plan.WorldX*Zone.Width,y+plan.WorldY*Zone.Height));
            }
            gladeID=zone.ZoneID;
            gladeSeed=seed;
            showerWindow=-1;
        }

        // The player can wait out a shower without moving. Repaint just the
        // previously painted plants on that transition. No per-frame search.
        internal void CheckGroveRain(Zone zone, ZoneRenderer renderer)
        {
            if (!grove || zone.ZoneID!=gladeID || !RefreshRain(zone)) return;
            foreach (int cell in mendleaf)
                renderer.MarkCellDirty(cell%Zone.Width,cell/Zone.Width,"Mendleaf.Rain");
        }

        private bool RefreshRain(Zone zone)
        {
            int tick=WorldClock.CurrentTick, window=tick/RegionalWeather.WindowTicks;
            if (showerWindow==window) return false;
            showerWindow=window;
            bool wet=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion).Raining;
            if (raining==wet) return false;
            raining=wet;
            return true;
        }

        private void GroveGround(Zone zone,int x,int y,Tile original,ref Tile ground)
        {
            if (original is null) return;
            // Most cells use the same four source tiles. Avoid crossing into
            // Unity to read the sprite and texture again for every grass cell.
            if (!ReferenceEquals(original,forestFrames[0]) && !ReferenceEquals(original,forestFrames[1])
                && !ReferenceEquals(original,forestFrames[2]) && !ReferenceEquals(original,forestFrames[3]))
            {
                if (!groveGrass || !original || !original.sprite || original.sprite.texture!=groveGrass) return;
                int slot=(int)original.sprite.rect.x/16;
                if ((uint)slot<forestFrames.Length)forestFrames[slot]=original;
            }
            if (zone.TileState.Get(x,y) is not { IsEmpty:false })
                ground=At(duff[y*Zone.Width+x]);
        }

        private static bool Herb(Entity owner) =>
            owner.GetPart<RenderPart>() is { Visible:true, RenderString:"\"", RenderLayer:4 } render
            && render.ParentEntity==owner && string.IsNullOrEmpty(render.VisualID)
            && string.IsNullOrEmpty(render.VisualVariant) && string.IsNullOrEmpty(render.GlyphVariants)
            && FlatPixelOpeningArtCatalog.ValidWorksHarvest(owner,"MendleafSprig");

        private int? GrovePlant(Zone zone,int x,int y,Entity owner)
        {
            int v=(Pattern(x,y/3)+3*y)%8;
            switch(owner.BlueprintName)
            {
                case "VineWall":
                    return VineFrame(zone,x,y,owner)-PeatWorksPalette.Hurdle+PeatWorksPalette.Briar;
                case "Bush":
                    return PeatWorksPalette.Fern+v;
                case "FruitingBody":
                    return PeatWorksPalette.Fan+v;
                case "MendleafPlant" when Herb(owner):
                    var cell=zone.GetCell(x,y);
                    bool fold=raining && !cell.IsInterior && leafSlices[y*Zone.Width+x]==0
                        && !ShadePart.VisibleFixtureFromAbove(zone,cell);
                    return PeatWorksPalette.HealingLeaf+v%4+(fold?4:0);
                default: return null;
            }
        }
    }
}
