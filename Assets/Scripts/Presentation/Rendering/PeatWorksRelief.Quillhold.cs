using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private int? QuillProp(Zone zone,Entity q,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,q,out var face))return null;
            if(q.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(q))
                return Art.THob+(q.GetPart<ThermalPart>().IsAflame && !q.GetPart<FuelPart>().IsExhausted?1:0);
            if(q.BlueprintName=="StairsDown" && QuayProp(zone,q)==Art.Descent)return Art.QDoor;
            if(q.BlueprintName=="HiddenShrineMarker" && PlainForm(q,"+") && face.ColorString=="&m" &&
                q.HasPart<CavesOfOoo.Storylets.QuestMarkerTriggerPart>())return Art.QMark;
            if(!TownFixture(zone,q,cell,out _))return null;

            int Links()
            {
                bool Joined(int u)
                {
                    var other=VisibleSource(zone,u,y,q.BlueprintName);
                    return other!=null && other.BlueprintName==q.BlueprintName &&
                        PlainForm(other,face.RenderString) && other.GetPart<RenderPart>().ColorString==face.ColorString &&
                        QuillholdCompositionBuilder.Valid(other,q.BlueprintName);
                }
                return (Joined(x-1)?1:0)|(Joined(x+1)?2:0);
            }
            switch(q.BlueprintName)
            {
                case "QuillholdArchiveWall" when face.ColorString=="&c" && QuillholdCompositionBuilder.Valid(q,q.BlueprintName):
                    return town.ArchiveFloor(SeenTerrain.ArchiveWall,x,y,TownJoins(zone,x,y,q.BlueprintName));
                case "QuillholdArchiveShelf" when face.ColorString=="&y" && QuillholdCompositionBuilder.Valid(q,q.BlueprintName):
                    return Art.QStack+Links()+((y/4&1)==0?0:4);
                case "QuillholdRefectoryTable" when face.ColorString=="&y" && QuillholdCompositionBuilder.Valid(q,q.BlueprintName):
                    return Art.QLunch+Links();
                case "QuillholdCopyDesk" when face.ColorString=="&y" && QuillholdCompositionBuilder.Valid(q,q.BlueprintName):
                    return Art.QDesk+(QuillholdDeskLighting.HasLitWick(q,zone,cell)?1:0);
                case "QuillholdLoanShelf" when face.RenderString=="n" && face.ColorString=="&y" &&
                    q.GetPart<LoanShelfPart>()?.ParentEntity==q && q.GetPart<InventoryPart>() is {} stock &&
                    stock.ParentEntity==q:
                    // Only the public books currently eligible to borrow.
                    // Never paint a return deposit, a note or its owner.
                    int count=0;
                    foreach(var book in stock.Objects)
                        if(SecondExplorationActions.Carried(q,book,true) && RentalSystem.IsRentable(book) &&
                            !RentalSystem.IsRented(book) && book.HasPart<GrimoirePart>() && ++count==2)break;
                    return Art.QLoan+count;
                case "Well" when face.RenderString=="O" && q.GetPart<WellPart>() is {} well && well.ParentEntity==q:
                    var pool=q.GetPart<LiquidPoolPart>();
                    if(pool!=null && (pool.ParentEntity!=q || pool.LiquidId!="water"))return null;
                    return Art.QWell+((pool?.Volume??well.Stock)==0?1:0);
                case "WatchLantern" when face.RenderString=="!" && q.GetPart<LightSourcePart>()?.ParentEntity==q:
                    return WarmLamp(zone,q,out _)?Art.QLamp:Art.QLamp+3;
                case "Oven" when face.RenderString=="#":return Art.TOven+1;
                case "Crate" when face.RenderString=="0" && q.HasPart<ContainerPart>():return Art.QBox+(x+y&1);
                case "Chest":return null;
            }
            return Furniture(q,face,x,y);
        }

        private void PaintQuillhold(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            SeenTerrain seen=SeenTerrain.Unknown;
            if(flat.LocalGround)
            {
                if(Frame(ground,yard,out _))seen=SeenTerrain.Yard;
                else if(Frame(ground,rooms,out int dry) && dry is >=4 and <=7)seen=SeenTerrain.ArchiveFloor;
                else if(Frame(ground,townRoad,out int path) && path is 32 or 33)seen=SeenTerrain.QuayRoad;
                if(seen!=SeenTerrain.Unknown)
                    ground=town.Get(town.ArchiveFloor(seen,x,y,seen==SeenTerrain.QuayRoad?PackedEdges(zone,x,y):0));
            }
            var q=flat.Owner;
            if(front && q!=null)
            {
                if(q.BlueprintName=="Player" && PlainForm(q,"@"))front=At(Art.Traveler);
                else if(PeatWorksFigures.LocalBody(zone,q) is int body && body!=0)
                    front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if(QuillProp(zone,q,x,y) is int slot)
                {
                    front=town.Get(slot);
                    if(q.BlueprintName=="QuillholdArchiveWall")seen=SeenTerrain.ArchiveWall;
                    if(!flat.AmbientBackdrop && seen==SeenTerrain.Unknown && !detail &&
                        slot is Art.QMark or Art.QDoor && !flat.LocalGround &&
                        zone.TileState.Get(x,y) is not { IsEmpty:false })
                    {
                        seen=zone.GetCell(x,y).IsInterior?SeenTerrain.ArchiveFloor:SeenTerrain.Yard;
                        ground=town.Get(town.ArchiveFloor(seen,x,y,0));
                    }
                    if(q.GetPart<PhysicsPart>()?.Solid==true)CourtShade[y*Zone.Width+x]=true;
                }
            }
            if(!detail && IsActor(flat) && seen is SeenTerrain.Yard or SeenTerrain.QuayRoad or SeenTerrain.ArchiveFloor)
                detail=At(Art.Footing);
            Fog?.Observe(x,y,seen);
        }
    }
}
