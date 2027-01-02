using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // ResolveModel checks the saved index, case number, gate pose and
        // repair authorities. It is a pure identity check and loads no model.
        private int? IntakeProp(Zone zone,Entity q,int x,int y)
        {
            var c=zone.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,c,q,out var face))return null;
            if(q.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(q))
                return Art.THob+(q.GetPart<ThermalPart>().IsAflame && !q.GetPart<FuelPart>().IsExhausted?1:0);
            if(q.BlueprintName=="StairsDown" && QuayProp(zone,q)==Art.Descent)return Art.MDown;
            if(q.BlueprintName=="Bones" && PlainForm(q,"%") && face.ColorString=="&w")return Art.MBones;
            if(q.BlueprintName=="Rubble" && PlainForm(q,",") && face.ColorString=="&y")return Art.MBrash;
            if(!TownFixture(zone,q,c,out _))return null;
            if(CurationYard3DLibrary.Handles(q.BlueprintName))
            {
                string key=CurationYard3DLibrary.ResolveModel(zone,q);
                switch(key)
                {
                    case "curation-yard-salt-cured-body-1":return Art.MBody;
                    case "curation-yard-salt-cured-body-2":return Art.MBody+1;
                    case "curation-yard-receiving-bay-1":return Art.MTray;
                    case "curation-yard-receiving-bay-2":return Art.MTray+1;
                    case "curation-yard-intake-index":return q.GetPart<CurationIntakePart>().Certified?Art.MCertified:Art.MRegister;
                    case "curation-yard-tool-cabinet":return Art.MCabinet+(q.GetPart<LockPart>().IsLocked?0:1);
                    case "curation-yard-salt-bench":return Art.MTable;
                    case "curation-yard-quarantine-rail":return Art.MCage;
                    case "curation-yard-recovery-cabinet":return Art.MCabinet+(q.BlueprintName=="CurationConservationCase"?3:2);
                    case "curation-yard-maintenance-rack":return Art.MRack;
                    case "curation-yard-inspection-slab":return Art.MSlab;
                    case "curation-yard-annex-placard":return Art.MBoard;
                    case "curation-yard-quarantine-gate-closed":
                    case "curation-yard-quarantine-gate-open":
                    case "curation-yard-service-gate-broken":
                        var gate=q.GetPart<DoorPart>();
                        int state=gate.IsClosed?0:key=="curation-yard-service-gate-broken"?2:1;
                        return Art.MGate+2*state+(gate.QuarterTurns&1);
                }
                return null;
            }
            switch(q.BlueprintName)
            {
                case "StoneCoffer" when face.RenderString=="=" && face.ColorString=="&w" &&
                    q.GetPart<HandlingPart>()?.ParentEntity==q:return Art.MCoffer;
                case "BotanicalInkDesk" when face.RenderString=="=" && face.ColorString=="&c":
                    return Art.MInk;
                case "Well" when face.RenderString=="O" && q.GetPart<WellPart>() is {} well &&
                    well.ParentEntity==q:
                    var pool=q.GetPart<LiquidPoolPart>();
                    if(pool!=null && (pool.ParentEntity!=q || pool.LiquidId!="water"))return null;
                    return Art.MWell+((pool?.Volume ?? well.Stock)==0?1:0);
                case "WatchLantern" when face.RenderString=="!" && q.GetPart<LightSourcePart>()?.ParentEntity==q:
                    return WarmLamp(zone,q,out _)?Art.MFlame:Art.MFlame+3;
                case "Crate" when face.RenderString=="0":return Art.MCrate;
                case "Shrine" when face.RenderString=="_":return Art.MShrine;
                case "AlchemyShelf" when face.RenderString=="n":return Art.MShelf;
                case "Oven" when face.RenderString=="#":return Art.TOven+1;
                case "Hedge" when q.GetPart<PhysicsPart>().Solid:
                    return Art.MPen+TownJoins(zone,x,y,"Hedge");
                case "SpreadFieldGate":
                    if(q.GetPart<DoorPart>() is not { } door || door.ParentEntity!=q ||
                        face.RenderString!=(door.IsClosed?"+":"/"))return null;
                    int side=VisibleSource(zone,x,y-1)?.BlueprintName=="Hedge" ||
                        VisibleSource(zone,x,y+1)?.BlueprintName=="Hedge"?2:0;
                    return Art.MFieldGate+side+(door.IsClosed?0:1);
                case "Chest":return null;
            }
            return Furniture(q,face,x,y);
        }

        // The bay label normally wins the foreground on an occupied tray.
        // Keep the shroud on top there, without changing the selected owner,
        // the Look target, or the collision that still belongs to the load.
        private void PaintLoad(Zone zone,int x,int y,Entity owner,int slot,ref Tile front,ref Tile detail)
        {
            var c=zone.GetCell(x,y);
            if(detail || !c.IsVisible || !c.Explored || zone.TileState.Get(x,y) is { IsEmpty:false })return;
            int station=-1,piece=-1;
            foreach(var e in c.Occupants)
            {
                if(e.BlueprintName=="StoneFloor" || e.GetPart<RenderPart>() is not { Visible:true })continue;
                if(e.BlueprintName is not ("CurationReceivingBay" or "SaltCuredBody" or "StoneCoffer"))return;
                int? id=e==owner?slot:IntakeProp(zone,e,x,y);
                if(!id.HasValue)return;
                if(e.BlueprintName=="CurationReceivingBay" && station<0)station=id.Value;
                else if(e.BlueprintName!="CurationReceivingBay" && piece<0)piece=id.Value;
                else return;
            }
            if(station<0 || piece<0)return;
            detail=town.Get(station);
            front=town.Get(piece);
        }

        private static int PackedEdges(Zone zone,int x,int y)
        {
            bool Live(int u,int v)
            {
                var cell=zone.GetCell(u,v);
                if(cell is not { IsVisible:true,Explored:true })return false;
                foreach(var q in cell.Occupants)
                    if(q.BlueprintName=="RoadStone" && q.GetPart<RenderPart>() is { Visible:true, RenderString:"=" } &&
                        q.SpatialZone==zone && q.GetPart<DestructiblePart>() is not ({ Gone:true } or { HP:<=0 }))return true;
                return false;
            }
            return (Live(x,y-1)?1:0)|(Live(x+1,y)?2:0)|(Live(x,y+1)?4:0)|(Live(x-1,y)?8:0);
        }

        private void PaintMarrowstye(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            SeenTerrain seen=SeenTerrain.Unknown;
            if(flat.LocalGround)
            {
                if(Frame(ground,yard,out _))seen=SeenTerrain.Yard;
                else if(Frame(ground,rooms,out int dry) && dry is >=4 and <=7)seen=SeenTerrain.StoneFloor;
                else if(Frame(ground,townRoad,out int path) && path is 32 or 33)seen=SeenTerrain.QuayRoad;
                if(seen!=SeenTerrain.Unknown)
                    ground=town.Get(town.IntakeMaterial(seen,x,y,seen==SeenTerrain.QuayRoad?PackedEdges(zone,x,y):0));
            }
            var q=flat.Owner;
            if(front && q!=null)
            {
                if(q.BlueprintName=="SandstoneWall" && flat.NativeForeground &&
                    PlainForm(q,"#") && FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(q,x,y)>=0)
                {
                    seen=SeenTerrain.Sandstone;
                    front=town.Get(town.IntakeMaterial(seen,x,y,TownJoins(zone,x,y,"SandstoneWall")));
                    CourtShade[y*Zone.Width+x]=true;
                }
                else if(q.BlueprintName=="Player" && PlainForm(q,"@"))front=At(Art.Traveler);
                else if(PeatWorksFigures.LocalBody(zone,q) is int body && body!=0)
                    front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if(IntakeProp(zone,q,x,y) is int slot)
                {
                    front=town.Get(slot);
                    if(slot>=Art.MTray && slot<=Art.MCoffer)
                        PaintLoad(zone,x,y,q,slot,ref front,ref detail);
                    if(flat.AmbientBackdrop==false && seen==SeenTerrain.Unknown && !detail &&
                        slot is Art.MDown or Art.MBrash or Art.MBones && !flat.LocalGround &&
                        zone.TileState.Get(x,y) is not { IsEmpty:false })
                    {
                        seen=zone.GetCell(x,y).IsInterior?SeenTerrain.StoneFloor:SeenTerrain.Yard;
                        ground=town.Get(town.IntakeMaterial(seen,x,y,0));
                    }
                    if(q.GetPart<PhysicsPart>()?.Solid==true || q.GetPart<DoorPart>()?.IsClosed==true)
                        CourtShade[y*Zone.Width+x]=true;
                }
            }
            if(!detail && IsActor(flat) && seen is SeenTerrain.Yard or SeenTerrain.QuayRoad or SeenTerrain.StoneFloor)
                detail=At(Art.Footing);
            Fog?.Observe(x,y,seen);
        }
    }
}
