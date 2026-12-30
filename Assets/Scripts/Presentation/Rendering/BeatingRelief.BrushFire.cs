using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        internal Texture2D FireSheet {get; private set;}

        void DrawFire()
        {
            for(int fuel=0;fuel<HeatFrames;fuel++)
            {
                Start(Track+fuel);
                if(!openFlats){ BurningTwigs(fuel); continue; }
                Foot();
                Forms.BrushFire(fuel,5,0);
                Stamp();
            }
        }

        // Only a disclosed live fire needs the additional 288 KiB. Generate
        // directly in the upload buffer and leave no readable copy behind.
        // The first four tiles still share the ordinary brush sheet.
        void EnsureFireSheet()
        {
            if(FireSheet) return;
            const int rows=3*BeatingForms.FirePoses*HeatFrames/Columns;
            var sheet=new Texture2D(Width,rows*H,TextureFormat.RGBA32,false)
            {
                name="Beating • standing fire", hideFlags=HideFlags.HideAndDontSave,
                filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            var buffer=sheet.GetRawTextureData<Color32>();
            for(int wind=-1;wind<=1;wind++)
            for(int frame=0;frame<BeatingForms.FirePoses;frame++)
            for(int fuel=0;fuel<HeatFrames;fuel++)
            {
                // Preserve the column modulo four so the shader can read
                // the stage from either half of the existing stand.
                int slot=HeatFrames*((wind+1)*BeatingForms.FirePoses+frame)+(Track+fuel)%HeatFrames;
                int first=slot%Columns*W+(slot/Columns*H+H-1)*Width;
                Forms.BrushFire(fuel,frame,wind);
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int ink=forms.Pixels[y*W+x];
                    buffer[first-y*Width+x]=ink==0 ? FootInk(x,y) :
                        new Color32((byte)(ink>>16),(byte)(ink>>8),(byte)ink,255);
                }
            }
            sheet.Apply(false,true);
            FireSheet=sheet;
        }

        internal bool FireTile(Tile tile)
        {
            if(!openFlats || !tile || (tile!=tiles[BrushFire] && tile!=tiles[BrushFire+1] &&
               tile!=tiles[BrushFire+2] && tile!=tiles[BrushFire+3]))return false;
            EnsureFireSheet();
            return true;
        }

        // Only behind the upper end. A side stair is recorded at both
        // ends, but a lower approach never puts the hood this high.
        internal static bool BehindSideLanding(Zone zone,int x,int y) =>
            zone.HasFirebreak && y+2<Zone.Height &&
            zone.UpperLayout.TrySupport(x,y+2,out var support) && support==UpperSupport.Solid &&
            zone.UpperLayout.TryStair(x,y+2,out var foot) && foot.y==y+2;

        internal static bool NativeTinder(Entity e) =>
            e?.BlueprintName=="DryBrush" && e.HasTag("Vegetation") &&
            e.GetPart<RenderPart>() is {Visible:true,RenderString:"\""} r &&
            string.IsNullOrEmpty(r.VisualID) && string.IsNullOrEmpty(r.VisualVariant) &&
            e.GetPart<PhysicsPart>() is { InInventory:null,Equipped:null };

        internal static int BurningBrush(Zone zone,Cell c,Entity e)
        {
            if(!NativeTinder(e) || c is not {Level:WalkLevel.Ground, IsVisible:true,Explored:true} ||
                !e.HasEffect<BurningEffect>() || e.GetPart<DestructiblePart>() is not {Gone:false,HP:>0} life ||
                zone.GetEntityCell(e)!=c || !FlatPixelFallbackCatalog.CurrentOwner(zone,c,e,out _) ||
                !c.ShowsOccupant(e)) return 0;
            return Math.Min(life.HP,HeatFrames);
        }

        internal Tile FireUnderfoot(Zone zone,Cell c)
        {
            if(!openFlats || c.Objects.Count<2)return null;
            foreach(var e in c.Objects)
            {
                if(e.BlueprintName!="DryBrush")continue;
                int fuel=BurningBrush(zone,c,e);
                if(fuel>0)
                {
                    EnsureFireSheet();
                    return Get(BrushFire+fuel-1);
                }
            }
            return null;
        }
    }
}
