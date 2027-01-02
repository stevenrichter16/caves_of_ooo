using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // The fixed ground tint already includes day and night. Stacking
        // the fallback light on it draws a dark square around a remote pan.
        internal bool IsSaltworksTile(Tile tile) => (camp || vault || counter) && shelterSheet && tile && tile.sprite &&
            tile.sprite.texture==shelterSheet;

        static bool DisclosedPan(Zone z,int x,int y,in FlatPixelGreyboxCell flat) =>
            z.ZoneID==WellmeetCompositionPlan.ZoneID && !flat.Remembered && flat.NativeForeground &&
            flat.ForegroundTile && flat.Owner is {} pan &&
            (FlatPixelKitchenBrineCatalog.HasBrineBody(pan) || FlatPixelKitchenBrineCatalog.DryEvaporationBed(pan)) &&
            pan.GetPart<EvaporationBedPart>() is {} bed && bed.ParentEntity==pan && bed.Site==z.ZoneID &&
            bed.X==x && bed.Y==y && Disclosed(z,x,y,pan) && HasShelters(z);

        static bool PanLip(Zone z,Cell c,Entity e) =>
            e.BlueprintName=="SaltCrust" && e.HasTag("PanRim") &&
            FlatPixelFallbackCatalog.CurrentOwner(z,c,e,out _) &&
            FlatPixelBeatingMaterialsCatalog.OrdinaryGround(e);

        static bool JoinsLip(Zone z,int x,int y)
        {
            if(z.GetCell(x,y) is not { IsVisible:true, Explored:true } c)return false;
            foreach(var e in c.Occupants)
                if(PanLip(z,c,e))return true;
            return false;
        }

        void Saltwork(Zone z,int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Color color)
        {
            if(flat.Remembered || z.GetCell(x,y) is not { IsVisible:true, Explored:true } c)return;
            foreach(var e in c.Occupants)
            {
                if(!PanLip(z,c,e))continue;
                int m=(JoinsLip(z,x,y-1)?1:0)|(JoinsLip(z,x+1,y)?2:0)
                    |(JoinsLip(z,x,y+1)?4:0)|(JoinsLip(z,x-1,y)?8:0);
                ground=ShelterPiece(SaltEdge+m);
                color=light;
                return;
            }
        }

        // Changing cell ownership starts the step, before the feet arrive.
        // Keep walkable fittings planted on the existing lower layer.
        // A second prop, a spill or a hidden body retains ordinary priority.
        internal void ShelterBehindTraveler(Zone z,Cell cell,Entity actor,ref Tile tile,ref Color color)
        {
            if((!camp && !counter) || !shelterSheet || cell.Level!=WalkLevel.Ground || !cell.ShowsOccupant(actor) ||
                z.GetEntityCell(actor)!=cell || cell.GetTopVisibleObject()!=actor ||
                z.TileState.Get(cell.X,cell.Y) is { IsEmpty:false })return;
            int resting=-1;
            foreach(var e in cell.Occupants)
            {
                if(e==actor || !cell.ShowsOccupant(e) || e.HasTag("Terrain"))continue;
                if(resting>=0 || !FlatPixelFallbackCatalog.CurrentOwner(z,cell,e,out var r))return;
                if(counter)
                {
                    if(e.HasTag("Item") || e.HasTag("Creature") || e.GetPart<PhysicsPart>() is not { Solid:false } ||
                        e.GetPart<DestructiblePart>() is { Gone:true } or { HP:<=0 } ||
                        !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant) ||
                        !string.IsNullOrEmpty(r.GlyphVariants))return;
                    resting=PostFurniture(e,r,cell.X,cell.Y);
                    if(resting<0)return;
                }
                else
                {
                    if(e.BlueprintName!="GuestClothPole" || !FlatPixelSharedCampClothCatalog.CanonicalCloth(e))return;
                    resting=firstTent?OathFlag(cell.X,cell.Y):Unfurled;
                }
            }
            if(resting<0)return;
            tile=ShelterPiece(resting);
            color=light;
        }

        Tile ShelterBody(Zone z,int x,int y,in FlatPixelGreyboxCell flat,RenderPart r)
        {
            var q=flat.Owner;
            if(!FlatPixelFallbackCatalog.CurrentOwner(z,z.GetCell(x,y),q,out _) ||
                !string.IsNullOrEmpty(r.GlyphVariants))return null;
            if(q.HasTag("Creature"))
            {
                int pose=PeatWorksFigures.LocalBody(z,q);
                return pose<PeatWorksFigures.Watch?null:ShelterPiece(ResidentStart+pose-PeatWorksFigures.Watch);
            }
            int k;
            switch(q.BlueprintName)
            {
                case "LanternGroundMarker" when z.ZoneID==WellmeetCompositionPlan.ZoneID &&
                        q.HasTag("LanternGroundMarker") && r.RenderLayer==0 && r.RenderString=="." &&
                        q.GetProperty("SettlementId")==z.ZoneID &&
                        q.GetProperty("SettlementSiteId")==SettlementSiteDefinitions.VillageLanternSiteId:
                    k=r.ColorString switch { "&K" or "&w"=>0, "&y" or "&Y" or "&W"=>4, _=>-1 };
                    return k<0?null:ShelterPiece(LampScuff+k+Style(x,y)%4);
                case "TentWall" when FlatPixelSharedCampClothCatalog.CanonicalCloth(q):
                    int material=firstTent?Russet:Indigo;
                    int mask=(Shape(z,x,y,material)-material)&15;
                    return ShelterPiece(firstTent?GreatWall(x,y,mask):ClothForm(x,y,mask));
                case "GuestClothPole" when FlatPixelSharedCampClothCatalog.CanonicalCloth(q):
                    return ShelterPiece(firstTent?OathFlag(x,y):Unfurled);
                case "PanScales" when r.RenderString=="s" && q.GetPart<PlaceSiteObjectPart>()?.ParentEntity==q:
                    k=r.ColorString switch { "&y"=>0,"&W"=>1,"&c"=>2,"&Y"=>3,_=>-1 };
                    return k<0?null:ShelterPiece(Balance+k);
                case "WellmeetGuestLocker" when r.RenderString=="=" && r.ColorString=="&w" &&
                        q.GetPart<ContainerPart>()?.ParentEntity==q:
                    return ShelterPiece(GuestChest);
                case "BrinePool" when DisclosedPan(z,x,y,flat):
                    var bed=q.GetPart<EvaporationBedPart>();
                    var state=z.TileState.Get(x,y);
                    if(q.GetPart<LiquidPoolPart>().Volume==0)
                        return state==null || state.IsEmpty?ShelterPiece(bed.Crusted?SaltCake:DryPan):null;
                    // F6 may restore a full reservoir before its projected
                    // coating. Draw the actual water inside the basin only.
                    // Never infer a film on the cell or mask a different layer.
                    if(state==null || state.IsEmpty)
                        return q.GetPart<TileStateSourcePart>() is { RequiresLiquid:true, Coating:"brine" }
                            && !bed.Crusted?ShelterPiece(Seawater):null;
                    return FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(state)?ShelterPiece(Seawater):null;
                case "Well" when r.RenderString=="O" && q.GetPart<WellPart>() is {} well && well.ParentEntity==q:
                    var water=q.GetPart<LiquidPoolPart>();
                    if(water!=null && (water.ParentEntity!=q || water.LiquidId!="water"))return null;
                    bool dry=(water?.Volume??well.Stock)==0;
                    if(!FlatPixelWellmeetWellCatalog.HasKnownRole(q))
                    {
                        if(firstTent)return ShelterPiece(Lift+(x==40 && y==12?2:0)+(dry?1:0));
                        return ShelterPiece(Fresh+(dry?1:0));
                    }
                    if(!flat.NativeForeground)return null;
                    k=PeatWorksRelief.Repair(z,q,SettlementSiteDefinitions.MainWellSiteId);
                    return k<0?null:ShelterPiece((dry?UsedBox:SpringBox)+k);
                case "Rock" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(q,z.TileState.Get(x,y),x,y)>=0:
                    return Get(Boulder+Style(x,y)%8);
                case "Oven" when r.RenderString=="#":
                    k=PeatWorksRelief.Repair(z,q,SettlementSiteDefinitions.VillageOvenSiteId);
                    return k<0?null:ShelterPiece(Flue+k);
                case "WatchLantern" when r.RenderString=="!":
                    k=PeatWorksRelief.Repair(z,q,SettlementSiteDefinitions.VillageLanternSiteId);
                    return k<0?null:ShelterPiece(Lantern+k);
                case "Bed" when r.RenderString=="=" && r.ColorString=="&W" && q.GetPart<BedPart>()?.ParentEntity==q:
                    int site=WorkAt(x,y);
                    return site<0?null:ShelterPiece(BedRug+shelters[site].Job);
                case "Chair" when r.RenderString=="h" && r.ColorString=="&w":
                    return ShelterPiece(RushSeat);
                case "WoodenBarrel" when r.RenderString=="0" && r.ColorString=="&w" &&
                        r.RenderLayer==5 && q.GetPart<ContainerPart>()?.ParentEntity==q:
                    return ShelterPiece(WaterCask);
                case "Crate" when r.RenderString=="0" && r.ColorString=="&y" &&
                    q.GetPart<ContainerPart>()?.ParentEntity==q:
                    return ShelterPiece(Provision+(x+y)%4);
                case "MarketStall" when r.RenderString=="=" && r.ColorString=="&y":
                    return ShelterPiece(SaltTent);
                default:return null;
            }
        }
    }
}
