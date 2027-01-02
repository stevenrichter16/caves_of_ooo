using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private Art.TownPage town;
        internal bool VillagePage => town!=null;
        private readonly Texture2D sillWater=Resources.Load<Texture2D>(FlatPixelSillRiverCatalog.ResourcePath);

        // A graph loaded without a town, a renamed site or a stale zone
        // retains the original material catalog. Do not construct settlement
        // data from a paint, portrait, remembered cell or spectator.
        internal static TownStyle TownAt(Zone zone)
        {
            if(zone?.ZoneID is SumpholdCompositionPlan.ZoneID or Ledger)
            {
                if(!SupportsSodden(zone))return TownStyle.None;
                var ctx=WorldLocationContext.For(zone);
                return ctx.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    !LairStacks.HasSavedColumn(ctx,zone.ZoneID)
                    ?(zone.ZoneID==Ledger?TownStyle.DrownedLedger:TownStyle.Sumphold):TownStyle.None;
            }
            if(zone?.ZoneID==SlipEastLighting.ZoneId)
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone))return TownStyle.None;
                var ctx=WorldLocationContext.For(zone);
                var map=ctx.WorldMap;
                return ctx.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(16,11)==BiomeType.Spread &&
                    map.GetPOI(16,11) is { Type:POIType.Village, Name:"Slip", Faction:"Villagers" } place &&
                    string.IsNullOrEmpty(place.Profile) && !LairStacks.HasSavedColumn(ctx,zone.ZoneID)
                    ?TownStyle.Slip:TownStyle.None;
            }
            if(zone?.ZoneID==TineCompositionPlan.ZoneID)
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone))return TownStyle.None;
                var context=WorldLocationContext.For(zone);
                var map=context.WorldMap;
                return context.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(13,7)==BiomeType.Spread && AreaCompositionScope.IsTineSite(map.GetPOI(13,7))
                    ?TownStyle.Tine:TownStyle.None;
            }
            if(zone?.ZoneID==CinderholdCompositionPlan.ZoneID)
                return IsIronTown(zone)?TownStyle.Cinderhold:TownStyle.None;
            if(zone?.ZoneID=="Overworld.5.9.0")
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone))return TownStyle.None;
                var context=WorldLocationContext.For(zone);
                var map=context.WorldMap;
                return context.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(5,9)==BiomeType.Spread && map.GetPOI(5,9) is { Faction:"BowerFolk" } posy && string.IsNullOrEmpty(posy.Profile)
                    ?TownStyle.Posy:TownStyle.None;
            }
            if(zone?.ZoneID==MarrowstyeCompositionPlan.ZoneID)
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone))return TownStyle.None;
                var context=WorldLocationContext.For(zone);
                var map=context.WorldMap;
                return context.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(12,12)==BiomeType.Spread && map.GetPOI(12,12)?.Name=="Marrowstye" &&
                    AreaCompositionScope.IsMarrowstyeSite(map.GetPOI(12,12)) && !LairStacks.HasSavedColumn(context,zone.ZoneID)
                    ?TownStyle.Marrowstye:TownStyle.None;
            }
            if(zone?.ZoneID==QuillholdCompositionPlan.ZoneID)
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone))return TownStyle.None;
                var context=WorldLocationContext.For(zone);
                var map=context.WorldMap;
                return context.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(14,9)==BiomeType.Spread && AreaCompositionScope.IsQuillholdSite(map.GetPOI(14,9)) && !LairStacks.HasSavedColumn(context,zone.ZoneID)
                    ?TownStyle.Quillhold:TownStyle.None;
            }
            if(zone?.ZoneID==TallyCompositionPlan.ZoneID)
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone))return TownStyle.None;
                var context=WorldLocationContext.For(zone);
                var map=context.WorldMap;
                return context.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(10,14)==BiomeType.Spread && AreaCompositionScope.IsTallySite(map.GetPOI(10,14))
                    ?TownStyle.Tally:TownStyle.None;
            }
            if(zone?.ZoneID==GantryCompositionPlan.ZoneID)
            {
                if(!FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return TownStyle.None;
                var context=WorldLocationContext.For(zone);
                var map=context.WorldMap;
                return context.SettlementManager?.ExistingSettlement(zone.ZoneID)!=null &&
                    map.GetBiome(7,8)==BiomeType.Spread && AreaCompositionScope.IsGantrySite(map.GetPOI(7,8))
                    ?TownStyle.Gantry:TownStyle.None;
            }
            if(zone?.ZoneID!=FlatPixelSillEnvelopeCatalog.ZoneID ||
                !FlatPixelSillEnvelopeCatalog.IsSupportedZone(zone)) return TownStyle.None;
            var registry=WorldLocationContext.For(zone).SettlementManager;
            return registry!=null && registry.TryGetExistingSite(zone.ZoneID,
                SettlementSiteDefinitions.MainWellSiteId,out var site) && site.SiteType==RepairableSiteType.Well
                ?TownStyle.Sill:TownStyle.None;
        }

        private void PrepareTown(Zone zone)
        {
            var site=TownAt(zone);
            if((town?.Style ?? TownStyle.None)!=site)
            {
                town?.Dispose();
                town=site==TownStyle.None?null:new Art.TownPage(site);
            }
            if(site==TownStyle.Gantry) PrepareGantry(zone);
            else crossing=null;
            if(site==TownStyle.Tine)PrepareTine(zone);
            else lakeside=null;
            if(site==TownStyle.Cinderhold)PrepareIronTown(zone);
            else foundry=null;

            if(site==TownStyle.Marrowstye)town.SetIntake(WorldLocationContext.For(zone).WorldSeed);
            if(site==TownStyle.Quillhold)town.SetArchive(WorldLocationContext.For(zone).WorldSeed);
            if(site==TownStyle.Tally)town.SetExchange(WorldLocationContext.For(zone).WorldSeed);
            town?.SetLight(Step);
        }

        private static int TownJoins(Zone zone,int x,int y,string name)
        {
            bool Join(int u,int v)
            {
                var q=VisibleSource(zone,u,v);
                if(q?.BlueprintName!=name || q.GetPart<PhysicsPart>()?.Solid!=true)return false;
                if(name=="TentWall" && zone.ZoneID==TallyCompositionPlan.ZoneID)
                    return FlatPixelSharedCampClothCatalog.CanonicalCloth(q);
                if(name==QuillholdCompositionPlan.WallBlueprint)
                    return PlainForm(q,"#") && q.GetPart<RenderPart>().ColorString=="&c" && QuillholdCompositionBuilder.Valid(q,name);
                if(name=="SandstoneWall")return PlainForm(q,"#") && FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(q,u,v)>=0;
                if(name is "StoneWall" or "VineWall")return FlatPixelSillEnvelopeCatalog.ForegroundFrame(q)>=0;
                return q.GetPart<DestructiblePart>() is not ({Gone:true} or {HP:<=0});
            }
            return (Join(x,y-1)?1:0)|(Join(x+1,y)?2:0)|(Join(x,y+1)?4:0)|(Join(x-1,y)?8:0);
        }

        private static int RiverEdges(Zone zone,int x,int y)
        {
            // Use only observable, plain surface water. Hidden liquid,
            // memory, spilled contents and hazards cannot grow a bank.
            bool Wet(int u,int v) => FlatPixelSillRiverCatalog.VisibleRiver(zone,u,v);
            return (Wet(x,y-1)?1:0)|(Wet(x+1,y)?2:0)|(Wet(x,y+1)?4:0)|(Wet(x-1,y)?8:0);
        }

        private int TownUnderfoot(Zone zone,int x,int y) => town.Style switch
        {
            TownStyle.Slip=>Art.EastRoad.Ground(x,y),
            TownStyle.DrownedLedger=>town.Bog(x,y),
            TownStyle.Sumphold=>town.YardEarth(x,y),
            TownStyle.Tine=>ShoreBed(zone,x,y),
            TownStyle.Posy=>Art.PosySoil(x,y),
            TownStyle.Marrowstye=>Art.MarrowYard(x,y),
            TownStyle.Quillhold=>Art.QuillholdSoil(x,y),
            TownStyle.Tally=>Art.TallySoil(x,y),
            TownStyle.Gantry=>Art.CrossTurf(x,y),
            _=>TownTurf(zone,x,y)
        };

        private int? TownPortrait(Zone zone,Entity owner,int x,int y) => town.Style switch
        {
            TownStyle.Slip=>SlipFixture(zone,owner,x,y),
            TownStyle.DrownedLedger=>DigFixture(zone,owner,x,y),
            TownStyle.Sumphold=>YardFixture(zone,owner,x,y),
            TownStyle.Tine=>LakeProp(zone,owner,x,y),
            TownStyle.Cinderhold=>ShiftProp(zone,owner,x,y),
            TownStyle.Posy=>PosyPiece(zone,owner,x,y),
            TownStyle.Marrowstye=>IntakeProp(zone,owner,x,y),
            TownStyle.Quillhold=>QuillProp(zone,owner,x,y),
            TownStyle.Tally=>TallyProp(zone,owner,x,y),
            TownStyle.Gantry when crossing!=null=>GantryRule(zone,owner,x,y,out _),
            TownStyle.Sill=>SillFixture(zone,owner,x,y),
            _=>null
        };

        private int TownTurf(Zone zone,int x,int y)
        {
            int edge=RiverEdges(zone,x,y);
            if(edge==4 && Art.TownGrain(x/3,y)%4==0 && x is not (40 or 41))
                return Art.TRush+(Art.TownGrain(x,y)&3);
            return edge==0?Art.SillTurf(x,y):Art.TShore+edge;
        }

        private static bool TownFixture(Zone zone,Entity owner,Cell cell,out RenderPart r)
            => FlatPixelFallbackCatalog.CurrentOwner(zone,cell,owner,out r) &&
                string.IsNullOrEmpty(r.VisualID) && string.IsNullOrEmpty(r.VisualVariant) &&
                string.IsNullOrEmpty(r.GlyphVariants) && !owner.HasTag("Creature") &&
                !owner.HasTag("Item") && !owner.HasTag("Player") &&
                (owner.GetPart<PhysicsPart>() is { Takeable:false, InInventory:null, Equipped:null } p &&
                    p.ParentEntity==owner || !owner.HasPart<PhysicsPart>() && owner.HasTag(owner.BlueprintName)
                    && owner.BlueprintName is "WellGroundMarker" or "OvenGroundMarker" or "LanternGroundMarker")
                && owner.GetPart<DestructiblePart>() is not ({ Gone:true } or { HP:<=0 });

        private static bool VialCabinet(Entity e,RenderPart face)
            => face.RenderString=="n" && face.ColorString=="&G" &&
                face.RenderLayer==1 && string.IsNullOrEmpty(face.BackgroundColor) &&
                e.GetPart<PhysicsPart>()?.Solid==true && e.GetPart<ContainerPart>()?.ParentEntity==e;

        private int? Furniture(Entity q,RenderPart r,int x,int y)
        {
            int n=Pattern(x,y);
            return (q.BlueprintName,r.RenderString) switch
            {
                ("Chair","h")=>Art.TChair+(n&1),
                ("Bed","=")=>Art.TBed+(n&3),
                ("MarketStall","=")=>Art.TMarket+(n&3),
                ("TinkersForge","n")=>Art.TAnvil,
                ("AlchemyStill","&")=>Art.TStill,
                ("WoodenBarrel","0")=>Art.TBarrel,
                ("Crate",_) when q.HasPart<ContainerPart>()=>Art.TCase,
                ("Sack","u") when q.HasPart<ContainerPart>()=>Art.TSack,
                ("Chest","=") when q.HasPart<ContainerPart>()=>Art.TChest,
                ("Shrine","_")=>Art.TVotive,
                _=>null
            };
        }

        internal static int Repair(Zone zone,Entity q,string id)
        {
            if(q==null || q.GetProperty("SettlementId")!=zone.ZoneID ||
                q.GetProperty("SettlementSiteId")!=id) return -1;
            var registry=WorldLocationContext.For(zone)?.SettlementManager;
            if(registry==null || !registry.TryGetExistingSite(zone.ZoneID,id,out var state))return -1;
            if(q.BlueprintName=="Well")
            {
                var w=q.GetPart<WellSitePart>();
                if(w==null || w.ParentEntity!=q || w.SettlementId!=zone.ZoneID || w.SiteId!=id ||
                    !q.HasPart<WellPart>() || state.SiteType!=RepairableSiteType.Well || state.Stage!=w.VisualStage)
                    return -1;
            }
            if(q.BlueprintName=="Oven")
            {
                var o=q.GetPart<OvenSitePart>();
                if(o==null || o.ParentEntity!=q || o.SettlementId!=zone.ZoneID || o.SiteId!=id ||
                    state.SiteType!=RepairableSiteType.HeatStone || state.Stage!=o.VisualStage) return -1;
            }
            if(q.BlueprintName=="WatchLantern")
            {
                var l=q.GetPart<LanternSitePart>();
                if(l==null || l.ParentEntity!=q || l.SettlementId!=zone.ZoneID || l.SiteId!=id ||
                    state.SiteType!=RepairableSiteType.LightBeacon || state.Stage!=l.VisualStage) return -1;
            }
            return state.Stage switch
            {
                RepairStage.Fouled=>0, RepairStage.TemporarilyPurified=>1,
                RepairStage.StableRepair=>2,RepairStage.ImprovedWithCaretaker=>3,_=>-1
            };
        }

        // A named, walkable landmark can occupy the same bed as the
        // current. QuestMarkerTrigger is a step trigger, like a trap. Grant
        // only this exact, non-consuming landmark its wet footing.
        internal static bool RiverStump(Zone zone,Entity owner)
            => zone.ZoneID==WorldMap.StartingZoneID && owner.BlueprintName=="OldStump" && owner.ID=="OldStump" &&
                owner.Parts.Count==3 && TownFixture(zone,owner,zone.GetEntityCell(owner),out var r) &&
                r.RenderString=="o" && r.ColorString=="&y" &&
                owner.GetPart<PhysicsPart>() is {Solid:false} &&
                owner.GetPart<CavesOfOoo.Storylets.QuestMarkerTriggerPart>() is
                    { Fact:"bmo_stump_reached", Value:1, ConsumeOnTrigger:false } marker && marker.ParentEntity==owner;

        // Water takes the primary tile. A real, disclosed fixture can
        // project above it without changing what the player stands on.
        private Tile FordDetail(Zone zone,Cell cell,Entity pool)
        {
            if(pool?.BlueprintName!="WaterPuddle" || cell is not { IsVisible:true, Explored:true } ||
                cell.Objects.Count<2 || !FlatPixelSillRiverCatalog.PermanentWater(zone.TileState.Get(cell.X,cell.Y)) ||
                pool.HasPart<RiverClayShelfPart>() || pool.HasPart<RiverFrostLichenPart>())return null;
            foreach(var item in cell.Objects)
            {
                if(item.BlueprintName is not ("OldStump" or "Campfire") || !cell.ShowsOccupant(item) ||
                    !WorldResourceActions.DisclosedGroundOccupant(item,zone,cell))continue;
                if(RiverStump(zone,item))return town.Get(Art.TWaterRoot);
                if(FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(item))
                    return town.Get((town.Style==TownStyle.DrownedLedger?Art.Archive.Fire:Art.WaterBrazier)+
                        (BeatingRelief.LiveCampfire(item)?1:0));
            }
            return null;
        }

        private int? SillFixture(Zone zone,Entity owner,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,owner,out var live))return null;
            if(owner.BlueprintName=="StairsDown" && QuayProp(zone,owner)==Art.Descent)return Art.TSteps;
            if(owner.BlueprintName=="DetectiveNotebook" && PlainForm(owner,"=") && live.ColorString=="&w" &&
                owner.HasTag("Item") && owner.GetPart<PhysicsPart>() is { Takeable:true } &&
                owner.GetPart<CavesOfOoo.Storylets.CompleteObjectiveOnTaken>() is
                    { Quest:"RootBeerGuyCase", Objective:"find_notebook" } goal && goal.ParentEntity==owner)
                return Art.TWitness;
            if(owner.BlueprintName=="CampfireGroundMarker" &&
                FlatPixelSettlementGroundCatalog.OrdinaryScorch(owner))return Art.TCinder+(Pattern(x,y)&3);
            if(!TownFixture(zone,owner,cell,out var render))return null;
            int stage;
            const string well=SettlementSiteDefinitions.MainWellSiteId;
            const string oven=SettlementSiteDefinitions.VillageOvenSiteId;
            const string lantern=SettlementSiteDefinitions.VillageLanternSiteId;
            switch(owner.BlueprintName)
            {
                case "OldStump" when RiverStump(zone,owner):
                    return Art.TPith;
                case "Well":
                    stage=Repair(zone,owner,well);
                    if(stage>=0 && render.RenderString=="O" && (x,y)==(40,12) &&
                        render.ColorString==(stage==0?"&y":stage==1?"&W":stage==2?"&c":"&C"))
                        return Art.TDraw+4*stage;
                    return null;
                case "Oven":
                    stage=Repair(zone,owner,oven);
                    return stage>=0 && render.RenderString=="#"?Art.TOven+stage:null;
                case "WatchLantern":
                    stage=Repair(zone,owner,lantern);
                    return stage>=0 && render.RenderString=="!"?Art.TSignal+stage:null;
                case "WellGroundMarker":
                    int side=(x,y) switch { (40,11)=>0,(41,12)=>1,(40,13)=>2,(39,12)=>3,_=>-1 };
                    if(side<0 || !owner.HasTag("WellGroundMarker") || render.RenderString!=".")return null;
                    stage=Repair(zone,owner,well);
                    if(stage<0 || VisibleSource(zone,40,12,"Well") is not { BlueprintName:"Well" } draw ||
                        Repair(zone,draw,well)!=stage) return null;
                    return Art.TDais+4*stage+side;
                case "OvenGroundMarker":
                case "LanternGroundMarker":
                    bool isLamp=owner.BlueprintName=="LanternGroundMarker";
                    stage=Repair(zone,owner,isLamp?lantern:oven);
                    return stage>=0&&owner.HasTag(owner.BlueprintName)?Art.TMat+stage+(isLamp?4:0):null;
                case "VillageDoor":
                    int slot=FlatPixelSillEnvelopeCatalog.ForegroundFrame(owner);
                    return slot is >=16 and <=19?Art.TDoor+slot-16:null;
                case "Hedge":
                    if(owner.GetPart<PhysicsPart>().Solid)
                        return Art.THedge+TownJoins(zone,x,y,"Hedge");
                    return null;
                case "SpreadFieldGate":
                    if(owner.GetPart<DoorPart>() is not { } gate || gate.ParentEntity!=owner || render.RenderString!=(gate.IsClosed?"+":"/")) return null;
                    int direction=VisibleSource(zone,x,y-1)?.BlueprintName=="Hedge" ||
                        VisibleSource(zone,x,y+1)?.BlueprintName=="Hedge" ? 2:0;
                    return Art.TGate+direction+(gate.IsClosed?0:1);
                case "VineWall":
                case "StoneWall":
                    int selected=FlatPixelSillEnvelopeCatalog.ForegroundFrame(owner);
                    if(selected<0)return null;
                    int mask=TownJoins(zone,x,y,owner.BlueprintName);
                    if(selected==8 && y==7 && x is 36 or 43 && mask!=0) return Art.TCarved+(x==43?1:0);
                    if(selected==8 && y==4 && x is 36 or 43 && (mask&4)!=0) return Art.TPorch+(x==43?3:0);
                    if(selected!=8 && (mask&10)!=0 && (mask&1)==0)return Art.TReedCap+mask;
                    return (selected==8?Art.TWall:Art.TThatch)+mask+16*(Pattern(x,y)&1);
            }
            return Furniture(owner,render,x,y);
        }

        private void PaintTown(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            if(town.Style==TownStyle.Slip)
            {
                PaintSlip(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.DrownedLedger)
            {
                PaintArchive(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Sumphold)
            {
                PaintShipyard(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Tine)
            {
                PaintTine(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Posy)
            {
                PaintPosy(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Marrowstye)
            {
                PaintMarrowstye(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Quillhold)
            {
                PaintQuillhold(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Tally)
            {
                PaintTally(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if(town.Style==TownStyle.Gantry)
            {
                PaintGantry(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            var owner=flat.Owner;
            var cell=zone.GetCell(x,y);
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,rooms,out int dry) && dry<8)
            {
                seen=dry<4?SeenTerrain.Grass:SeenTerrain.StoneFloor;
                ground=town.Get(dry<4?TownTurf(zone,x,y):Art.TFlag+(Pattern(x,y)&15));
            }
            else if(flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water &&
                Frame(ground,sillWater,out int edge) && edge<16)
            {
                seen=SeenTerrain.Canal;
                ground=town.Get(Art.TownCurrent(x,y,edge));
            }
            else if(flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water &&
                FlatPixelSillRiverCatalog.BankStrip(ground) is int bar && bar>=0)
            {
                seen=SeenTerrain.Canal;
                ground=town.Get(Art.TShoal+bar*4);
            }
            else if(!flat.LocalGround && !flat.AmbientBackdrop &&
                FlatPixelSillEnvelopeCatalog.TryGetDisclosedDryFloor(zone,x,y,out var floor))
            {
                bool stone=floor.BlueprintName=="StoneFloor";
                seen=stone?SeenTerrain.StoneFloor:SeenTerrain.Grass;
                ground=town.Get(stone?Art.TFlag+(Pattern(x,y)&15):TownTurf(zone,x,y));
            }
            else if(!flat.LocalGround && !flat.AmbientBackdrop &&
                cell is {IsVisible:true,Explored:true} && zone.TileState.Get(x,y) is not {IsEmpty:false})
            {
                // These marks *are* the wearing surface. Keep its footing
                // underneath a visitor as well as underneath the equipment.
                foreach(var mark in cell.Occupants)
                {
                    if(mark.BlueprintName is not ("WellGroundMarker" or "OvenGroundMarker" or "LanternGroundMarker")
                        || !mark.HasTag(mark.BlueprintName) || !TownFixture(zone,mark,cell,out _)
                        || mark.GetProperty("SettlementId")!=zone.ZoneID)continue;
                    ground=town.Get(Art.SillTurf(x,y));
                    break;
                }
            }
            if(seen==SeenTerrain.Canal && !front && !detail)detail=FordDetail(zone,cell,owner);
            if(front && owner!=null)
            {
                int resident=PeatWorksFigures.LocalBody(zone,owner);
                if(owner.BlueprintName=="Player" && PlainForm(owner,"@")) front=At(Art.Traveler);
                else if(resident!=0) front=At(Art.Residents+resident-PeatWorksFigures.Watch);
                else if(owner.BlueprintName=="SillSettlingDeposit" && FlatPixelSillRiverCatalog.BankStrip(front) is int pocket &&
                    pocket is >=9 and <=11) front=town.Get(Art.TShoal+pocket*4);
                else if(SillFixture(zone,owner,x,y) is int slot)
                {
                    front=town.Get(slot);
                    if(owner.GetPart<PhysicsPart>()?.Solid==true &&
                        owner.BlueprintName is "StoneWall" or "VineWall" or "Well" or "Oven" or "MarketStall" or "Hedge")
                        CourtShade[y*Zone.Width+x]=true;
                    if(owner.BlueprintName=="StoneWall") seen=SeenTerrain.StoneWall;
                    if(owner.BlueprintName=="VineWall") seen=SeenTerrain.GuestWall;
                }
            }
            if(y==4 && !front && !detail && x is 37 or 38 or 41 or 42 && seen==SeenTerrain.Grass &&
                owner?.BlueprintName=="Grass" && zone.TileState.Get(x,y) is not {IsEmpty:false})
            {
                int root=x<=38?36:43, part=Math.Abs(x-root);
                if(VisibleSource(zone,root,4,"StoneWall") is {BlueprintName:"StoneWall"} anchor &&
                    SillFixture(zone,anchor,root,4)==Art.TPorch+(root==43?3:0) &&
                    (part==1 || VisibleSource(zone,(root+x)/2,4)?.BlueprintName=="Grass" &&
                        zone.TileState.Get((root+x)/2,4) is not {IsEmpty:false}))
                    front=town.Get(Art.TPorch+(root==43?3:0)+part);
            }
            Fog?.Observe(x,y,seen);
        }
    }
}
