using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // A short return projects over the cool cell. A blank wall above
        // an exposed bed, or an undisclosed neighbor, keeps ordinary brick.
        int WaysideWall(Zone z,int x,int y,int masonry)
        {
            int joins=(masonry-Wall)&15;
            if (!openFlats || outlying || Polished) return masonry;
            if ((joins&5)==0 &&
                z.GetCell(x,y+1) is { IsVisible:true,Explored:true,IsInterior:true } &&
                z.TileState.Get(x,y+1) is not { IsEmpty:false } &&
                Floor(z,x,y+1) is 1 or Track or Clay or Gravel or ChalkBed)
                return Corbel+(joins>>1&1)+(joins>>2&2);
            // Only stone standing in exposed native sand can accumulate a
            // drift. Keep paving, replacement floors and bare fixtures exact.
            if (imprint.Masonry==BeatingForms.WallWear.Plain ||
                Floor(z,x,y) is not (1 or Track or Clay or Gravel or ChalkBed) ||
                z.TileState.Get(x,y) is { IsEmpty:false }) return masonry;
            // Advance along the face in world space. A hidden neighbor
            // can close a joint but cannot move the drift sideways.
            int course=(joins&4)!=0 ? y+3*x : x+3*y;
            if(imprint.Masonry==BeatingForms.WallWear.Salt)
                return Weathered+16*(course&3)+joins;
            int phase=(joins&4)!=0 ? course&3 : DriftPhase(x,y);
            return Drift+16*phase+joins;
        }

        static int DriftPhase(int x,int y)=>(x+3*y+4)&7;

        // Paint the last few grains on the actual floor below the course.
        // The receiving cell owns this mark so a foot can cross it. Consult
        // only this cell and the disclosed row immediately to its north.
        internal bool SandAtFeet(Zone z,Cell cell,ref Tile detail,ref Color tint)
        {
            if(imprint.Masonry!=BeatingForms.WallWear.Scoured || !openFlats || outlying || Polished ||
                cell is not { IsVisible:true,Explored:true,IsInterior:false,Level:WalkLevel.Ground,Y:>0 })return false;
            int x=cell.X,y=cell.Y;
            if(z.GetCell(x,y-1) is not { IsVisible:true,Explored:true,Objects:{ Count:>=2 } } ||
                !Meets(z,x,y-1,Wall) || Floor(z,x,y-1) is not (1 or Track or Clay or Gravel or ChalkBed) ||
                Floor(z,x,y) is not (1 or Track or Clay or Gravel or ChalkBed) ||
                z.TileState.Get(x,y-1) is { IsEmpty:false } || z.TileState.Get(x,y) is { IsEmpty:false } ||
                z.UpperLayout is { } layout && (layout.TrySupport(x,y,out _) || layout.TryStair(x,y,out _)))return false;
            int sides=(Meets(z,x+1,y-1,Wall)?1:0)+(Meets(z,x-1,y-1,Wall)?2:0);
            if(sides==0)return false;
            detail=Get(Skirt+8*sides+DriftPhase(x,y-1));
            tint=light;
            return true;
        }

        // The broad toe sits downwind of the steepest part. A broken
        // ripple and a scatter of grains fade into the local substrate.
        void SandFoot(int phase,int mask)
        {
            for(int x=0;x<W;x++)
            {
                int u=phase*W+x;
                int h=BeatingForms.DriftHeight(u,mask);
                if(h==0)continue;
                int reach=System.Math.Min(h+1,u switch
                {
                    <8=>1, <13=>2, <17=>4, <23=>5, <29=>7, <36=>6, <45=>5,
                    <52=>4, <56=>3, <62=>2, <88=>1, <95=>2, <103=>3, <111=>2, _=>1
                });
                for(int y=0;y<reach;y++)
                {
                    int c=BeatingForms.DriftInk(u,h+y);
                    if(u-y*3 is >=24 and <=26 && y is 2 or 3)c=0xeeb277;
                    if(u is >=22 and <=28 && y==4)c=0xc37854;
                    if(u is >=12 and <=14 && y==0)c=0xa15a44;
                    if(u is >=44 and <=50 && y==1)c=0xeba969;
                    Dot(x,y,c,y==reach-1?158:255);
                }
                Dot(x,reach,0x693740,u<22?138:80);
                if(u is 9 or 10 or 18 or 30 or 43 or 44 or 52 or 65 or 98 or 108)
                    Dot(x,reach+2,0xf8c28a,167);
                if(u is >=38 and <42 or >=55 and <59 or >=86 and <89)
                    Dot(x,reach+1,0xe79c69,170);
            }
            if(phase==2 && (mask&2)!=0)Bar(9,7,3,0xf2b77a,149);
            if(phase==3 && (mask&2)!=0)Bar(5,6,4,0xd3865b,128);
            if(phase==4 && (mask&8)!=0)
            {
                Bar(2,2,7,0xd58657,149);Bar(4,1,3,0xeeb379,159);
                Dot(11,2,0xf1bd85,138);
            }
        }

        // Natural beds are ordinary terrain with a saved soil marker. The
        // marker survives harvest. Moisture belongs to the living plant.
        internal bool CropBed(Zone zone,Cell cell,in FlatPixelGreyboxCell flat,
            ref Tile front,ref Tile detail,ref Color tint)
        {
            if (!openFlats || Polished || outlying || detail || flat.Remembered ||
                cell is not { IsVisible:true, Explored:true, Level:WalkLevel.Ground, IsInterior:false }) return false;
            Entity soil=null;
            foreach (var plant in cell.Objects)
            {
                if (plant.BlueprintName=="Sand" && plant.HasTag("Plantable")) { soil=plant; continue; }
                int ripe=plant.BlueprintName switch
                {
                    "CinderpeaCrop"=>2, "ShalebeanCrop"=>3, "SpurgrassCrop"=>4,
                    "SunbladderCrop"=>5, "ShadefanCrop"=>6, _=>-1
                };
                if (ripe<0 || !plant.HasTag("Crop") ||
                    plant.GetPart<CropPart>() is not { HarvestAtMaturity:true,GrowthStage:>=0 and <=2 } crop ||
                    crop.ParentEntity!=plant || !CropTime.IsCurrentOwner(crop,zone) || !cell.ShowsOccupant(plant) ||
                    !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,plant,out var r) || r.RenderLayer!=4 ||
                    !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant) ||
                    !string.IsNullOrEmpty(r.GlyphVariants) || !string.IsNullOrEmpty(r.Tile) ||
                    zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false } ||
                    Floor(zone,cell.X,cell.Y) is not (1 or Track or Clay or Gravel or ChalkBed)) continue;
                int stage=crop.GrowthStage;
                var species=BiomeCropCatalog.ByBlueprint(plant.BlueprintName);
                if (species==null || crop.YieldBlueprint!=species.YieldBlueprint ||
                    crop.SeedYieldBlueprint!=species.SeedBlueprint || crop.StageGlyphsRaw!=species.StageGlyphsRaw ||
                    crop.StageColorsRaw!=species.StageColorsRaw || r.ColorString!=crop.ColorForStage(stage) ||
                    r.RenderString!=(stage==0 ? "." : stage==1 ? ";" : "T")) continue;
                detail=Get(SeedBed+(crop.MoistureTicks>0 ? 1:0));
                tint=light;
                if (flat.Owner==plant && front)
                    front=Get(WildCrop+(stage<2 ? stage : ripe));
                return true;
            }
            if (soil==null || zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false } ||
                !FlatPixelBeatingMaterialsCatalog.PreparedSand(zone,cell,soil) ||
                Floor(zone,cell.X,cell.Y) is not (1 or Track or Clay or Gravel or ChalkBed)) return false;
            if (flat.Owner==soil) front=null;
            detail=Get(SeedBed);
            tint=light;
            return true;
        }

        void SeedPocket(bool wet)
        {
            int earth=wet ? 0x59353a : 0x925448, rim=wet ? 0x955750 : 0xd88957;
            Bar(3,18,8,earth,121); Bar(2,19,12,earth,160);
            Bar(1,20,13,earth,172); Bar(3,21,9,earth,157); Bar(6,22,5,earth,86);
            Bar(4,19,5,earth); Bar(6,20,6,earth);
            Bar(2,20,3,rim); Bar(9,21,4,rim); Dot(13,19,rim);
            Bar(2,21,2,Straw); Dot(5,22,rim); Dot(1,18,earth,143);
            if (wet) { Bar(3,19,2,0x85949a); Dot(11,20,0xc5bab1); }
        }

        // Reveal no contents through a wall, an unseen tile or a custom prop.
        // A real roll can survive the destruction of the wall beside it.
        bool PlainBedding(Zone zone,int x,int y,Entity e)
        {
            if (!openFlats || Polished || outlying || e?.BlueprintName!="Bedroll" ||
                e.SpatialZone!=zone || zone.GetCell(x,y) is not { IsVisible:true, Explored:true, IsInterior:false } c ||
                zone.GetEntityCell(e)!=c || !c.ShowsOccupant(e) || !e.HasTag("Furniture") ||
                e.GetPart<BedPart>()?.ParentEntity!=e ||
                e.GetPart<PhysicsPart>() is not { Solid:false, InInventory:null, Equipped:null } p || p.ParentEntity!=e ||
                e.GetPart<RenderPart>() is not { RenderString:"=", RenderLayer:5, ColorString:"&w" } r ||
                r.ParentEntity!=e || !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant) ||
                !string.IsNullOrEmpty(r.GlyphVariants) || !string.IsNullOrEmpty(r.Tile) ||
                e.GetPart<DestructiblePart>() is { Gone:true } || zone.TileState.Get(x,y) is { IsEmpty:false })
                return false;
            return Floor(zone,x,y) is 1 or Track or Clay or Gravel or ChalkBed;
        }

        // Leave the body completely untouched. Paint its original bedding
        // on the existing decoration layer only while the body is on it.
        internal void BeddingAtFeet(Zone zone,Cell c,Entity actor,ref Tile detail,ref Color tint)
        {
            if (!openFlats || c.Level!=WalkLevel.Ground || !c.ShowsOccupant(actor) ||
                zone.GetEntityCell(actor)!=c || c.GetTopVisibleObject()!=actor) return;
            foreach (var e in c.Objects)
            {
                if (e.BlueprintName!="Bedroll" || !PlainBedding(zone,c.X,c.Y,e)) continue;
                detail=Get(SpreadRoll);
                tint=standingLight;
                return;
            }
        }
    }
}
