using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;
using Dig = CavesOfOoo.Rendering.PeatWorksPalette.Archive;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        internal DrownedLedgerCompositionPlan ActiveDig => town?.Style==TownStyle.DrownedLedger ? town.Dig : null;

        static int DigSubject(string name,int x,int y,int existing) => name switch
        {
            "PreFellingBody"=>Dig.Ticket+(y<=9?0:x<27?1:2),
            "SurveyStake"=>Dig.Staff+(x<27?0:x<53?1:2),
            "SurveyLine"=>Dig.Line+(existing-Art.Reel),
            _=>-1
        };

        // Reading cloth follows the real three-cell gap. The composition
        // plan names a cut, never tells us that anything survived on it.
        private int? DigFixture(Zone z,Entity e,int x,int y)
        {
            var cell=z.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(z,cell,e,out var face))return null;
            int n=Art.TownGrain(x,y);
            if(e.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(e))
                return Art.THob+(BeatingRelief.LiveCampfire(e)?1:0);
            if(e.BlueprintName=="Duckboard" && FlatPixelSoddenTravelCatalog.IsDisclosedBoard(z,cell,e,out _))
                return Dig.Crossing(x,y,BoardMask(z,x,y));
            if(e.BlueprintName=="Reeds" && FlatPixelSoddenTravelCatalog.IsSettlementFixture(e,x,y))
                return Dig.Sedge+4*(n&7);
            if(e.BlueprintName=="StairsDown" && QuayProp(z,e)==Art.Descent)return Dig.Stair;
            if(LedgerProp(z,e,x,y) is int existing)
            {
                int subject=DigSubject(e.BlueprintName,x,y,existing);
                if(subject>=0)return subject;
                switch(e.BlueprintName)
                {
                    case "TentWall":return town.ReadingCloth(x,y,(existing-Art.Canvas)&15,existing-Art.Canvas>=16);
                    case "ReadingTable":return Dig.Reading;
                    case "DeadTree":return Dig.Snag+1+2*((x+y)&3);
                }
            }
            if(!TownFixture(z,e,cell,out _))return null;
            switch(e.BlueprintName)
            {
                case "SandstoneWall" when FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(e,x,y)>=0:
                    return town.ArchiveWall(x,y,TownJoins(z,x,y,e.BlueprintName));
                case "PeatBank" when FlatPixelSoddenTravelCatalog.IsSettlementFixture(e,x,y):
                    return Dig.Scarp(x,y,PeatJoins(z,x,y));
                case "WatchLantern" when face.RenderString=="!" && e.GetPart<LightSourcePart>()?.ParentEntity==e:
                    return WarmLamp(z,e,out _)?Dig.Signal:Dig.Signal+3;
                case "AlchemyShelf" when VialCabinet(e,face):return Dig.Caddy;
            }
            return QuayProp(z,e) switch
            {
                Art.Cot=>Art.TBed+(n&3),Art.Seat=>Art.TChair+(n&1),
                Art.WindingWell=>Dig.Circle,Art.DryWell=>Dig.Circle+1,
                Art.PackingCase=>Dig.Salver+(n&3),Art.Bakehouse=>Art.TOven+1,
                Art.Tun=>Art.TBarrel,Art.Altar=>Dig.Offering,
                _=>(int?)null
            };
        }

        // The turn moves the occupant before the interpolated stride.
        // Preserve the actual underlying subject from the first moving
        // frame. The owner must still be disclosed and physically present.
        private Tile DigUnderfoot(Zone z,Cell cell,Entity top)
        {
            if(cell==null || !FlatPixelSoddenTravelCatalog.BoardCover(top) ||
                !FlatPixelFallbackCatalog.CurrentOwner(z,cell,top,out _))return null;
            foreach(var e in cell.Objects)
            {
                if(e.BlueprintName is not ("PreFellingBody" or "SurveyLine" or "SurveyStake") ||
                    !cell.ShowsOccupant(e) || !WorldResourceActions.DisclosedGroundOccupant(e,z,cell) ||
                    LedgerProp(z,e,cell.X,cell.Y) is not int existing)continue;
                return town.Get(DigSubject(e.BlueprintName,cell.X,cell.Y,existing));
            }
            return null;
        }

        void PaintArchive(Zone z,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround)
            {
                if(Frame(ground,yard,out _))
                {
                    ground=town.Get(town.Bog(x,y));
                    seen=SeenTerrain.Yard;
                }
                else if(Frame(ground,rooms,out int room) && room is >=4 and <=7)
                {
                    ground=town.Get(town.ReadingRoom(x,y));
                    seen=SeenTerrain.StoneFloor;
                }
                else if(Frame(ground,road,out int way) && way is 16 or 17)
                {
                    ground=town.Get(town.Bog(x,y));
                    seen=SeenTerrain.QuayRoad;
                }
                else if(Frame(ground,canal,out int wave))
                {
                    ground=town.Get(Dig.Bed(x,y,wave&15));
                    seen=SeenTerrain.Canal;
                }
            }
            var e=flat.Owner;
            if(front && e!=null)
            {
                int actor=PeatWorksFigures.LocalBody(z,e);
                if(actor!=0)front=At(Art.Residents+actor-PeatWorksFigures.Watch);
                else if(e.BlueprintName=="Player" && PlainForm(e,"@"))front=At(Art.Traveler);
                else if(e.BlueprintName=="SariSnake" && PlainForm(e,"s"))front=At(Art.Snake);
                else if(DigFixture(z,e,x,y) is int mark)
                {
                    front=town.Get(mark);
                    switch(e.BlueprintName)
                    {
                        case "SandstoneWall":seen=SeenTerrain.Sandstone;break;
                        case "Duckboard":seen=SeenTerrain.Duckboard;break;
                        case "PeatBank":seen=SeenTerrain.PeatBank;break;
                        case "TentWall":seen=SeenTerrain.GuestWall;break;
                    }
                    if(e.GetPart<PhysicsPart>()?.Solid==true)CourtShade[y*Zone.Width+x]=true;
                }
                else if(LedgerProp(z,e,x,y) is int original)front=At(original);
                else if(QuayProp(z,e) is int prop)front=At(prop);
            }
            if(!detail && e!=null && FlatPixelSoddenTravelCatalog.BoardCover(e) &&
                FlatPixelSoddenTravelCatalog.IsDisclosedBoard(z,z.GetCell(x,y),e,out _))
            {
                seen=SeenTerrain.Duckboard;
                detail=town.Get(Dig.Crossing(x,y,BoardMask(z,x,y)));
            }
            // The bleached prong stops at a fog boundary, reed or person.
            // It is a single cell taller and is dirtied with its own root.
            if(!front && !detail && seen==SeenTerrain.Yard && e?.BlueprintName=="Floor" &&
                VisibleSource(z,x,y+1,"DeadTree") is { BlueprintName:"DeadTree" } root &&
                LedgerProp(z,root,x,y+1) is int && z.TileState.Get(x,y) is not { IsEmpty:false })
                detail=town.Get(Dig.Snag+2*((x+y+1)&3));
            if(!detail && seen is SeenTerrain.Yard or SeenTerrain.StoneFloor or SeenTerrain.QuayRoad)
                detail=DigUnderfoot(z,z.GetCell(x,y),e);
            if(seen==SeenTerrain.Canal && !front && !detail)detail=FordDetail(z,z.GetCell(x,y),e);
            Fog?.Observe(x,y,seen);
            if(detail || seen is SeenTerrain.Unknown or SeenTerrain.Canal or SeenTerrain.Sandstone)return;
            if(IsActor(flat))detail=At(Art.Footing);
        }
    }
}
