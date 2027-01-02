using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // Saved in reading order down the two columns. Only three places
        // need to be composed at once. Treat old or missing digits as empty.
        internal static int Insert(string places,int start)
        {
            int n=0;
            for(int i=start+2;i>=start;i--)
            {
                char c=places!=null && i<places.Length?places[i]:'0';
                n=n*3+(c is '1' or '2'?c-'0':0);
            }
            return n;
        }

        private int? PosyPiece(Zone zone,Entity q,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,q,out _))return null;
            if(q.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(q))
                return Art.THob+(q.GetPart<ThermalPart>().IsAflame && !q.GetPart<FuelPart>().IsExhausted?1:0);
            if(q.BlueprintName=="StairsDown" && QuayProp(zone,q)==Art.Descent)return Art.PLower;
            if(!TownFixture(zone,q,cell,out var face))return null;
            if(q.BlueprintName=="AlchemyShelf" && VialCabinet(q,face))return Art.PosyVials;
            switch(q.BlueprintName)
            {
                case "SortingFrame" when face.RenderString=="]" && face.ColorString=="&M" &&
                    face.RenderLayer==5 && q.GetPart<SortingFramePart>() is {} frame && frame.ParentEntity==q:
                    return frame.Places=="222222" ? Art.PWhole : Art.PSort+Insert(frame.Places,0);
                case "SettingBench" when face.RenderString=="}" && face.ColorString=="&M" &&
                    face.RenderLayer==5 && q.GetPart<SettingBenchPart>()?.ParentEntity==q:
                    return Art.PGlaze;
                case "Well" when face.RenderString=="O" && q.GetPart<WellPart>() is {} well &&
                    well.ParentEntity==q:
                    var liquid=q.GetPart<LiquidPoolPart>();
                    if(liquid!=null && (liquid.ParentEntity!=q || liquid.LiquidId!="water"))return null;
                    return (liquid?.Volume ?? well.Stock)==0?Art.PDry:Art.PWell;
                case "WatchLantern" when face.RenderString=="!" && q.GetPart<LightSourcePart>()?.ParentEntity==q:
                    return WarmLamp(zone,q,out _)?Art.PWick:Art.PComb;
                case "VillageDoor":
                    int slot=FlatPixelSillEnvelopeCatalog.ForegroundFrame(q);
                    return slot is >=16 and <=19 ? Art.PExit+slot-16 : null;
                case "VineWall":
                    return FlatPixelSillEnvelopeCatalog.ForegroundFrame(q)==0
                        ?Art.PosyWeave(x,y,TownJoins(zone,x,y,"VineWall")):null;
                case "Oven" when face.RenderString=="#":return Art.PKiln;
                case "Chest":return null;
            }
            return Furniture(q,face,x,y);
        }

        // The actor uses its own renderer. Leave the real, walkable
        // furniture on the just-vacated terrain layers until the feet
        // cover it. No decoration survives the removal of its owner.
        internal bool CoveredStudio(Zone zone,Cell cell,Entity actor,ref Tile detail,out Tile fixture)
        {
            fixture=null;
            if(town?.Style!=TownStyle.Posy || !Fog.Tracks(zone) || actor==null ||
                cell is not { IsVisible:true, Explored:true, Level:WalkLevel.Ground } ||
                cell.ParentZone!=zone || zone.GetEntityCell(actor)!=cell || detail!=town.Get(Art.PStep) ||
                zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false })return false;
            Entity station=null;
            foreach(var q in cell.Occupants)
            {
                if(q==actor || q.BlueprintName=="Grass" || q.GetPart<RenderPart>() is not { Visible:true })continue;
                if(station!=null || q.BlueprintName is not ("SortingFrame" or "SettingBench"))return false;
                station=q;
            }
            if(station==null || PosyPiece(zone,station,cell.X,cell.Y) is not int slot)return false;
            fixture=town.Get(slot);
            detail=slot==Art.PGlaze ? null :
                town.Get(Art.PInserts+Insert(station.GetPart<SortingFramePart>().Places,3));
            return true;
        }

        private void PaintPosy(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var q=flat.Owner;
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,rooms,out int dry) && dry<8)
            {
                seen=dry<4?SeenTerrain.Yard:SeenTerrain.StoneFloor;
                ground=town.Get(dry<4?Art.PosySoil(x,y):Art.PosyFlag(x,y));
            }
            else if(flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water &&
                Frame(ground,canal,out int edge))
            {
                seen=SeenTerrain.Canal;
                ground=town.Get(Art.PosyWater(x,y,edge&15));
            }
            if(seen==SeenTerrain.Canal && !front && !detail)detail=FordDetail(zone,zone.GetCell(x,y),q);
            if(front && q!=null)
            {
                int body=PeatWorksFigures.LocalBody(zone,q);
                if(q.BlueprintName=="Player" && PlainForm(q,"@"))front=At(Art.Traveler);
                else if(body!=0)front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if(PosyPiece(zone,q,x,y) is int piece)
                {
                    if(piece>=Art.PSort && piece<Art.PInserts || piece==Art.PWhole)
                    {
                        if(detail) { Fog?.Observe(x,y,seen);return; }
                        detail=town.Get(Art.PInserts+Insert(q.GetPart<SortingFramePart>().Places,3));
                    }
                    if(piece==Art.PLower && !flat.AmbientBackdrop && !detail &&
                        zone.TileState.Get(x,y) is not { IsEmpty:false } && !flat.LocalGround)
                        ground=town.Get(Art.PLawn+(Pattern(x,y)&7));
                    front=town.Get(piece);
                    if(q.BlueprintName=="VineWall")seen=SeenTerrain.GuestWall;
                    if(q.GetPart<PhysicsPart>()?.Solid==true &&
                        q.BlueprintName is "VineWall" or "Well" or "Oven" or "WatchLantern")
                        CourtShade[y*Zone.Width+x]=true;
                }
            }
            if(!detail && IsActor(flat) && seen is SeenTerrain.Yard or SeenTerrain.StoneFloor)
                detail=town.Get(Art.PStep);
            Fog?.Observe(x,y,seen);
        }
    }
}
