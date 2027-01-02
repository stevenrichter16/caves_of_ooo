using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        internal const string QuietDoor="Overworld.16.1.0";

        // A saved lair, renamed site or stale zone must keep the original renderer.
        internal static bool Supports(Zone zone)
            => TownAt(zone)!=TownStyle.None || IsStillcord(zone) || IsIronTown(zone) || FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(zone) || SupportsSodden(zone)
                || FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(zone) || IsGorge(zone) || IsSlope(zone) || SummitOf(zone)!=Formation.None
                || OverwritVerge.Supports(zone) || IsLampwellMouth(zone);

        // The Grovelands use the woodland canopy pass. They never draw
        // the Sodden bank tiles that can stand in for a liquid mark.
        private static bool SupportsSodden(Zone zone)
        {
            if (zone?.ZoneID==Ledger)
            {
                if (!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return false;
                var world=WorldLocationContext.For(zone).WorldMap;
                var place=world.GetPOI(17,5);
                return world.GetBiome(17,5)==BiomeType.Sodden && AreaCompositionScope.IsDrownedLedgerSite(place)
                    && place.Name=="the Drowned Ledger" && place.Faction=="Palimpsest";
            }
            if (zone?.ZoneID==Spivenor) return IsSpivenor(zone);
            if (zone?.ZoneID==QuietDoor)
            {
                if (!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return false;
                var world=WorldLocationContext.For(zone).WorldMap;
                var place=world.GetPOI(16,1);
                return world.GetBiome(16,1)==BiomeType.Sodden && place.Faction=="CatacombFolk"
                    && string.IsNullOrEmpty(place.Profile);
            }
            if (zone?.ZoneID != SumpholdCompositionPlan.ZoneID)
                return FlatPixelSoddenTravelCatalog.IsSupportedZone(zone)
                    && (SoddenDistrictPlan.IsSupportedZone(zone.ZoneID) || zone.ZoneID==OilCut || IsMarsh(zone.ZoneID));
            if (!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return false;
            var map=WorldLocationContext.For(zone).WorldMap;
            return map.GetBiome(15,6)==BiomeType.Spread && AreaCompositionScope.IsSumpholdSite(map.GetPOI(15,6));
        }

        private readonly Texture2D yard = Resources.Load<Texture2D>(FlatPixelSettlementGroundCatalog.TownFloorResourcePath);
        private readonly Texture2D rooms = Resources.Load<Texture2D>(FlatPixelSillEnvelopeCatalog.EnvironmentResourcePath);
        private readonly Texture2D canal = Resources.Load<Texture2D>(FlatPixelSettlementGroundCatalog.SumpholdWaterResourcePath);
        private readonly Texture2D road = Resources.Load<Texture2D>(FlatPixelOpeningGroundCatalog.ResourcePath);
        private readonly Texture2D jetty = Resources.Load<Texture2D>(FlatPixelSettlementGroundCatalog.SumpholdBoardResourcePath);
        private SumpholdCompositionPlan boatyard;
        private int yardSeed;

        private static bool PlainForm(Entity owner,string glyph,string variants=null)
        {
            return owner?.GetPart<RenderPart>() is { Visible:true } render && render.ParentEntity==owner
                && render.RenderString==glyph && string.IsNullOrEmpty(render.VisualID)
                && string.IsNullOrEmpty(render.VisualVariant)
                && (variants==null ? string.IsNullOrEmpty(render.GlyphVariants) : render.GlyphVariants==variants);
        }

        private static int? QuayProp(Zone zone,Entity owner)
        {
            if (owner?.GetPart<PhysicsPart>() is not { Takeable:false, InInventory:null, Equipped:null } body
                || body.ParentEntity!=owner || owner.HasTag("Creature") || owner.HasTag("Item")) return null;
            return owner.BlueprintName switch
            {
                "Bed" when PlainForm(owner,"=") && owner.GetPart<BedPart>()?.ParentEntity==owner => PeatWorksPalette.Cot,
                "Chair" when PlainForm(owner,"h") && owner.GetPart<ChairPart>()?.ParentEntity==owner => PeatWorksPalette.Seat,
                "Shrine" when PlainForm(owner,"_") && owner.GetPart<SanctuaryPart>()?.ParentEntity==owner => PeatWorksPalette.Altar,
                "WatchLantern" when PlainForm(owner,"!") && owner.GetPart<LightSourcePart>()?.ParentEntity==owner
                    => WarmLamp(zone,owner,out _) ? PeatWorksPalette.LanternWarm : PeatWorksPalette.LanternDark,
                "Oven" when PlainForm(owner,"#") => PeatWorksPalette.Bakehouse,
                // A chest and its mimic keep their shared disguise. Cargo and
                // lock state never choose an outline for these other containers.
                "Crate" when PlainForm(owner,"0") && owner.GetPart<ContainerPart>()?.ParentEntity==owner => PeatWorksPalette.PackingCase,
                "WoodenBarrel" when PlainForm(owner,"0") && owner.GetPart<ContainerPart>()?.ParentEntity==owner => PeatWorksPalette.Tun,
                "BoatFrame" when PlainForm(owner,")") => PeatWorksPalette.Hull,
                "TollRolls" when PlainForm(owner,"I") => PeatWorksPalette.Rolls,
                "Well" when PlainForm(owner,"O") && owner.GetPart<WellPart>() is { } well && well.ParentEntity==owner
                    => (owner.GetPart<LiquidPoolPart>()?.Volume ?? well.Stock)==0 ? PeatWorksPalette.DryWell : PeatWorksPalette.WindingWell,
                "StairsDown" when PlainForm(owner,">") && owner.HasTag("StairsDown") && !owner.HasTag("StairsUp")
                    && owner.GetPart<StairsDownPart>()?.ParentEntity==owner => PeatWorksPalette.Descent,
                _ => null
            };
        }

        // A visible stair is a lower layer. No map coordinate implies an
        // entrance. Keep the real pool, an item or a passing actor above it.
        static bool FloodedSteps(Zone zone,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            if (cell==null || !cell.IsVisible || !cell.Explored) return false;
            bool found=false;
            foreach (var e in cell.Occupants)
            {
                if (e.BlueprintName!="StairsDown" || !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,e,out _)) continue;
                if (found || !FlatPixelStumpMaterialsCatalog.OrdinaryWetStair(e)) return false;
                found=true;
            }
            return found;
        }

        private static bool BoardAt(Zone zone,int x,int y)
            => VisibleSource(zone,x,y) is { } selected
                && FlatPixelSoddenTravelCatalog.IsDisclosedBoard(zone,zone.GetCell(x,y),selected,out _);

        private static int BoardMask(Zone zone,int x,int y)
            => (BoardAt(zone,x,y-1)?1:0) | (BoardAt(zone,x+1,y)?2:0)
             | (BoardAt(zone,x,y+1)?4:0) | (BoardAt(zone,x-1,y)?8:0);

        private void PaintQuay(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail,out Color tint)
        {
            tint=Color.white;
            var surface=SeenTerrain.Unknown;
            bool ledger=zone.ZoneID==Ledger;
            if (flat.LocalGround)
            {
                if (Frame(ground,yard,out _))
                {
                    // Only wear follows the original town plan. The real ground,
                    // walls, access and boards always come from the current cell.
                    if (ledger)
                    {
                        surface=SeenTerrain.Yard;
                        ground=At(DigFloor(x,y));
                    }
                    else if (Footway(x,y))
                    {
                        surface=SeenTerrain.QuayRoad;
                        int path=(Footway(x,y-1)?1:0) | (Footway(x+1,y)?2:0)
                            | (Footway(x,y+1)?4:0) | (Footway(x-1,y)?8:0);
                        ground=At(PeatWorksPalette.RoadFrame(x,y,path));
                    }
                    else
                    {
                        surface=SeenTerrain.Yard;
                        ground=At(PeatWorksPalette.YardFrame(x,y));
                    }
                }
                else if (Frame(ground,rooms,out int room) && room>=4 && room<8)
                {
                    surface=SeenTerrain.StoneFloor;
                    ground=At(PeatWorksPalette.PavingFrame(zone.ZoneID,x,y));
                }
                else if (Frame(ground,road,out int way) && (way==16 || way==17))
                {
                    surface=SeenTerrain.QuayRoad;
                    ground=At(PeatWorksPalette.RoadFrame(x,y,10));
                }
                else if (Frame(ground,canal,out int wet))
                {
                    surface=SeenTerrain.Canal;
                    ground=At(PeatWorksPalette.CanalFrame(x,y,wet&15));
                }
            }

            var owner=flat.Owner;
            int face=PeatWorksFigures.LocalBody(zone,owner);
            if (front && face!=0)
                front=At(PeatWorksPalette.Residents+face-PeatWorksFigures.Watch);
            else if (front && ledger && LedgerProp(zone,owner,x,y) is int subject)
                front=At(subject);
            else if (front && ledger && owner?.BlueprintName=="Duckboard" && BoardAt(zone,x,y))
            {
                surface=SeenTerrain.Duckboard;
                front=Plank(zone,x,y,BoardMask(zone,x,y));
            }
            else if (front && QuayProp(zone,owner) is int fixture)
                front=At(fixture);
            else if (flat.NativeForeground && front)
            {
                switch (owner?.BlueprintName)
                {
                    case "Player" when PlainForm(owner, "@"): front=At(PeatWorksPalette.Traveler); break;
                    case "SariSnake" when PlainForm(owner,"s"): front=At(PeatWorksPalette.Snake); break;
                    case "SandstoneWall" when PlainForm(owner,"#"):
                        surface=SeenTerrain.Sandstone;
                        front=At(ledger ? PeatWorksPalette.SandFrame(x,y,Walls(zone,x,y)) : QuayWall(x,y,Walls(zone,x,y)));
                        break;
                    case "Duckboard" when PlainForm(owner,"=") && Frame(front,jetty,out int planks):
                        surface=SeenTerrain.Duckboard;
                        front=Plank(zone,x,y,planks&15);
                        break;
                    case "PeatBank" when PlainForm(owner,"#"):
                        surface=SeenTerrain.PeatBank;
                        front=At(PeatWorksPalette.BankFrame(zone.ZoneID,x,y));
                        break;
                    case "Reeds" when PlainForm(owner,"|","|!"):
                        front=At(PeatWorksPalette.Rush+Pattern(x,y)%PeatWorksPalette.RushCount);
                        break;
                }
            }
            bool actor=IsActor(flat);
            if (!detail && (actor || owner!=null && owner.HasTag("Item"))
                && FlatPixelSoddenTravelCatalog.IsDisclosedBoard(zone,zone.GetCell(x,y),owner,out _))
            {
                surface=SeenTerrain.Duckboard;
                detail=Plank(zone,x,y,BoardMask(zone,x,y));
            }
            Fog?.Observe(x,y,surface);
            if (detail || surface is SeenTerrain.Unknown or SeenTerrain.Canal or SeenTerrain.Sandstone) return;
            if (actor) { detail=At(PeatWorksPalette.Footing); return; }
            if (!Evening) return;
            for (int dy=-1;dy<=1;dy++)
            for (int dx=-1;dx<=1;dx++)
            {
                var source=SourceAt(zone,x+dx,y+dy);
                if (source.kind!=Source.Lamp) continue;
                detail=At(PeatWorksPalette.Lamp+(1-dy)*3+1-dx);
                tint.a=source.strength;
                return;
            }
        }

        private int QuayWall(int x,int y,int mask)
        {
            for(int i=0;i<boatyard.Rooms.Count;i++)
            {
                var room=boatyard.Rooms[i];
                if(y!=room.DoorY || System.Math.Abs(x-room.DoorX)!=2) continue;
                bool left=x<room.DoorX;
                // Standing in the opening can hide the next brick around
                // the corner. Keep this end's cloth on the visible brick.
                if(mask!=0 && mask!=(left?8:2)) break;
                int style=room.Role switch
                {
                    "CuttersHouse"=>0, "ServiceHouse"=>1, "RecordsShelter"=>2, _=>-1
                };
                if(style>=0) return PeatWorksPalette.DoorHangings+2*style+(left?0:1);
            }
            return PeatWorksPalette.SandFrame(x,y,mask);
        }

        private bool Footway(int x,int y)
        {
            if (!boatyard.IsApproach(x,y)) return false;
            // Only the main hauling line and the actual house approaches get
            // stone. The reserved maneuvering space stays open, packed earth.
            if (y==12 || x==40 && y>12) return true;
            if (y<12)
                for (int i=0;i<boatyard.Rooms.Count;i++)
                    if (x==boatyard.Rooms[i].DoorX && y>=boatyard.Rooms[i].DoorY) return true;
            return false;
        }
    }
}
