using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Extends ZoneManager to route overworld zone IDs through the WorldMap
    /// for biome-specific generation pipelines. POI zones (villages, lairs)
    /// get specialized pipelines.
    /// </summary>
    public class OverworldZoneManager : ZoneManager
    {
        public WorldMap WorldMap { get; private set; }
        public SettlementManager SettlementManager { get; private set; }
        /// <summary>Bounded new-world rare source selection; restored saves never reroll it.</summary>
        public SpreadRareEncounterPlan RareEncounters { get; internal set; }
        /// <summary>Independent bounded expedition; missing saved metadata stays disabled.</summary>
        public SpreadWayhousePlan Wayhouse { get; internal set; }
        /// <summary>New-world exploration metadata; legacy saves remain disabled.</summary>
        public SpreadExplorationPlan Exploration { get; internal set; }
        // Ordinary new games use the delivered exploration tranche; load candidates
        // remain unbound until their saved metadata is read.
        private const bool EnableFreshExploration = true;
        // Final validation belongs to the generation attempt even if a callback
        // replaces the selected plan before acceptance.
        internal SpreadWayhousePlan StagedWayhouse;
        private readonly Dictionary<string,SoddenDistrict.Attempt> stagedSodden=new Dictionary<string,SoddenDistrict.Attempt>();
        private SumpholdFurnishingBuilder stagedSumphold;
        private System.Func<int> _turnProvider;

        public OverworldZoneManager(EntityFactory factory, int worldSeed = 0)
            : this(factory, worldSeed, activate: true) { }

        /// <summary>Decode an isolated candidate without publishing its default settlement registry.</summary>
        internal OverworldZoneManager(EntityFactory factory, int worldSeed, bool activate)
            : this(factory, worldSeed, activate, restoring: false) { }

        internal OverworldZoneManager(EntityFactory factory, int worldSeed, bool activate, bool restoring)
            : base(factory, worldSeed)
        {
            WorldMap = WorldGenerator.Generate(WorldSeed);
            RareEncounters = SpreadRareEncounterPlan.Create(this);
            Wayhouse = SpreadWayhousePlan.Create(this);
            Exploration = restoring ? SpreadExplorationPlan.Unbound(this)
                : EnableFreshExploration ? SpreadExplorationPlan.Create(this) : SpreadExplorationPlan.Legacy(this);
            SettlementManager = new SettlementManager(
                currentTurnProvider: null,
                poiResolver: ResolvePointOfInterestForSettlement,
                activate: activate);
        }

        /// <summary>Legacy-layout preview retained for existing tools and baseline comparisons.
        /// Use the explicit overload with true for current exploration. Neither publishes a registry.</summary>
        public static OverworldZoneManager CreateDetached(EntityFactory factory,int worldSeed)
            =>CreateDetached(factory,worldSeed,enableExploration:false);

        /// <summary>Explicit new-world fixture/preview opt-in, never old-save adoption.</summary>
        public static OverworldZoneManager CreateDetached(EntityFactory factory,int worldSeed,bool enableExploration)
        {
            var manager=new OverworldZoneManager(factory,worldSeed,activate:false);
            manager.Exploration=enableExploration?SpreadExplorationPlan.Create(manager):SpreadExplorationPlan.Legacy(manager);
            return manager;
        }

        protected override ZoneGenerationPipeline GetPipelineForZone(string zoneID)
        {
            var captured=Exploration;
            var guard=captured?.Guard(this,zoneID);
            var pipeline=CreatePipelineForZone(zoneID);
            if(captured?.TryGetPlacement(this,zoneID,out var assignment)==true)
            {
                HazardTerrainBuilder hazards=null;
                SpreadCompositionBuilder land=null;PopulationBuilder population=null;ContainerBuilder containers=null;HaulablePropBuilder haul=null;
                foreach(var builder in pipeline.Builders)
                {
                    if(builder is SpreadCompositionBuilder composition){composition.Topology=assignment.Topology;composition.CapturePassageSources=captured.Version>=5&&(assignment.Family==SpreadExplorationFamily.FieldPassage||captured.Version>=7&&assignment.Family==SpreadExplorationFamily.HeavySalvage);composition.CaptureCookingSources=captured.Version>=6&&assignment.Family==SpreadExplorationFamily.CoolingWorkPatch;composition.CaptureCoverSources=captured.Version>=8&&assignment.Family==SpreadExplorationFamily.HuntThroughCover;land=composition;}
                    if(builder is PopulationBuilder people)population=people;
                    if(builder is HazardTerrainBuilder patches)hazards=patches;
                    if(builder is ContainerBuilder stock)containers=stock;
                    if(builder is HaulablePropBuilder heavy){heavy.CaptureSourceReceipts=captured.Version>=7&&assignment.Family==SpreadExplorationFamily.HeavySalvage;haul=heavy;}
                }
                // The collector's bird, loose goods and home are one joint
                // encounter. Keep its terrain and original roll stream together.
                bool field=SpreadFieldLayout.Eligible(zoneID,assignment.Topology);
                if(land!=null && (field || assignment.Family!=SpreadExplorationFamily.CollectorReturn
                    && SpreadHedgerowLayout.Eligible(zoneID,assignment.Topology)))
                {
                    land.ArrangeWorkingField=true;
                    pipeline.AddBuilder(new SpreadFarmTracksBuilder(this,land));
                    if(field) pipeline.AddBuilder(new SpreadGrainBankBuilder(this,land));
                    // The field-only species stream remains independent of wet patches.
                    if(population!=null && field)
                        population.PopulationSeed=unchecked((int)SpreadExplorationPlan.Rank(WorldSeed,zoneID,"population"));
                    if(hazards!=null && hazards.PlacementScore==null)
                        hazards.PlacementScore=land.FieldMarginScore;
                    if(containers!=null && containers.PlacementScore==null)
                        containers.PlacementScore=land.FieldSupplyScore;
                }
                // A v2 quiet address stays quiet; it must not borrow the old independent selector.
                pipeline.RemoveBuilders<SpreadWildernessSituationBuilder>();
                if(land!=null&&SpreadRiverMeadowBuilder.Eligible(assignment))
                {
                    land.ArrangeRiver=true;
                    pipeline.AddBuilder(new SpreadRiverMeadowBuilder(this,land));
                }
                if(land!=null&&SpreadFallowBuilder.Eligible(assignment))
                    pipeline.AddBuilder(new SpreadFallowBuilder(this,land));
                if(land!=null&&SpreadMeadowBuilder.Eligible(assignment))
                    pipeline.AddBuilder(new SpreadMeadowBuilder(this,land));
                if(land!=null&&SpreadOldRoadBuilder.Eligible(assignment))
                    pipeline.AddBuilder(new SpreadOldRoadBuilder(this,land));
                if(land!=null&&assignment.Family==SpreadExplorationFamily.LastGleanings
                    &&assignment.Topology==SpreadExplorationTopology.BankCrossing)
                    pipeline.AddBuilder(new SpreadFieldMarginBuilder(this,land));
                if(assignment.Family!=SpreadExplorationFamily.None&&land!=null&&population!=null&&containers!=null)
                    pipeline.AddBuilder(new SpreadExplorationBuilder(this,land,population,containers,haul,captured.Version>=8&&assignment.Family==SpreadExplorationFamily.HuntThroughCover));
            }
            var cropSite=BiomeCropPlan.ForZone(this,zoneID);
            if(cropSite!=null&&!stagedSodden.ContainsKey(zoneID))pipeline.AddBuilder(new BiomeCropPlacement(this,cropSite));
            if(guard!=null)pipeline.AddBuilder(guard);
            return pipeline;
        }

        private ZoneGenerationPipeline CreatePipelineForZone(string zoneID)
        {
            // World-map zone: a singular Zone the player physically
            // inhabits when they ascend. ZoneID has no dots — see
            // WorldMap.WorldMapZoneID. Mirrors Qud's IsWorldMap pattern.
            if (WorldMap.IsWorldMapZoneID(zoneID))
                return CreateWorldMapPipeline();

            if (!WorldMap.IsOverworldZoneID(zoneID))
                return base.GetPipelineForZone(zoneID);

            var (wx, wy, wz) = WorldMap.FromZoneID(zoneID);
            if (!WorldMap.InBounds(wx, wy))
                return base.GetPipelineForZone(zoneID);

            if (zoneID == MultiCellPilotRuntime.ZoneID)
            {
                var pilot = new ZoneGenerationPipeline();
                pilot.AddBuilder(new MultiCellPilotBuilder());
                return pilot;
            }

            if (LairStacks.TryPlan(this, zoneID, out var lairPlan))
            {
                var stack = new ZoneGenerationPipeline();
                stack.AddBuilder(new LairStackBuilder(this, lairPlan));
                return stack;
            }

            BiomeType biome = WorldMap.GetBiome(wx, wy);
            var poi = WorldMap.GetPOI(wx, wy);

            if(SoddenDistrict.Eligible(this,zoneID))
            {
                var attempt=new SoddenDistrict.Attempt(this,zoneID);stagedSodden[zoneID]=attempt;
                var district=new ZoneGenerationPipeline();district.AddBuilder(attempt.Builder);return district;
            }
            stagedSodden.Remove(zoneID);

            // W5.1 (Docs/FELLING-W5-PLAN.md sweep row 1) — a sinkhole is
            // the ONE POI type that means something below z=0, so it is
            // resolved BEFORE the generic depth branch. Every other POI
            // describes a surface chunk only; before this, `wz > 0`
            // returned the anonymous cave pipeline without ever reading
            // the POI, and a sinkhole's own descent and floor generated
            // as generic caves.
            if (poi != null && poi.Type == POIType.Sinkhole)
            {
                if (GinmereCompositionPlan.IsSupportedZone(zoneID) && poi.Name == "Ginmere"
                    && SinkholeArchetypes.ForSite(poi) == SinkholeArchetype.DrownedSima)
                    return CreateGinmerePipeline(biome, wz, GetTierForCoords(wx, wy));
                if(CathedralCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsCathedralSite(poi))
                    return CreateSanctumPipeline(biome,wx,wy,wz,true);
                if(StillleafCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsStillleafSite(poi))
                    return CreateSanctumPipeline(biome,wx,wy,wz,false);
                if(OlderdeepCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsOlderdeepSite(poi))
                    return CreateOlderdeepPipeline(biome,wx,wy,wz);
                return CreateSinkholePipeline(biome, poi, wx, wy, wz);
            }

            // ER.1 (Docs/ENDING-ROUTES.md): the Root is the second POI that means
            // something below z=0 — its chamber lies one level down; deeper is
            // ordinary underground.
            if (poi != null && poi.Type == POIType.Root && wz <= 1)
                return CreateRootPipeline(biome, wx, wy, wz);

            // A current, physical glade stair owns this one shallow store.
            // Old cached surface/cave graphs keep their literal contents.
            if (zoneID == GleanersCellarBuilder.ZoneID && GleanersDistrict.CanBuildCellar(this))
            {
                var cellar = new ZoneGenerationPipeline();
                cellar.AddBuilder(new GleanersCellarBuilder(WorldSeed, Exploration?.Enabled==true && Exploration.Version>=11, Exploration?.WorldKey, Exploration?.Enabled==true && Exploration.Version>=12, Exploration?.Enabled==true && Exploration.Version>=17));
                return cellar;
            }

            // Underground zones use a dedicated pipeline
            if (wz > 0)
                return CreateUndergroundPipeline(wz,
                    UndergroundLayoutPlan.Select(WorldSeed,zoneID,biome,poi,Factory), ZoneTierPolicy.TierFor(zoneID));

            // Check for POI -- villages, lairs, and river chunks get special pipelines
            if (poi != null)
            {
                switch (poi.Type)
                {
                    case POIType.Village:
                        return CreateVillagePipeline(biome, poi, zoneID);
                    case POIType.Lair:
                        return CreateLairPipeline(biome, poi);
                    case POIType.MerchantCamp:
                        // BIOME-OVERHAUL B1: the $ on the map is now a
                        // real camp — biome pipeline + a GUARANTEED camp
                        // stamp (previously this fell through to plain
                        // wilderness and the camp POI meant nothing).
                        return CreateMerchantCampPipeline(biome, GetTierForCoords(wx, wy));
                    case POIType.FellingSite:
                        var felling = new ZoneGenerationPipeline();
                        felling.AddBuilder(new FellingSiteBuilder());
                        return felling;
                    case POIType.RiverChunk:
                        return CreateRiverChunkPipeline();
                }
            }

            if(zoneID==ReferenceGladePlan.ZoneID&&biome==BiomeType.Spread&&poi==null
                &&ReferenceGladeBuilder.SupportsContent(Factory))
            {var glade=new ZoneGenerationPipeline();glade.AddBuilder(new ReferenceGladeBuilder(WorldSeed, Exploration?.Enabled==true && Exploration.Version>=12));return glade;}

            // Determine tier from distance to center
            int tier = GetTierForCoords(wx, wy);

            switch (biome)
            {
                case BiomeType.Desert:
                    return CreateDesertPipeline(tier);
                case BiomeType.Jungle:
                    return CreateJunglePipeline(tier);
                case BiomeType.Ruins:
                    return CreateRuinsPipeline(tier);

                // The Felling world. W0.6 gives every canon biome a
                // PLAYABLE zone by borrowing its nearest legacy terrain
                // generator; each biome's own formations land in its own
                // phase (W1 Spread, W2 Beating, W3 Sodden, W4 Grovelands,
                // W6 Stump, W7 Overwrit). The point of W0 is that the
                // authored map ships walkable, not that it ships
                // finished.
                case BiomeType.Spread:
                    var spread = CreateSpreadPipeline(tier, composed: SpreadCompositionPlan.IsWildernessZone(zoneID));
                    if (zoneID == MarketLandingSite.ZoneID && poi == null && MarketLandingSite.Supports(Factory))
                        foreach (var builder in spread.Builders)
                            if (builder is SpreadCompositionBuilder land) land.MarketLanding = true;
                    if (RareEncounters?.Selects(this, zoneID) == true)
                        foreach (var builder in spread.Builders)
                            if (builder is PopulationBuilder population && population.Table?.Name == "SpreadTier1")
                                population.SpreadEncounter = new SpreadRareEncounterBuilder(this);
                    bool wayhouseSelected=Wayhouse?.Selects(this,zoneID)==true;
                    string situation=SpreadWildernessSituationPlan.Select(this,zoneID,Wayhouse?.ZoneID);
                    if (wayhouseSelected||situation=="cargo"||situation=="shelter")
                    {
                        SpreadCompositionBuilder land=null;PopulationBuilder people=null;ContainerBuilder caches=null;
                        foreach(var builder in spread.Builders)
                        {
                            if(builder is SpreadCompositionBuilder composition)land=composition;
                            if(builder is PopulationBuilder source)people=source;
                            if(builder is ContainerBuilder container)caches=container;
                        }
                        if(land!=null&&people!=null&&caches!=null)
                        {
                            if(wayhouseSelected)spread.AddBuilder(new SpreadWayhouseBuilder(this,land,people,caches));
                            else spread.AddBuilder(new SpreadWildernessSituationBuilder(this,land,people,caches,Wayhouse?.ZoneID));
                        }
                    }
                    return WithDensity(WithWaysites(spread, biome, tier, zoneID), biome, zoneID);
                case BiomeType.Sodden:
                    return WithWaysites(CreateSoddenPipeline(tier, composed: SoddenCompositionPlan.IsWildernessZone(zoneID)), biome, tier, zoneID);
                case BiomeType.Beating:
                    if (zoneID == TenthFireZoneID)
                        return CreateTenthFirePipeline(tier);
                    return WithDensity(WithWaysites(CreateBeatingPipeline(tier, zoneID, composed: BeatingCompositionPlan.IsWildernessZone(zoneID)), biome, tier, zoneID), biome, zoneID);
                case BiomeType.Grovelands:
                {
                    // W4.4 SM-D (R8): the Bloom-front registers HERE —
                    // the wilderness arm, reached only when poi == null —
                    // and never inside CreateGrovelandsPipeline, which
                    // the MerchantCamp pipeline reuses. Villages (all
                    // authored Places incl. Cinderhold), lairs, river
                    // chunks, and camps are excluded structurally.
                    // W4.5 — design gate 4: the doll's grove is built
                    // BARE, the tenth fire's lesson applied (W2.8: "the
                    // mystery needs emptiness" — its first look pass put
                    // the fire beside a hermit's hut). No ambient
                    // stamps, no containers, no Bloom-front; the grove
                    // formation forced, the doll, and Choir-country
                    // fauna, which belongs.
                    if (zoneID == WovenDollZoneID)
                        return CreateWovenDollPipeline(tier);
                    var grove = CreateGrovelandsPipeline(tier, composed: true, zoneID: zoneID);
                    grove.AddBuilder(new BloomFrontBuilder {
                        KeepApproaches=FormationSelector.For(biome,zoneID) is Formation.TendrilFen or Formation.FruitingWall or Formation.Grove or Formation.CompostingField
                    });
                    return WithWaysites(grove, biome, tier, zoneID);
                }
                case BiomeType.Overwrit:
                    return CreateOverwritPipeline(tier, zoneID);
                case BiomeType.Stump:
                    return WithWaysites(CreateStumpPipeline(tier, StumpBands.BandAt(wx, wy), composed: StumpCompositionPlan.IsWildernessZone(zoneID), zoneID: zoneID), biome, tier, zoneID);

                case BiomeType.Cave:
                default:
                    return CreateCavePipeline(tier);
            }
        }

        /// <summary>A wild chunk's waysites (Docs/CHUNK-ACTIVITY.md): small authored situations with
        /// real verbs, placed after the ambient landmarks. Curated zones are never eligible
        /// (<see cref="WaysitePlan.IsEligible"/>); the Overwrit's budget is zero by canon.</summary>
        private ZoneGenerationPipeline WithWaysites(ZoneGenerationPipeline pipeline, BiomeType biome, int tier, string zoneID)
        {
            if (pipeline != null && WaysitePlan.IsEligible(this, zoneID)) pipeline.AddBuilder(new WaysiteBuilder(biome, tier, WorldSeed));
            return pipeline;
        }

        /// <summary>Structure for a sparse wild chunk's empty sectors (Docs/CHUNK-ACTIVITY.md §9): copses,
        /// field trees, hedge runs and tuft drifts in the Spread; outcrops and brush in the Beating. Never
        /// where an exploration family owns the chunk (<see cref="ChunkDensityPlan.IsEligible"/>).</summary>
        private ZoneGenerationPipeline WithDensity(ZoneGenerationPipeline pipeline, BiomeType biome, string zoneID)
        {
            if (pipeline != null && ChunkDensityPlan.IsEligible(this, zoneID))
                pipeline.AddBuilder(new ChunkDensityBuilder(biome, ChunkDensityPlan.FormationOf(biome, zoneID), WorldSeed));
            return pipeline;
        }

        /// <summary>
        /// BIOME-OVERHAUL B1 — a MerchantCamp POI zone is its biome's
        /// normal wilderness PLUS a guaranteed camp stamp (second
        /// LandmarkBuilder with a catalog override; the ambient one
        /// still runs from the biome pipeline). TradeStockBuilder in
        /// the biome pipeline auto-stocks the camp's Villagers-faction
        /// NPCs, so the Merchant arrives with goods and a wallet.
        /// </summary>
        private ZoneGenerationPipeline CreateMerchantCampPipeline(BiomeType biome, int tier)
        {
            ZoneGenerationPipeline pipeline;
            switch (biome)
            {
                case BiomeType.Desert: pipeline = CreateDesertPipeline(tier); break;
                case BiomeType.Jungle: pipeline = CreateJunglePipeline(tier); break;
                case BiomeType.Ruins: pipeline = CreateRuinsPipeline(tier); break;
                case BiomeType.Spread: pipeline = CreateSpreadPipeline(tier); break;
                case BiomeType.Sodden: pipeline = CreateSoddenPipeline(tier); break;
                case BiomeType.Beating: pipeline = CreateBeatingPipeline(tier); break;
                case BiomeType.Grovelands: pipeline = CreateGrovelandsPipeline(tier); break;
                case BiomeType.Overwrit: pipeline = CreateOverwritPipeline(tier); break;
                case BiomeType.Stump: pipeline = CreateStumpPipeline(tier); break;
                case BiomeType.Cave:
                default: pipeline = CreateCavePipeline(tier); break;
            }
            // Priority 3790: the guaranteed camp claims open space
            // BEFORE the ambient wilderness stamps (3800) — see the
            // LandmarkBuilder priority docstring.
            pipeline.AddBuilder(new LandmarkBuilder(biome, tier,
                new[] { StampCatalog.MerchantCamp(biome) }, priority: 3790));
            return pipeline;
        }

        /// <summary>
        /// The zone's Strangeness Tier, read from the authored table
        /// (Felling W0.6). This used to be a Manhattan-distance formula
        /// duplicated here AND in WorldGenerator — and tier was computed
        /// twice per zone besides (stamped into the POI at generation,
        /// recomputed at pipeline time), so the two could drift. One
        /// table now answers both.
        ///
        /// <para>Canon's rule, kept: tier is authored, not radial. Slip
        /// is a Tier-3 wound a day's walk from Tier-1 farmland, and that
        /// is the point (Lore/History/02_Geography.md).</para>
        /// </summary>
        private int GetTierForCoords(int wx, int wy)
            => WorldMapAuthoring.TierAt(wx, wy);

        private ZoneGenerationPipeline CreateCavePipeline(int tier = 1)
        {
            var pipeline = ZoneGenerationPipeline.CreateCavePipeline(PopulationTable.GetBiomeTable(BiomeType.Cave, tier));
            pipeline.AddBuilder(new CaveEntranceBuilder(this));
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Cave, tier));
            pipeline.AddBuilder(new HazardTerrainBuilder(BiomeType.Cave));
            // LOOT OVERHAUL SM6 — every zone type gets containers now.
            pipeline.AddBuilder(new ContainerBuilder(BiomeType.Cave, tier,
                ContainerPlacementService.ZoneKind.Wilderness));
            return pipeline;
        }

        /// <summary>
        /// Pipeline for the singular world-map zone the player ascends
        /// into via <c>WorldMapTraversal.Ascend</c>. The builder embeds
        /// the 20×20 logical worldmap inside the 80×25 zone with
        /// impassable wall borders. Mirrors Qud's pattern (the world
        /// map IS a Zone, not a modal UI).
        /// </summary>
        private ZoneGenerationPipeline CreateWorldMapPipeline()
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new WorldMapZoneBuilder(WorldMap));
            return pipeline;
        }

        /// <summary>W5.1 — the sinkhole stack. One POI, three bespoke
        /// levels: the Mouth you find (z=0), the Descent you survive
        /// (z=1), the Floor that is a different place per sinkhole
        /// (z=2+, generic for now — W5.3 gives it archetypes).
        ///
        /// <para><b>R5 decided:</b> a sinkhole floor's tier is the
        /// SURFACE tier + 1 (canon's rule, FELLING-WORLD-DESIGN §3),
        /// not the generic <c>depth/3 + 1</c> the anonymous cave stack
        /// uses. The two formulas would have disagreed; this is the one
        /// that holds for holes.</para></summary>
        private ZoneGenerationPipeline CreateGinmerePipeline(BiomeType biome, int depth, int surfaceTier)
        {
            var pipeline=new ZoneGenerationPipeline();
            var terrain=new GinmereCompositionBuilder(WorldSeed);
            pipeline.AddBuilder(terrain);
            string floor=depth==0?"Grass":"SandstoneFloor";
            pipeline.AddBuilder(new ConnectivityBuilder { FloorBlueprint=floor });
            if(depth==0) pipeline.AddBuilder(new SinkholeMouthBuilder(this));
            else
            {
                pipeline.AddBuilder(new StairsUpBuilder(this));
                pipeline.AddBuilder(new StairsDownBuilder(this));
                pipeline.AddBuilder(new StairConnectorBuilder(floor));
            }
            pipeline.AddBuilder(new GinmereArrivalReservationBuilder());
            pipeline.AddBuilder(new HazardTerrainBuilder(depth==0?biome:BiomeType.Cave,underground:depth>0));
            if(depth==2)pipeline.AddBuilder(new PopulationBuilder(PopulationTable.StumpSima()));
            pipeline.AddBuilder(new PopulationBuilder(depth==0?PopulationTable.GetBiomeTable(biome,surfaceTier)
                :PopulationTable.UndergroundTier(depth, false, ZoneTierPolicy.TierBelow(surfaceTier, depth))) { HabitatFilter=StumpFaunaHabitat.Allows });
            pipeline.AddBuilder(new ContainerBuilder(depth==0?biome:BiomeType.Cave,
                depth==0?surfaceTier:System.Math.Min(surfaceTier+1,8),
                depth==0?ContainerPlacementService.ZoneKind.Wilderness:ContainerPlacementService.ZoneKind.Underground));
            if(depth==0)pipeline.AddBuilder(new TradeStockBuilder());
            if(depth==1)pipeline.AddBuilder(new GinmereStoneRibsBuilder(this,terrain));
            if(depth==2)pipeline.AddBuilder(new GinmereNestFinalizer());
            return pipeline;
        }

        // ER.1 (Docs/ENDING-ROUTES.md): the Root's two levels. The mouth is the
        // stump's own wilderness with the cleft's way down; the chamber is the
        // ordinary underground base with the hollow and the face carved into it
        // and no way further down.
        private ZoneGenerationPipeline CreateRootPipeline(BiomeType biome, int wx, int wy, int depth)
        {
            if (depth == 0)
            {
                var mouth = CreateSurfaceWildernessFor(biome, GetTierForCoords(wx, wy), StumpBands.BandAt(wx, wy));
                mouth.RemoveBuilders<CaveEntranceBuilder>();
                mouth.AddBuilder(new RootMouthBuilder(this));
                return mouth;
            }
            var chamber = CreateUndergroundPipeline(depth, null, ZoneTierPolicy.TierBelow(GetTierForCoords(wx, wy), depth));
            chamber.RemoveBuilders<StairsDownBuilder>();
            chamber.AddBuilder(new RootChamberBuilder());
            return chamber;
        }

        // Finite authored stacks share the native travel/population spine.
        // Their bases shape useful spaces; existing stamps still own the Choir
        // residents and the archive's seal. Nothing repairs the sealed room.
        private ZoneGenerationPipeline CreateSanctumPipeline(BiomeType biome,int wx,int wy,int depth,bool cathedral)
        {
            int surfaceTier=GetTierForCoords(wx,wy);
            var pipeline=new ZoneGenerationPipeline();
            pipeline.AddBuilder(cathedral?(IZoneBuilder)new CathedralCompositionBuilder(WorldSeed):new StillleafCompositionBuilder(WorldSeed));
            string floor=depth==0?(cathedral?"Grass":"TepuiStone"):"SandstoneFloor";
            pipeline.AddBuilder(new ConnectivityBuilder{FloorBlueprint=floor});
            if(depth==0)pipeline.AddBuilder(new SinkholeMouthBuilder(this));
            else
            {
                if(depth==2&&cathedral)pipeline.AddBuilder(new ChoirCathedralBuilder());
                pipeline.AddBuilder(new StairsUpBuilder(this));
                pipeline.AddBuilder(new StairsDownBuilder(this));
                pipeline.AddBuilder(new StairConnectorBuilder(floor));
                if(depth==2&&!cathedral)pipeline.AddBuilder(new SealedLibraryBuilder());
            }
            pipeline.AddBuilder(cathedral?(IZoneBuilder)new CathedralArrivalReservationBuilder():new StillleafArrivalReservationBuilder());
            pipeline.AddBuilder(new HazardTerrainBuilder(depth==0?biome:BiomeType.Cave,underground:depth>0));
            var population=depth==0
                ?(biome==BiomeType.Stump?PopulationTable.GetStumpTable(StumpBands.BandAt(wx,wy),surfaceTier):PopulationTable.GetBiomeTable(biome,surfaceTier))
                :(!cathedral&&depth==2?PopulationTable.CaveTier3():PopulationTable.UndergroundTier(depth, false, ZoneTierPolicy.TierBelow(surfaceTier, depth)));
            pipeline.AddBuilder(new PopulationBuilder(population){HabitatFilter=StumpFaunaHabitat.Allows});
            pipeline.AddBuilder(new ContainerBuilder(depth==0?biome:BiomeType.Cave,
                depth==0?surfaceTier:(!cathedral&&depth==2?3:System.Math.Min(surfaceTier+1,8)),
                depth==0?ContainerPlacementService.ZoneKind.Wilderness:ContainerPlacementService.ZoneKind.Underground));
            if(depth==0)pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            if(Diag.IsChannelEnabled("worldmap"))Diag.Record("worldmap","SanctumRouted",payload:new{wx,wy,depth,cathedral});
            return pipeline;
        }

        // The native FoundingVillage stamp remains the sole author of the body,
        // plume and attendants. This finite base supplies approaches and landings.
        private ZoneGenerationPipeline CreateOlderdeepPipeline(BiomeType biome,int wx,int wy,int depth)
        {
            int tier=GetTierForCoords(wx,wy);
            var pipeline=new ZoneGenerationPipeline();
            pipeline.AddBuilder(new OlderdeepCompositionBuilder(WorldSeed));
            string floor=depth==0?"Grass":"SandstoneFloor";
            // The founding base already connects its four entrances. Generic
            // random edge cuts would become sealed tails after the chamber stamp.
            if(depth!=2)pipeline.AddBuilder(new ConnectivityBuilder{FloorBlueprint=floor});
            if(depth==0)pipeline.AddBuilder(new SinkholeMouthBuilder(this));
            else
            {
                pipeline.AddBuilder(new StairsUpBuilder(this));
                pipeline.AddBuilder(new StairsDownBuilder(this));
                pipeline.AddBuilder(new StairConnectorBuilder(floor));
                if(depth==2)pipeline.AddBuilder(new FoundingVillageBuilder());
            }
            pipeline.AddBuilder(new OlderdeepArrivalReservationBuilder(WorldSeed));
            pipeline.AddBuilder(new HazardTerrainBuilder(depth==0?biome:BiomeType.Cave,underground:depth>0));
            pipeline.AddBuilder(new PopulationBuilder(depth==0?PopulationTable.GetBiomeTable(biome,tier):PopulationTable.UndergroundTier(depth, false, ZoneTierPolicy.TierBelow(tier, depth)))
                {HabitatFilter=StumpFaunaHabitat.Allows});
            pipeline.AddBuilder(new ContainerBuilder(depth==0?biome:BiomeType.Cave,depth==0?tier:System.Math.Min(tier+1,8),
                depth==0?ContainerPlacementService.ZoneKind.Wilderness:ContainerPlacementService.ZoneKind.Underground));
            if(depth==0)pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            return pipeline;
        }

        private ZoneGenerationPipeline CreateSinkholePipeline(
            BiomeType biome, PointOfInterest poi, int wx, int wy, int wz)
        {
            int surfaceTier = GetTierForCoords(wx, wy);
            if (wz == 0)
            {
                // The mouth is its own biome's wilderness, plus the hole.
                // W6.3a — the band reaches the mouth's base wilderness
                // too: W6.6's Sealed Library opens on the SLOPES, and a
                // bandless base would populate its mouth chunk with
                // foothill fauna.
                var mouth = CreateSurfaceWildernessFor(
                    biome, surfaceTier, StumpBands.BandAt(wx, wy));
                // Cold-eye H10: the biome's wilderness carries
                // CaveEntranceBuilder, which fires on a 50% roll — so
                // half of all worlds gave a sinkhole mouth a SECOND,
                // random staircase into the same descent. A hole in the
                // world is the way down; it does not need a cave door
                // beside it.
                mouth.RemoveBuilders<CaveEntranceBuilder>();
                mouth.AddBuilder(new SinkholeMouthBuilder(this));
                return mouth;
            }

            // Cold-eye H9: the Floor is ONE level. Canon puts
            // "Z=3+ CATACOMBS / ROOTWAYS — below the floors, where
            // placed" — different content, not a second copy. Routing
            // every level below the descent through the archetype
            // branch gave a Drowned Sima a Drowned Sima under it,
            // forever, because the floor also gets a StairsDownBuilder.
            if (wz > 2)
                return CreateUndergroundPipeline(wz, null, ZoneTierPolicy.TierBelow(surfaceTier, wz));

            var archetype = SinkholeArchetypes.ForSite(poi);
            bool libraryFloor = wz == 2 && archetype == SinkholeArchetype.SealedLibrary;
            int floorTier = libraryFloor ? 3 : System.Math.Min(surfaceTier + 1, 8);
            var pipeline = new ZoneGenerationPipeline();
            var (wallBP, floorBP) = SolidEarthBuilder.GetMaterialsForDepth(wz);
            pipeline.AddBuilder(new SolidEarthBuilder(wallBP));
            pipeline.AddBuilder(new StrataBuilder(wz, wallBP, floorBP));
            pipeline.AddBuilder(new ConnectivityBuilder { FloorBlueprint = floorBP });
            pipeline.AddBuilder(new StairsUpBuilder(this));
            pipeline.AddBuilder(new StairsDownBuilder(this));
            pipeline.AddBuilder(new StairConnectorBuilder(floorBP));

            if (wz == 1)
            {
                pipeline.AddBuilder(new SinkholeDescentBuilder(this));
            }
            else
            {
                // W5.3 — the floor is a different place per sinkhole.
                // The archetype is a pure function of the hole's name
                // (R3), so it is fixed forever without a saved field.
                // A profile describes the authored floor, independently of
                // a story changing the place's displayed name.
                switch (archetype)
                {
                    case SinkholeArchetype.DrownedSima:
                        pipeline.AddBuilder(new DrownedSimaBuilder());
                        pipeline.AddBuilder(new SimaNestBuilder());
                        pipeline.AddBuilder(new PopulationBuilder(PopulationTable.StumpSima()));
                        break;
                    case SinkholeArchetype.StrandedSettlement:
                        pipeline.AddBuilder(new StrandedSettlementBuilder(this, poi.Profile));
                        break;
                    case SinkholeArchetype.SealedLibrary:
                        pipeline.AddBuilder(new SealedLibraryBuilder());
                        break;
                    case SinkholeArchetype.ChoirCathedral:
                        pipeline.AddBuilder(new ChoirCathedralBuilder());
                        break;
                }
            }

            pipeline.AddBuilder(new HazardTerrainBuilder(BiomeType.Cave, underground: true));
            pipeline.AddBuilder(new PopulationBuilder(libraryFloor
                ? PopulationTable.CaveTier3() : PopulationTable.UndergroundTier(wz, false, ZoneTierPolicy.TierBelow(surfaceTier, wz))));
            pipeline.AddBuilder(new ContainerBuilder(BiomeType.Cave, floorTier,
                ContainerPlacementService.ZoneKind.Underground));
            if (Diag.IsChannelEnabled("worldmap"))
                Diag.Record("worldmap", "SinkholeRouted", null, null,
                    new { sinkhole = poi.Name, x = wx, y = wy, z = wz,
                          level = wz == 1 ? "Descent" : "Floor", floorTier });
            return pipeline;
        }

        /// <summary>The plain wilderness pipeline for a biome, without
        /// any POI treatment — the base a sinkhole mouth builds its hole
        /// into.</summary>
        private ZoneGenerationPipeline CreateSurfaceWildernessFor(
            BiomeType biome, int tier, StumpBand band = StumpBand.None)
        {
            switch (biome)
            {
                case BiomeType.Desert:     return CreateDesertPipeline(tier);
                case BiomeType.Jungle:     return CreateJunglePipeline(tier);
                case BiomeType.Ruins:      return CreateRuinsPipeline(tier);
                case BiomeType.Spread:     return CreateSpreadPipeline(tier);
                case BiomeType.Sodden:     return CreateSoddenPipeline(tier);
                case BiomeType.Beating:    return CreateBeatingPipeline(tier);
                case BiomeType.Grovelands: return CreateGrovelandsPipeline(tier);
                case BiomeType.Overwrit:   return CreateOverwritPipeline(tier);
                case BiomeType.Stump:      return CreateStumpPipeline(tier, band);
                default:                   return CreateCavePipeline(tier);
            }
        }

        private ZoneGenerationPipeline CreateUndergroundPipeline(int depth, UndergroundLayoutPlan layout = null, int zoneTier = 0)
        {
            var (wallBP, floorBP) = SolidEarthBuilder.GetMaterialsForDepth(depth);

            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new SolidEarthBuilder(wallBP));
            layout?.RecordSelection();
            pipeline.AddBuilder(layout?.CreateGeometryBuilder() ?? new StrataBuilder(depth, wallBP, floorBP));
            pipeline.AddBuilder(new ConnectivityBuilder { FloorBlueprint = floorBP });
            pipeline.AddBuilder(new StairsUpBuilder(this));
            pipeline.AddBuilder(new StairsDownBuilder(this));
            // Ordinary columns only: authored chambers, sinkhole floors, lairs and
            // catacomb villages keep their own stairs.
            if (layout?.IsOrdinaryColumn == true) pipeline.AddBuilder(new CaveClimbOutStairsBuilder(WorldSeed));
            pipeline.AddBuilder(new StairConnectorBuilder(floorBP));
            if(layout?.IsOrdinaryColumn==true
                &&(layout.SurfaceBiome==BiomeType.Spread||layout.SurfaceBiome==BiomeType.Sodden||layout.SurfaceBiome==BiomeType.Beating)
                &&Factory.Blueprints.ContainsKey("StairsUp")&&Factory.Blueprints.ContainsKey("StairsDown"))
                pipeline.AddBuilder(new UndergroundRouteReservationBuilder());
            // BIOME-OVERHAUL G: underground landmarks by depth band
            // (galleries, the Curation's rest stop, reliquaries).
            // Tier formula mirrors ZoneManager.GetZoneTier's depth
            // band: depth/3 + 1, capped at 8.
            int undergroundTier = System.Math.Min(depth / 3 + 1, 8);
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Cave,
                undergroundTier, StampCatalog.Underground(depth,
                    layout?.SurfaceBiome ?? BiomeType.Cave, layout?.IsOrdinaryColumn ?? false)));
            pipeline.AddBuilder(new HazardTerrainBuilder(BiomeType.Cave, underground: true));
            // The uncommon gleaner pack keeps its count; one member carries
            // real medicine only in ordinary Spread limestone caves. Missing
            // optional content retains the complete original encounter.
            bool fieldMedicine = layout?.IsOrdinaryColumn == true && layout.SurfaceBiome == BiomeType.Spread
                && Factory.Blueprints.ContainsKey("MarlbackPatchbearer");
            pipeline.AddBuilder(new PopulationBuilder(PopulationTable.UndergroundTier(depth, fieldMedicine, zoneTier)));
            pipeline.AddBuilder(new ContainerBuilder(BiomeType.Cave, undergroundTier,
                ContainerPlacementService.ZoneKind.Underground));
            return pipeline;
        }

        private ZoneGenerationPipeline CreateDesertPipeline(int tier = 1)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new DesertBuilder());
            pipeline.AddBuilder(new ConnectivityBuilder());
            pipeline.AddBuilder(new CaveEntranceBuilder(this));
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Desert, tier));
            pipeline.AddBuilder(new HazardTerrainBuilder(BiomeType.Desert));
            pipeline.AddBuilder(new ContainerBuilder(BiomeType.Desert, tier,
                ContainerPlacementService.ZoneKind.Wilderness));
            pipeline.AddBuilder(new PopulationBuilder(PopulationTable.GetBiomeTable(BiomeType.Desert, tier)));
            pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            return pipeline;
        }

        private ZoneGenerationPipeline CreateJunglePipeline(int tier = 1)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new JungleBuilder());
            pipeline.AddBuilder(new ConnectivityBuilder());
            pipeline.AddBuilder(new CaveEntranceBuilder(this));
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Jungle, tier));
            pipeline.AddBuilder(new HazardTerrainBuilder(BiomeType.Jungle));
            pipeline.AddBuilder(new ContainerBuilder(BiomeType.Jungle, tier,
                ContainerPlacementService.ZoneKind.Wilderness));
            pipeline.AddBuilder(new PopulationBuilder(PopulationTable.GetBiomeTable(BiomeType.Jungle, tier)));
            pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            return pipeline;
        }

        private ZoneGenerationPipeline CreateRuinsPipeline(int tier = 1)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new RuinsBuilder());
            pipeline.AddBuilder(new ConnectivityBuilder());
            pipeline.AddBuilder(new CaveEntranceBuilder(this));
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Ruins, tier));
            pipeline.AddBuilder(new HazardTerrainBuilder(BiomeType.Ruins));
            pipeline.AddBuilder(new ContainerBuilder(BiomeType.Ruins, tier,
                ContainerPlacementService.ZoneKind.Wilderness));
            pipeline.AddBuilder(new PopulationBuilder(PopulationTable.GetBiomeTable(BiomeType.Ruins, tier)));
            pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            return pipeline;
        }

        // ════════════════════════════════════════════════════════
        // The Felling biomes — W0.6 placeholders
        // ════════════════════════════════════════════════════════
        //
        // Each borrows a shipped terrain generator, tuned toward the
        // canon description, so the authored map is WALKABLE today. The
        // formations that make each biome itself (a hedgerow lane, a
        // salt pan, a duckboard causeway, a grove colonnade, a bleed)
        // belong to the biome's own phase.

        /// <summary>
        /// The Spread — recovered river country, and the first biome with
        /// real FORMATIONS (W1): each chunk is a hedged field, crop strips,
        /// the old road, a flower meadow, gone-back scrub, or water-meadow,
        /// picked deterministically from the zone ID.
        ///
        /// <para>The base terrain is still open meadow-and-coppice; the
        /// formation runs on top of it at priority 2500 and decides what
        /// KIND of place this chunk is. That is the fix for the complaint
        /// that started the overhaul: every Spread chunk used to be the
        /// same clearing with the grass moved around.</para>
        /// </summary>
        private ZoneGenerationPipeline CreateSpreadPipeline(int tier = 1, bool composed = false)
        {
            if (composed) return CreateSurfacePipeline(BiomeType.Spread, tier, new SpreadCompositionBuilder(WorldSeed));
            var pipeline = CreateSurfacePipeline(BiomeType.Spread, tier,
                new JungleBuilder { SeedChance = 40, TreeChance = 0.04f });
            pipeline.AddBuilder(new SpreadFormationBuilder());
            return pipeline;
        }

        /// <summary>The Drowned Ledger's zone — "(17,5)" on the authored
        /// map. NOTE the routing: the Ledger is an authored Place, and
        /// every Place is installed as a Village POI (WorldGenerator.
        /// PlacePOIs), so this zone reaches CreateVillagePipeline's
        /// profile seam — NOT the Sodden biome case, which never runs
        /// for it. The three pre-Felling preserved are added there.</summary>
        public const string DrownedLedgerZoneID = "Overworld.17.5.0";

        /// <summary>The Sodden — the flood's country. Wetter and more
        /// choked than the Spread; W3 brings the mires and the
        /// Bog-Taken.</summary>
        private ZoneGenerationPipeline CreateSoddenPipeline(int tier = 1, bool composed = false)
        {
            if (composed) return CreateSurfacePipeline(BiomeType.Sodden, tier, new SoddenCompositionBuilder(WorldSeed));
            var pipeline = CreateSurfacePipeline(BiomeType.Sodden, tier,
                new JungleBuilder { SeedChance = 52, TreeChance = 0.14f });
            // W3.1 (Docs/FELLING-W3-PLAN.md): the anti-sameness machine
            // reaches the bog — mires, cuts, reeds, the causeway.
            pipeline.AddBuilder(new SoddenFormationBuilder());
            return pipeline;
        }

        /// <summary>The Beating — raw sun and salt. Open, exposed, and
        /// stony.</summary>
        /// <summary>The Last Counter has been pulled back twice; its
        /// abandoned predecessors stand further out, past where the
        /// guarantee now ends (Lore/Factions/04_SaccharineConcord.md:97).
        /// Authored zone ids, not procedural — time-depth is placed by
        /// hand.</summary>
        public const string AbandonedCounterZoneA = "Overworld.19.18.0";
        public const string AbandonedCounterZoneB = "Overworld.19.19.0";

        /// <summary>Somewhere in the deep wasteland a fire burns that no
        /// one tends. It appears on no map, in no POI list, and this
        /// constant's name is as much explanation as will ever exist
        /// (Lore/MYSTERY-LEDGER.md §4 — forbidden from answering:
        /// everything and everyone).</summary>
        public const string TenthFireZoneID = "Overworld.2.19.0";

        /// <summary>W4.5 — design gate 4: the doll in the wall. One
        /// authored wilderness Grovelands zone, never a POI, never a
        /// Bloom-front. WovenDollTests pins the scene the way the
        /// tenth fire's gate test pins the fire.</summary>
        public const string WovenDollZoneID = "Overworld.1.6.0";

        /// <summary>W4.7 close-out 🟡 — authored wilderness scenes whose
        /// cells opportunistic POIs must never claim. PlacePOIs rolls
        /// lairs and camps onto any cell far enough from the authored
        /// Places, and these zones have no Place to space them from:
        /// at seed 18 a POI took the doll's cell and design-gate-4 canon
        /// simply did not exist in that world. Future authored zones
        /// join this list.</summary>
        public static readonly string[] AuthoredWildernessZoneIDs =
            { TenthFireZoneID, WovenDollZoneID, ReferenceGladePlan.ZoneID };

        private ZoneGenerationPipeline CreateBeatingPipeline(int tier = 1, string zoneID = null, bool composed = false)
        {
            if (composed)
            {
                var terrain = new BeatingCompositionBuilder(WorldSeed);
                var composedPipeline = CreateSurfacePipeline(BiomeType.Beating, tier, terrain);
                composedPipeline.AddBuilder(new BeatingRuinFragmentsBuilder(this, terrain, zoneID));
                composedPipeline.AddBuilder(new BeatingPassageBuilder(this, terrain, zoneID));
                return composedPipeline;
            }
            var pipeline = CreateSurfacePipeline(BiomeType.Beating, tier,
                new DesertBuilder { WallThreshold = 0.88f, RockChance = 0.06f });
            // W2.1 (Docs/FELLING-W1-W2-PLAN.md §7.6): the anti-sameness
            // machine reaches the wasteland — pans, ruins, dunes, the
            // caravan road, barrens, brine.
            pipeline.AddBuilder(new BeatingFormationBuilder());
            // W2.6: the two ruins the Concord left behind.
            if (zoneID == AbandonedCounterZoneA || zoneID == AbandonedCounterZoneB)
            {
                // These sites have been abandoned by the Concord. Other
                // ambient ruins still belong here, but a staffed waystation
                // would contradict the place regardless of its random roll.
                pipeline.RemoveBuilders<LandmarkBuilder>();
                var abandonedAmbient = new List<StructureStamp>();
                foreach (var stamp in StampCatalog.For(BiomeType.Beating))
                    if (stamp.Name != "ConcordWaystation") abandonedAmbient.Add(stamp);
                pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Beating, tier, abandonedAmbient));
                pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Beating, tier,
                    new List<StructureStamp> { StampCatalog.AbandonedCounter() },
                    priority: 3790, maxStructures: 1));
            }
            return pipeline;
        }

        /// <summary>W2.8: the tenth fire's zone is built BARE on purpose.
        /// The first look pass placed the fire in a zone that had rolled
        /// a hermit's hut (a TENDED fire thirty cells from the untended
        /// one) and a sentried tomb — the mystery needs emptiness. So:
        /// the open pan formation forced, NO ambient stamps, no
        /// containers — crust, salt, distance, and one fire.</summary>
        private ZoneGenerationPipeline CreateTenthFirePipeline(int tier)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new DesertBuilder { WallThreshold = 0.88f, RockChance = 0.06f });
            pipeline.AddBuilder(new ConnectivityBuilder());
            pipeline.AddBuilder(new BeatingFormationBuilder
            { Override = Formation.SaltPan, OmitSaltVeins = true });
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Beating, tier,
                new List<StructureStamp> { StampCatalog.TenthFire() },
                priority: 3790, maxStructures: 1));
            pipeline.AddBuilder(new PopulationBuilder(
                PopulationTable.GetBiomeTable(BiomeType.Beating, tier)));
            return pipeline;
        }

        /// <summary>W4.5 — the doll's grove, built bare on the tenth
        /// fire's precedent (CreateTenthFirePipeline): terrain,
        /// connectivity, the grove formation forced, the doll stamp,
        /// and the biome's own creatures. NO ambient landmark stamps
        /// (a hermit's hut beside the scene is exactly what W2.8
        /// caught), no containers, no Bloom-front.</summary>
        private ZoneGenerationPipeline CreateWovenDollPipeline(int tier)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new JungleBuilder { SeedChance = 50, TreeChance = 0.16f });
            pipeline.AddBuilder(new ConnectivityBuilder());
            pipeline.AddBuilder(new GrovelandsFormationBuilder { Override = Formation.Grove });
            pipeline.AddBuilder(new LandmarkBuilder(BiomeType.Grovelands, tier,
                new List<StructureStamp> { StampCatalog.WovenDoll() },
                priority: 3790, maxStructures: 1));
            pipeline.AddBuilder(new PopulationBuilder(
                PopulationTable.GetBiomeTable(BiomeType.Grovelands, tier)) { HabitatFilter = StumpFaunaHabitat.Allows });
            return pipeline;
        }

        private GrovelandsAtlas groveAtlas;

        /// <summary>The Grovelands — Choir country. Dense growth with
        /// open cathedral floors between.</summary>
        private ZoneGenerationPipeline CreateGrovelandsPipeline(int tier = 1, bool composed = false, string zoneID = null)
        {
            if (!composed)
            {
                var legacy = CreateSurfacePipeline(BiomeType.Grovelands, tier,
                    new JungleBuilder { SeedChance = 50, TreeChance = 0.16f });
                legacy.AddBuilder(new GrovelandsFormationBuilder());
                return legacy;
            }
            var composition = new GrovelandsCompositionBuilder(WorldSeed, groveAtlas ??= new GrovelandsAtlas(WorldMap));
            // Defer the lookup until the terrain pass has made this seed's plan.
            var pipeline = FormationSelector.For(BiomeType.Grovelands,zoneID) switch
            {
                Formation.CompostingField => CreateSurfacePipeline(BiomeType.Grovelands,tier,composition,
                    preference:(name,cell)=>composition.Plan.Field.Preference(name,cell),
                    propSite:(name,attempt)=>composition.Plan.Field.PropSite(name,attempt)),
                Formation.Grove => CreateSurfacePipeline(BiomeType.Grovelands,tier,composition,
                    preference:(name,cell)=>composition.Plan.Spring.Preference(name,cell)),
                Formation.TendrilFen => CreateSurfacePipeline(BiomeType.Grovelands,tier,composition,
                    preference:(name,cell)=>composition.Plan.Fen.Preference(name,cell),
                    firstPatch:()=>composition.Plan.Fen.SignatureHazard),
                Formation.FruitingWall => CreateSurfacePipeline(BiomeType.Grovelands,tier,composition,
                    preference:(name,cell)=>composition.Plan.Wall.Preference(name,cell)),
                _ => CreateSurfacePipeline(BiomeType.Grovelands,tier,composition)
            };
            pipeline.AddBuilder(new GrovelandsFormationBuilder { Composition = composition });
            return pipeline;
        }

        /// <summary>
        /// The Overwrit — the scraped region. Near-empty ground with
        /// almost nothing on it, which is the horror: a region this old
        /// should be FULL. W7 adds the bleeds; the emptiness is already
        /// the point.
        /// </summary>
        private ZoneGenerationPipeline CreateOverwritPipeline(int tier = 1, string zoneID = null)
        {
            if (!OverwritCompositionPlan.IsWildernessZone(zoneID))
                return CreateSurfacePipeline(BiomeType.Overwrit, tier,
                    new DesertBuilder { WallThreshold = 0.97f, RockChance = 0.005f });
            var pipeline = new ZoneGenerationPipeline();
            var terrain=new OverwritCompositionBuilder(WorldSeed);
            pipeline.AddBuilder(terrain);
            pipeline.AddBuilder(new ConnectivityBuilder { FloorBlueprint = "OverwritGround" });
            // Existing underground entry remains at the rim. The Blank stays
            // flat; native ruins circulation remains outside this surface scope.
            if (OverwritCompositionPlan.IsRimZone(zoneID))
                pipeline.AddBuilder(new CaveEntranceBuilder(this) { PlacementFilter=(zone,cell)=>
                    terrain.Plan!=null&&terrain.Plan.IsRim(cell.X,cell.Y)
                    &&!terrain.Plan.IsApproach(cell.X,cell.Y)&&!zone.GenReservedCells.Contains((cell.X,cell.Y)) });
            return pipeline;
        }

        /// <summary>The Stump — the petrified tepui. Rock and
        /// fissure.</summary>
        private ZoneGenerationPipeline CreateStumpPipeline(
            int tier = 1, StumpBand band = StumpBand.None, bool composed = false, string zoneID = null)
        {
            if (composed)
            {
                var terrain = new StumpCompositionBuilder(WorldSeed);
                var composedPipeline = CreateSurfacePipeline(BiomeType.Stump, tier, terrain);
                composedPipeline.RemoveBuilders<LandmarkBuilder>();
                composedPipeline.AddBuilder(new LandmarkBuilder(BiomeType.Stump, tier,
                    StumpCompositionBuilder.CreateLandmarkCatalog()));
                composedPipeline.RemoveBuilders<PopulationBuilder>();
                composedPipeline.AddBuilder(new StumpHabitatPopulationBuilder(terrain,
                    PopulationTable.GetStumpTable(band, tier)));
                // Keep a new descent on the dry approach network, away
                // from the mining steps, foothill landings and water below the span.
                if(band is StumpBand.Foothills or StumpBand.Slopes)
                    foreach(var builder in composedPipeline.Builders)
                        if(builder is CaveEntranceBuilder cave)
                            cave.PlacementFilter=(zone,cell)=>terrain.Plan!=null &&
                                terrain.Plan.IsApproach(cell.X,cell.Y) &&
                                terrain.Plan.WoodApron?.Contains((cell.X,cell.Y))!=true &&
                                terrain.Plan.SprayApron?.Contains((cell.X,cell.Y))!=true;
                composedPipeline.AddBuilder(new StumpSummitPocketBuilder(this, terrain, zoneID));
                return composedPipeline;
            }
            // W6.2a — the W0 placeholder (CaveBuilder 50/0.44, "rock
            // and fissure") produced ~86% wall and zones that often
            // could not be crossed at all (probe: open=245 of 1794,
            // crossed=false). Canon's bands are WALKABLE country —
            // fungal forest over ridges, bromeliad scrub, spray pools —
            // so the base is open stone with outcrops, and the W6
            // formation family carves the identity into it.
            // Cold-eye 🔴 — the first cut passed only the thresholds
            // and inherited DesertBuilder's STOCK CONTENT: "Sand"
            // floor (the Beating's own ground material, blueprint-keyed
            // with no biome awareness) and a hard-coded cactus
            // scatter. The petrified god-tree read as a cactus desert
            // while GrainRidge's own examine text said "pink-grey
            // stone". Canon: "Pink-grey sandstone (the real tepui is
            // pink sandstone)" — so the mountain gets its own floor,
            // its own wall, and no cacti.
            var pipeline = CreateSurfacePipeline(BiomeType.Stump, tier,
                new DesertBuilder
                {
                    WallThreshold = 0.90f,
                    RockChance = 0.05f,
                    CactusChance = 0f,
                    SandBlueprint = "TepuiStone",
                    SandstoneWallBlueprint = "TepuiWall",
                });
            // W6.2 — the tepui's formation family (band-keyed inside
            // the builder; off-mountain Stump-biome cells no-op).
            pipeline.AddBuilder(new StumpFormationBuilder());
            // W6.3a — and its own fauna, by band. The shared surface
            // spine already added a PopulationBuilder carrying
            // GetBiomeTable(Stump, tier), which returned the CAVE
            // table: the god-tree's stump was populated by marlbacks.
            pipeline.RemoveBuilders<PopulationBuilder>();
            pipeline.AddBuilder(new PopulationBuilder(
                PopulationTable.GetStumpTable(band, tier)) { HabitatFilter = StumpFaunaHabitat.Allows });
            return pipeline;
        }

        /// <summary>
        /// The shared surface-wilderness spine: terrain, connectivity,
        /// a cave mouth, landmarks, hazards, containers, population,
        /// trade stock. Identical in shape to the four legacy biome
        /// pipelines — extracted so the six new ones cannot drift out of
        /// step with them by omission.
        /// </summary>
        private ZoneGenerationPipeline CreateSurfacePipeline(
            BiomeType biome, int tier, IZoneBuilder terrain, System.Func<string,Cell,int> preference=null,
            System.Func<string> firstPatch=null,
            System.Func<string,int,(int x,int y)?> propSite=null)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(terrain);
            pipeline.AddBuilder(new ConnectivityBuilder());
            var entrance=new CaveEntranceBuilder(this);
            if(terrain is SpreadCompositionBuilder croft)
                entrance.ResolveLanding=(zone,cell)=>croft.Plan?.Formation==Formation.Fallow &&
                    Exploration?.Find(zone.ZoneID) is { PlacementEligible:true } entry && SpreadFallowBuilder.Eligible(entry)
                        ? SpreadFallowBuilder.ResolveCroftLanding(zone,cell) : cell;
            if(preference!=null) entrance.PlacementFilter=(zone,cell)=>!zone.GenReservedCells.Contains((cell.X,cell.Y));
            // Cave mouths roll after the terrain. Mire pools are passable when
            // wading, so the normal solid check alone can submerge the stairs.
            else if (terrain is SoddenCompositionBuilder sodden)
            {
                entrance.PlacementFilter=(zone,cell)=>sodden.Plan?.Crossings==null && sodden.Plan?.PeatRim==null && sodden.Plan?.CopseWalk==null && sodden.Plan?.Formation is not (Formation.OpenMire or Formation.ReedMaze or Formation.PeatCuts)
                    || !zone.GenReservedCells.Contains((cell.X,cell.Y));
                // Leave the stair free of initial residents. This reservation
                // is generation-only and never affects travel or pursuit.
                entrance.OnPlaced=(zone,cell)=>
                {
                    if (sodden.Plan?.Crossings!=null || sodden.Plan?.PeatRim!=null || sodden.Plan?.CopseWalk!=null || sodden.Plan?.Formation is Formation.ReedMaze or Formation.PeatCuts)
                        zone.GenReservedCells.Add((cell.X,cell.Y));
                };
            }
            pipeline.AddBuilder(entrance);
            pipeline.AddBuilder(new LandmarkBuilder(biome, tier));
            pipeline.AddBuilder(new HazardTerrainBuilder(biome) { PlacementScore=preference, FirstPatch=firstPatch });
            pipeline.AddBuilder(new ContainerBuilder(biome, tier,
                ContainerPlacementService.ZoneKind.Wilderness) {
                    PlacementScore=terrain is GrovelandsCompositionBuilder wood ? wood.StoreSites(preference) : preference
                });
            var table = PopulationTable.GetBiomeTable(biome, tier);
            pipeline.AddBuilder(terrain is GrovelandsCompositionBuilder grove
                ? grove.CreatePopulation(table)
                : new PopulationBuilder(table)
                {
                    HabitatFilter = StumpFaunaHabitat.Allows,
                    RecordNativePlacement = terrain is SoddenCompositionBuilder ? MireFieldSites.RecordResident : null
                });
            pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            // The heavy things the drag verb exists for. Sparse by design —
            // see HaulablePropBuilder.
            pipeline.AddBuilder(new HaulablePropBuilder(biome) { SuggestedSite=propSite });
            return pipeline;
        }

        private ZoneGenerationPipeline CreateVillagePipeline(BiomeType biome, PointOfInterest poi, string zoneID)
        {
            var pipeline = new ZoneGenerationPipeline();
            if (biome == BiomeType.Grovelands && EarfoldPlan.Matches(zoneID, poi))
            {
                pipeline.AddBuilder(new EarfoldBuilder(WorldSeed));
                return pipeline;
            }
            if (zoneID == MorrowfastSceneRuntime.ZoneID && poi.Profile == "Morrowfast")
            {
                pipeline.AddBuilder(new MorrowfastBuilder());
                return pipeline;
            }
            bool isStartingTown = zoneID == VillagePopulationBuilder.StartingVillageZoneId;
            bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsWellmeetSite(poi);
            bool cinderhold=CinderholdCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsCinderholdSite(poi);
            bool sumphold=SumpholdCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsSumpholdSite(poi);
            bool drownedLedger=DrownedLedgerCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsDrownedLedgerSite(poi);
            bool marrowstye=MarrowstyeCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsMarrowstyeSite(poi);
            bool firstTent=FirstTentCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsFirstTentSite(poi);
            bool lastCounter=LastCounterCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsLastCounterSite(poi);
            bool gantry=GantryCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsGantrySite(poi);
            bool tine=TineCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsTineSite(poi);
            bool quillhold=QuillholdCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsQuillholdSite(poi);
            bool tally=TallyCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsTallySite(poi);
            bool civicQuartet=gantry||tine||quillhold||tally;
            bool composed=wellmeet||cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter||civicQuartet;
            var camp=wellmeet?new WellmeetCompositionBuilder(WorldSeed):null;
            var post=cinderhold?new CinderholdCompositionBuilder(WorldSeed):null;
            var yard=sumphold?new SumpholdCompositionBuilder(WorldSeed):null;
            var ledger=drownedLedger?new DrownedLedgerCompositionBuilder(WorldSeed):null;
            var intake=marrowstye?new MarrowstyeCompositionBuilder(WorldSeed):null;
            var first=firstTent?new FirstTentCompositionBuilder(WorldSeed):null;
            var last=lastCounter?new LastCounterCompositionBuilder(WorldSeed):null;
            var gantryBase=gantry?new GantryCompositionBuilder(WorldSeed):null;
            var tineBase=tine?new TineCompositionBuilder(WorldSeed):null;
            var quillholdBase=quillhold?new QuillholdCompositionBuilder(WorldSeed):null;
            var tallyBase=tally?new TallyCompositionBuilder(WorldSeed):null;
            var court=composed?null:SillCourtComposition.Create(this,zoneID);
            var ordinaryVillage=composed?null:new VillageBuilder(biome, poi, SettlementManager, largeTown: isStartingTown){Court=court};
            pipeline.AddBuilder(gantry?(IZoneBuilder)gantryBase:tine?tineBase:quillhold?quillholdBase:tally?tallyBase:firstTent?first:lastCounter?last:wellmeet?camp:cinderhold?post:sumphold?yard:drownedLedger?ledger:marrowstye?intake:ordinaryVillage);
            if(ordinaryVillage!=null)pipeline.AddBuilder(new VillageDoorPlacementBuilder(ordinaryVillage));

            // W2.6 (Docs/FELLING-W1-W2-PLAN.md §7.6, decision D5): the
            // first consumer of Place.Faction — until now all sixteen
            // named places generated as one identical village. Minimal
            // profile, not bespoke builders: Tent-Right places get the
            // guaranteed camp (tents + well + the cloth + a host to
            // speak the oath); the First Tent adds its monument; the
            // Last Counter gets the Concord post with the notice-board.
            // Priority 3860 mirrors the starting town's stamps — after
            // the river (3850), before population (4000).
            // W4.6 — the W2 R1 rule, fired: Cinderhold would have been
            // the THIRD name-keyed branch, so profiles promoted to DATA
            // (Place.Profile → PointOfInterest.Profile). The old
            // faction/name chain migrated case-for-case; PlaceProfileTests
            // and SoddenProfileTests re-pin unchanged behavior, and
            // PlaceProfileTests pins the table itself.
            var profileStamps = new List<StructureStamp>();
            switch (poi.Profile)
            {
                case "TentCamp":
                    if(wellmeet)pipeline.AddBuilder(new WellmeetProfileBuilder(camp));
                    else profileStamps.Add(StampCatalog.TentRightProfileCamp());
                    break;
                case "TentCampFirst":
                    if(firstTent)pipeline.AddBuilder(new FirstTentProfileBuilder(first));
                    else
                    {profileStamps.Add(StampCatalog.TentRightProfileCamp());profileStamps.Add(StampCatalog.FirstTentMonument());}
                    break;
                case "ConcordPost":
                    if(lastCounter)pipeline.AddBuilder(new LastCounterProfileBuilder(last));
                    else profileStamps.Add(StampCatalog.LastCounterPost());
                    break;
                // W3.2/W3.5: the Drowned Ledger — an expedition site,
                // not a market town (the three pre-Felling preserved
                // live here and nowhere else).
                case "ExcavationCamp":
                    if(drownedLedger)pipeline.AddBuilder(new DrownedLedgerProfileBuilder(ledger));
                    else profileStamps.Add(StampCatalog.ExcavationCamp());
                    break;
                // W3.6: Marrowstye — the body-courier's destination.
                case "Intake":
                    if(marrowstye)
                    {
                        pipeline.AddBuilder(new MarrowstyeProfileBuilder(intake));
                        pipeline.AddBuilder(new CurationReceivingBuilder(intake, Exploration?.Enabled==true && Exploration.Version>=11));
                    }
                    else profileStamps.Add(StampCatalog.CurationIntake());
                    break;
                case "Boatyard":
                    if(sumphold)pipeline.AddBuilder(new SumpholdProfileBuilder(yard));
                    else profileStamps.Add(StampCatalog.SumpholdBoatyard());
                    break;
                // W4.6: Cinderhold — the Concord's Grovelands post and
                // the pruning contract's home.
                case "PruningPost":
                    if(cinderhold)pipeline.AddBuilder(new CinderholdProfileBuilder(post));
                    else profileStamps.Add(StampCatalog.PruningPost());
                    break;
                case GantryCompositionPlan.ProfileID:
                    if(gantry)pipeline.AddBuilder(new GantryProfileBuilder(gantryBase));
                    break;
                case TineCompositionPlan.ProfileID:
                    if(tine)pipeline.AddBuilder(new TineProfileBuilder(tineBase));
                    break;
                case QuillholdCompositionPlan.ProfileID:
                    if(quillhold)pipeline.AddBuilder(new QuillholdProfileBuilder(quillholdBase));
                    break;
                case TallyCompositionPlan.ProfileID:
                    if(tally)pipeline.AddBuilder(new TallyProfileBuilder(tallyBase));
                    break;
                case null:
                case "":
                    break; // a plain village, by design
                default:
                    // A typo'd profile would otherwise generate a plain
                    // village in silence (close-out 🔵).
                    Debug.LogWarning($"[Worldgen] Unknown village profile " +
                        $"'{poi.Profile}' on {poi.Name} — generating plain.");
                    break;
            }
            if (profileStamps.Count > 0)
                pipeline.AddBuilder(new LandmarkBuilder(biome, 1, profileStamps,
                    priority: 3860, maxStructures: profileStamps.Count));
            // STARTING TOWN (Docs/STARTING-TOWN.md): five guaranteed
            // shop stamps at priority 3860 — AFTER the river (3850) so
            // water is on the map before footprint checks, before
            // population (4000) which now respects the claimed cells.
            if (isStartingTown)
            {
                pipeline.AddBuilder(new LandmarkBuilder(biome, 1,
                    StampCatalog.Town(), priority: 3860, maxStructures: 5){Court=court,TownVillage=ordinaryVillage});
            }
            pipeline.AddBuilder(new ConnectivityBuilder{FloorBlueprint=(wellmeet||firstTent)?"Sand":"Floor"});
            var entrance=new CaveEntranceBuilder(this);
            if(court!=null)entrance.PlacementFilter=(zone,cell)=>!court.Protects(zone,cell.X,cell.Y);
            if(composed)entrance.PlacementFilter=(zone,cell)=>!cell.IsInterior&&!zone.GenReservedCells.Contains((cell.X,cell.Y));
            if(drownedLedger)entrance.PlacementFilter=ledger.CanPlaceCaveEntrance;
            if(marrowstye)entrance.PlacementFilter=intake.CanPlaceCaveEntrance;
            if(firstTent)entrance.PlacementFilter=first.CanPlaceCaveEntrance;
            if(lastCounter)entrance.PlacementFilter=last.CanPlaceCaveEntrance;
            if(gantry)entrance.PlacementFilter=gantryBase.CanPlaceCaveEntrance;
            if(tine)entrance.PlacementFilter=tineBase.CanPlaceCaveEntrance;
            if(quillhold)entrance.PlacementFilter=quillholdBase.CanPlaceCaveEntrance;
            if(tally)entrance.PlacementFilter=tallyBase.CanPlaceCaveEntrance;
            pipeline.AddBuilder(entrance);
            // Narrow HTML-style water channel running west → east along the
            // BOTTOM of the village. halfWidth=2.0 gives a ~4-cell-tall
            // channel; crossCenterOffset=+8 places the centerline around
            // y=20 (zone midpoint 12.5 + 8), with the river occupying roughly
            // rows 17–23. skipBanks=true keeps cells outside the channel as
            // normal village ground. clearSolidEntities=true bulldozes any
            // walls / wells / ovens / fences in the river's path — the
            // river takes priority over village layout. Priority 3850
            // runs before VillagePopulationBuilder (4000) so NPCs don't
            // spawn in water (though they may still spawn on cells where
            // we just removed structures — acceptable collateral).
            if(!composed)pipeline.AddBuilder(new RiverChunkBuilder(
                halfWidthBase: 2.0f,
                skipBanks: true,
                direction: RiverFlowDirection.East,
                crossCenterOffset: 8,
                clearSolidEntities: true));
            if(wellmeet)pipeline.AddBuilder(new WellmeetArrivalReservationBuilder(camp));
            if(cinderhold)pipeline.AddBuilder(new CinderholdArrivalReservationBuilder(post));
            if(sumphold)pipeline.AddBuilder(new SumpholdArrivalReservationBuilder(yard));
            if(drownedLedger)pipeline.AddBuilder(new DrownedLedgerArrivalReservationBuilder(ledger));
            if(marrowstye)pipeline.AddBuilder(new MarrowstyeArrivalReservationBuilder(intake));
            if(firstTent)pipeline.AddBuilder(new FirstTentArrivalReservationBuilder(first));
            if(lastCounter)pipeline.AddBuilder(new LastCounterArrivalReservationBuilder(last));
            if(gantry)pipeline.AddBuilder(new GantryArrivalReservationBuilder(gantryBase));
            if(tine)pipeline.AddBuilder(new TineArrivalReservationBuilder(tineBase));
            if(quillhold)pipeline.AddBuilder(new QuillholdArrivalReservationBuilder(quillholdBase));
            if(tally)pipeline.AddBuilder(new TallyArrivalReservationBuilder(tallyBase));
            var population=new VillagePopulationBuilder(poi, SettlementManager){RespectInteriorReservations=true};
            if(gantry)population.PreferredServiceCell=(zone,blueprint)=>gantryBase.TryGetServiceCell(blueprint,out int x,out int y)?zone.GetCell(x,y):null;
            if(tine)population.PreferredServiceCell=(zone,blueprint)=>tineBase.TryGetServiceCell(blueprint,out int x,out int y)?zone.GetCell(x,y):null;
            if(quillhold)population.PreferredServiceCell=(zone,blueprint)=>quillholdBase.TryGetServiceCell(blueprint,out int x,out int y)?zone.GetCell(x,y):null;
            if(tally)population.PreferredServiceCell=(zone,blueprint)=>tallyBase.TryGetServiceCell(blueprint,out int x,out int y)?zone.GetCell(x,y):null;
            pipeline.AddBuilder(population);
            pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            var villageStores=new ContainerBuilder(BiomeType.Cave, 1, ContainerPlacementService.ZoneKind.Village);
            if(cinderhold) villageStores.PlacementScore=(kind,c)=>post.Plan?.DepotScore(kind,c)??0;
            pipeline.AddBuilder(villageStores);

            // Seed a House Drama into this village if any dramas are loaded.
            // Uses WorldSeed XOR'd with the zone string ID hash (matching ZoneManager's
            // own RNG seed formula) to deterministically assign a drama per village.
            var dramaIds = HouseDramaRuntime.GenerationIds(this);
            if (dramaIds.Count > 0)
            {
                int zoneSeed = WorldSeed ^ zoneID.GetHashCode();
                int pick = (zoneSeed & int.MaxValue) % dramaIds.Count;
                pipeline.AddBuilder(new HouseDramaZoneBuilder(dramaIds[pick]){RespectReservations=ordinaryVillage!=null||cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter||civicQuartet,CanOpenOrdinaryDoors=ordinaryVillage!=null});
            }

            if (sumphold)
            {
                var furnishings = new SumpholdFurnishingBuilder(this, yard);
                pipeline.AddBuilder(furnishings);
                if (SumpholdFurnishingBuilder.RetainsCargoSite(this, zoneID)) stagedSumphold = furnishings;
            }
            if(quillhold)pipeline.AddBuilder(new QuillholdCopyHallBuilder(this,quillholdBase));
            if(InstallationRegistry.For(poi.Name).Count>0)pipeline.AddBuilder(new InstallationPostBuilder(this,poi,zoneID));
            return pipeline;
        }

        private ZoneGenerationPipeline CreateLairPipeline(BiomeType biome, PointOfInterest poi)
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new LairBuilder(biome, poi));
            pipeline.AddBuilder(new ConnectivityBuilder());
            pipeline.AddBuilder(new LairPopulationBuilder(biome, poi));
            // Lairs previously got ZERO containers of any kind.
            pipeline.AddBuilder(new ContainerBuilder(biome, 2, ContainerPlacementService.ZoneKind.Lair));
            pipeline.AddBuilder(new TrapPlacementBuilder());
            return pipeline;
        }

        /// <summary>
        /// Pipeline for POIType.RiverChunk zones — the entire 80×25 grid
        /// is the river.ascii demo. No village buildings, no NPCs, no
        /// connectivity pass (every cell is water or bank, both passable).
        /// Just the faithful-port builder.
        /// </summary>
        private ZoneGenerationPipeline CreateRiverChunkPipeline()
        {
            var pipeline = new ZoneGenerationPipeline();
            pipeline.AddBuilder(new RiverChunkBuilder());
            return pipeline;
        }

        /// <summary>
        /// Get the population table for a given biome type and tier.
        /// </summary>
        public static PopulationTable GetPopulationForBiome(BiomeType biome, int tier = 1)
        {
            return PopulationTable.GetBiomeTable(biome, tier);
        }

        public void SetTurnProvider(System.Func<int> turnProvider)
        {
            _turnProvider = turnProvider;
            SettlementManager.SetCurrentTurnProvider(turnProvider);
        }

        public void ReplaceLoadedOverworldState(
            WorldMap worldMap,
            SettlementManager settlementManager,
            System.Func<int> turnProvider)
        {
            if (worldMap != null)
            {
                WorldMap = worldMap;
                groveAtlas = null;
            }

            if (settlementManager != null)
                SettlementManager = settlementManager;

            SettlementManager.SetPointOfInterestResolver(ResolvePointOfInterestForSettlement);
            SetTurnProvider(turnProvider);
        }

        protected override bool CommitGeneratedZone(Zone zone, string zoneID)
        {
            var sumphold = SumpholdCompositionPlan.IsSupportedZone(zoneID) ? stagedSumphold : null;
            if (sumphold != null) stagedSumphold = null;
            LegendaryLairEncounters.TryApplyGeneratedFinal(zone, this);
            bool lairAccepted=LairStacks.CommitGenerated(zone,this);
            bool soddenAccepted = false;
            if(stagedSodden.TryGetValue(zoneID,out var sodden))
            {
                stagedSodden.Remove(zoneID);
                soddenAccepted = sodden.Commit(zone);
                lairAccepted=soddenAccepted&&lairAccepted;
            }
            var staged=StagedWayhouse;
            if(staged?.PendingZone==zone)
            {
                StagedWayhouse=null;
                lairAccepted=staged.FinalizeGenerated(zone)&&lairAccepted;
            }
            bool accepted = SpreadExplorationPlan.FinalizeGenerated(this,zone,zoneID,lairAccepted);
            if (accepted)
            {
                if (soddenAccepted) SoddenRainGuidePart.TryInstall(zone, this);
                SecondExplorationSites.Install(this, zone);
                if (zoneID == KitchenBatchPart.KitchenZoneID)
                    WaysideShipmentSite.TryInstall(zone, this);
                ConnectedSpreadSatellite.AddSideParkingGuide(this, zone);
                if (soddenAccepted) SoddenWorksDrainage.TryInstall(zone, this);
                if (soddenAccepted) PeatWorksStillRecovery.TryInstall(zone, this);
                if (soddenAccepted) PeatWorksCutterSite.TryInstall(zone, this);
                CausewaySteamSeam.Install(this, zone);
                SillSettlingPocket.Install(this, zone);
                SillCourtComposition.PlaceWellResidents(this, zone);
                BrineRimStockPart.TryInstall(zone, this);
                SlipEastLighting.Install(this, zone);
                sumphold?.InstallCargo(zone);
                MireFieldSites.SealRoster(zone);
                if (AreaCompositionScope.IsGroveMouth(zoneID,WorldMap) && !LairStacks.HasSavedColumn(this,zoneID))
                    zone.FinishCairn();
                if (zoneID==MorrowfastSceneRuntime.ZoneID && WorldMap.GetPOI(MorrowfastSceneRuntime.WorldX,MorrowfastSceneRuntime.WorldY)?.Profile=="Morrowfast")
                    zone.FinishProducePorch(Factory);
                if (zone.PendingDepot!=null) zone.FinishDepot();
                if (zone.PendingCauseway!=null) zone.FinishCauseway();
                if (zone.PendingBogFace!=null) zone.FinishBogFace(Factory);
                if (zone.PendingCopse!=null) zone.FinishCopse(Factory);
                if (zone.PendingDunes!=null) zone.FinishDunes(Factory);
                if (zone.PendingWaystation!=null) zone.FinishWaystation(Factory);
                if (zone.PendingBarrens!=null) zone.FinishFirebreak(Factory);
                if (zone.PendingPortico!=null) zone.FinishPortico(Factory);
                if (zone.PendingSaltPan!=null) zone.FinishSaltPan();
                // Keep the original intent until the last bank and stair exist.
                var grove = zone.PendingFen ?? zone.PendingSpring ?? zone.PendingCompost;
                if (zone.PendingFen!=null) zone.FinishMossreach();
                if (zone.PendingWall!=null) zone.FinishSporewalk(this);
                if (zone.PendingSpring!=null) zone.FinishSpringwell();
                if (zone.PendingHeartwood!=null) zone.FinishHeartwood();
                if (zone.PendingRimBank!=null) zone.FinishRimBank(this);
                if (zone.PendingSkycup!=null) zone.FinishSkycup(Factory);
                if (zone.PendingSprayfall!=null) zone.FinishSprayfall(Factory);
                if (zone.PendingWillowbank!=null) zone.FinishWillowbank(Factory);
                if (zone.PendingStubble!=null) zone.FinishStubble();
                if (zone.PendingBellflower!=null) zone.FinishBellflower();
                if (zone.PendingWaypost!=null) zone.FinishWaypost(Factory);
                if (zone.PendingHeadgate!=null) zone.FinishHeadgate(Factory);
                if (zone.PendingGleanbank!=null) zone.FinishGleanbank(Factory);
                if (zone.PendingCompost!=null) zone.FinishLoamyard();
                if (zone.PendingLens!=null) zone.FinishStrandline(Factory);
                zone.FinishThornstep(this);
                zone.FinishLarkspur(this);
                zone.FinishRillway(this);
                zone.FinishBridleway(this);
                if (grove != null && !LairStacks.HasSavedColumn(this, zoneID))
                    GrovelandsLandmarks.Finish(zone, grove);
                if (zone.PendingOasis!=null) zone.FinishOasis(this);
            }
            return accepted;
        }
        protected override bool CanUnloadZone(string zoneID) =>
            !(CachedZones.TryGetValue(zoneID,out var raised) && raised.UpperLayout!=null)
            && !LairStacks.RetainOnUnload(this, zoneID)
            && zoneID != CartHarnessPart.Site
            && !GleanersDistrict.Retain(zoneID)
            && !CinderholdCompositionPlan.IsSupportedZone(zoneID)
            && !SoddenDistrict.Retain(zoneID)
            && !RetainMorrowfast(zoneID)
            && !(zoneID == EarfoldPlan.ZoneID && EarfoldPlan.Present(WorldMap))
            && Wayhouse?.Retain(this,zoneID)!=true && Exploration?.Retain(this,zoneID)!=true
            && !CurationIntakePart.Retain(this,zoneID) && !RepairCultivationSite.Retain(this,zoneID)
            && !BiomeCropPlacement.Retain(this,zoneID) && !SecondExplorationSites.Retain(this,zoneID)
            && !InstallationMarkerPart.Retain(this,zoneID) && !CausewaySteamSeam.Retain(this,zoneID)
            && !FruitingBoughPart.Retain(this,zoneID)
            && !BeatingWildGround.Retain(this,zoneID)
            && !(CachedZones.TryGetValue(zoneID, out var fishingZone) && FishPond.RetainsStock(fishingZone, WorldClock.CurrentTick))
            && !(zoneID == WorldMap.StartingZoneID && CachedZones.TryGetValue(zoneID,out var reach)
                 && reach.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>().Count > 0)
            && !SillSettlingPocket.Retain(this,zoneID) && !CropRain.Retain(this,zoneID)
            && !(zoneID == BrineRimStockPart.Site && CachedZones.TryGetValue(zoneID, out var brineRim)
                 && brineRim.GetReadOnlyEntitiesWithPart<BrineRimStockPart>().Count > 0)
            && !(zoneID == SlipEastLighting.ZoneId && CachedZones.TryGetValue(zoneID, out var slip)
                 && slip.GetReadOnlyEntitiesWithPart<PlaceConditionLightPart>().Count > 0)
            && !SumpholdFurnishingBuilder.RetainsCargoSite(this,zoneID);

        private bool RetainMorrowfast(string zoneID) => zoneID == MorrowfastSceneRuntime.ZoneID
            && WorldMap.GetPOI(MorrowfastSceneRuntime.WorldX, MorrowfastSceneRuntime.WorldY)?.Profile == "Morrowfast"
            && CachedZones.TryGetValue(zoneID, out var zone) && MorrowfastSceneRuntime.GetState(zone)?.Revision == 1;

        protected override void OnZoneAttached(Zone zone)
        {
            AreaCompositionScope.Attach(zone, WorldMap);
            ReferenceGladePlan.Attach(zone, WorldMap,
                zone.ZoneID==ReferenceGladePlan.ZoneID&&ReferenceGladeBuilder.SupportsContent(Factory));
            bool firstVisit = WorldLocationContext.For(zone) != this;
            WorldLocationContext.Attach(zone, this);
            if (firstVisit)
            {
                FruitingBoughPart.Bind(this,zone);
                RiverClayShelfPart.Bind(this,zone);
                PeatCapPart.Bind(this,zone);
                ReedNurseryPart.Bind(this,zone);
                PeatShelfPart.Bind(this,zone);
                FirmMirePart.Bind(this,zone);
                RainShootPart.Bind(this,zone);
                ScouredCampPart.Bind(this,zone);
            }
            RestoredPlaceRestPart.BindGantry(zone);
        }

        protected override void OnZoneGenerated(Zone zone, string zoneID)
        {
            LocalPeople.Apply(zone, this);
            CivilianAidPart.BindSillResident(zone, this);
            SoddenDistrict.DescribeTownRoute(zone,this);
            if (!WorldMap.IsOverworldZoneID(zoneID))
                return;

            var (wx, wy, wz) = WorldMap.FromZoneID(zoneID);
            HelmwoodPassages.OnZoneGenerated(zone, this);


            if (wz > 0)
            {
                // Underground: deeper = cooler blue tint
                float depth = Mathf.Min(wz * 0.03f, 0.15f);
                zone.AmbientTint = new Color(0.85f - depth, 0.9f - depth * 0.5f, 1f);
                zone.AmbientLevel = GetDepthAmbient(wz);
                // Close-out hypothesis H12 — the drowned sima shipped
                // at catacomb darkness with zero light sources: the one
                // floor archetype with no glow of its own was also the
                // one at the bottom of an OPEN HOLE. A real sima is a
                // light well — daylight falling down the shaft is why
                // anything grows at the bottom at all (it is the whole
                // premise of the Time-Locked Forest archetype). The
                // floor of a sinkhole stack sits under open sky, so it
                // reads brighter than sealed stone at the same depth.
                // Archetype-gated: the village floor's darkness is
                // AUTHORED (canon's reveal order — "the GLOW before the
                // people" needs the dark around the patch), and the
                // cathedral's vault likewise. Only the sima is canon's
                // light-well.
                var poiAbove = WorldMap.GetPOI(wx, wy);
                if (poiAbove != null && poiAbove.Type == POIType.Sinkhole && wz == 2
                    && SinkholeArchetypes.ForSite(poiAbove) == SinkholeArchetype.DrownedSima)
                    zone.AmbientLevel = ShaftLightAmbient;

                // Stillleaf Archive SA.1: the sealed vault receives its one
                // contested record on fresh generation. The surface hooks
                // below never run for underground zones, so it lives here.
                if (zoneID == SealedLibraryBuilder.ZoneID)
                    StillleafArchive.TryInstallVault(zone, Factory);

                // Mark all cells as interior. Extracted so a future zone-
                // hydration path (save/load) can call it too without
                // re-running the generator pipeline.
                MarkDungeonInterior(zone);
                return;
            }

            if (!WorldMap.InBounds(wx, wy))
                return;

            RegionalSituations.OnZoneGenerated(zone, this);

            if (zoneID == GleanersDistrict.SurfaceID && GleanersDistrict.TryInstall(zone, this))
            {
                if (GleanersReceivingSite.TryInstall(zone, this))
                    GleanersReceivingSite.TryInstallPorter(zone, this);
                GleanersReceivingSite.TryInstallLooseStorage(zone, this);
                GleanersBuyerSite.TryInstall(zone, Factory);
                DryBranchSite.TryInstall(zone, this);
            }

            if (zoneID == MorrowfastExpedition.FieldZoneId && WorldMap.GetPOI(wx, wy) == null
                && WorldMap.GetBiome(wx, wy) == BiomeType.Grovelands)
            {
                MorrowfastExpedition.TryInstall(zone, Factory);
                bool allotmentPlaced = RepairCultivationSite.TryInstall(zone, Factory);
                if (ShowerCollectionSite.TryInstall(zone, this)) SeasonalSeedSite.TryInstall(zone, this);
                if (allotmentPlaced) RainClaySeamSite.TryInstall(zone, this);
                EnsureAllotmentCourier(zone);
            }

            // Stillleaf Archive SA.2: the Recension Searcher works in
            // Quillhold's stacks; installed once, on fresh generation.
            if (zoneID == StillleafArchiveContent.QuillholdZoneId && AreaCompositionScope.IsQuillholdSite(WorldMap.GetPOI(wx, wy)))
                StillleafArchiveContent.TryInstallSearcher(zone, Factory);

            // Stillleaf Archive SA.3: the Curation Indexer and the keeper's file
            // at the Salt-Vault; installed once, on fresh generation.
            if (zoneID == StillleafSaltVault.ZoneId && WorldMap.GetPOI(wx, wy)?.Faction == "PaleCuration"
                && StillleafSaltVault.TryInstall(zone, Factory))
                SaltVaultArchiveApproach.TryApply(zone, this);

            if (zoneID == MultiCellPilotRuntime.ZoneID)
            {
                zone.AmbientTint = StumpBands.BaseTint;
                zone.AmbientLevel = Zone.DefaultAmbientLevel;
                return;
            }

            zone.AmbientTint = GetBiomeTint(WorldMap.GetBiome(wx, wy));
            zone.AmbientLevel = Zone.DefaultAmbientLevel;
            // W6.1 — on the tepui, altitude shifts the light: warm at
            // the base, cool and bright at the petrified canopy.
            zone.AmbientTint = StumpBands.TintFor(
                StumpBands.BandAt(wx, wy), zone.AmbientTint);
        }

        /// <summary>
        /// How dark it is down there, by depth (Felling W0.2).
        ///
        /// <para>W0 is plumbing: this returns the historical flat value
        /// so nothing changes on screen yet. The shape is here — and
        /// tested — because W5 (catacombs) replaces the body with the
        /// authored ladder from Docs/FELLING-WORLD-DESIGN.md §6
        /// (surface 0.40 → sinkhole floor 0.22 → catacomb 0.12 → dead
        /// zone 0.02), and that phase must not also be inventing where
        /// the number comes from.</para>
        ///
        /// <para>Two constraints W5 inherits: the introspection doc's
        /// quit-trigger warning (a room the player cannot navigate at
        /// all is a bad room, so the floor stays navigable and the
        /// *content* is what demands carried light), and the
        /// remembered-cell floor — <c>RememberedColor</c> is a flat 0.2
        /// gray applied unmodulated, so an ambient below it renders
        /// visible cells darker than remembered ones.</para>
        /// </summary>
        /// <summary>Ambient on a sinkhole FLOOR (z=2): the shaft is
        /// open to the sky, so daylight reaches the bottom — dimmer
        /// than the surface (0.40), brighter than sealed stone at the
        /// same depth (0.22).</summary>
        public const float ShaftLightAmbient = 0.34f;

        public static float GetDepthAmbient(int depth)
        {
            // The authored ladder (FELLING-WORLD-DESIGN.md §6). Light is
            // the underground's terrain: the shaft still catches day
            // from the mouth, the floor keeps just enough to move by,
            // and the catacombs make carried light the point. Nothing
            // reaches zero — a room you cannot navigate at all is a bad
            // room, so it is the CONTENT (plaque-reading, dead-zone
            // traversal) that demands a lamp, never the floor itself.
            if (depth <= 0) return Zone.DefaultAmbientLevel; // 0.40, the day
            if (depth == 1) return 0.28f;  // the descent, lit from above
            if (depth == 2) return 0.22f;  // the floor
            return 0.12f;                  // catacombs and below
        }

        /// <summary>
        /// Mark every cell in a dungeon (wz &gt; 0) zone as IsInterior=true.
        /// Mirrors Qud's <c>Zone.IsInside()</c> returning true for
        /// <c>Z &gt; 10</c>. We tag walls AND floors here — distinguishing
        /// cheaply without walking entity contents isn't worth the cost;
        /// any "is cell under a roof" consumer should still check
        /// <c>IsPassable</c> for walk-to purposes.
        /// </summary>
        private static void MarkDungeonInterior(Zone zone)
        {
            if (zone == null) return;
            for (int cx = 0; cx < Zone.Width; cx++)
            {
                for (int cy = 0; cy < Zone.Height; cy++)
                {
                    var cell = zone.GetCell(cx, cy);
                    if (cell != null) cell.IsInterior = true;
                }
            }
        }

        private static Color GetBiomeTint(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.Cave:    return new Color(0.85f, 0.9f, 1.0f);
                case BiomeType.Desert:  return new Color(1.0f, 0.93f, 0.8f);
                case BiomeType.Jungle:  return new Color(0.85f, 1.0f, 0.85f);
                case BiomeType.Ruins:   return new Color(0.9f, 0.85f, 0.95f);
                // Felling W0.6 — see Docs/FELLING-WORLD-DESIGN.md §6.
                case BiomeType.Spread:     return new Color(1.0f, 1.0f, 0.94f);
                case BiomeType.Sodden:     return new Color(0.82f, 0.86f, 0.80f);
                case BiomeType.Beating:    return new Color(1.0f, 0.98f, 0.88f);
                case BiomeType.Grovelands: return new Color(0.88f, 0.92f, 0.85f);
                // The Overwrit is grey on purpose: a scraped page.
                case BiomeType.Overwrit:   return new Color(0.9f, 0.9f, 0.9f);
                case BiomeType.Stump:      return StumpBands.BaseTint;
                default:                return Color.white;
            }
        }

        protected override void PrepareZoneForAccess(string zoneID)
        {
            Exploration?.ValidateAccess(this,zoneID);
            CausewaySteamSeam.PrepareForAccess(this, zoneID);
            if (zoneID == RepairCultivationSite.ZoneID && CachedZones.TryGetValue(zoneID, out var allotment))
                EnsureAllotmentCourier(allotment);
            if (zoneID == SlipEastLighting.ZoneId && CachedZones.TryGetValue(zoneID, out var slip))
                SlipEastLighting.Install(this, slip);
            // Lateral first entry still establishes the real surface endpoint.
            // A cached old cellar is returned verbatim without creating a parent.
            if (zoneID == GleanersCellarBuilder.ZoneID && !CachedZones.ContainsKey(zoneID)
                && GleanersDistrict.SupportsColumn(this))
                GetZone(GleanersDistrict.SurfaceID);
            if (zoneID == MultiCellPilotRuntime.ZoneID)
            {
                WorldMap.RehydrateMultiCellPilot();
                if (CachedZones.TryGetValue(zoneID, out var cachedPilot))
                    MultiCellPilotRuntime.UpgradeCachedZone(cachedPilot, Factory);
                return;
            }

            if (!WorldMap.IsOverworldZoneID(zoneID))
                return;

            var (wx, wy, wz) = WorldMap.FromZoneID(zoneID);

            // Close-out hypothesis H1 — the stack generates TOP-DOWN.
            // A sinkhole floor reached LATERALLY (walking underground
            // from the next chunk over) used to generate before its
            // own descent existed: StairsUpBuilder READS the connection
            // the level above registers, finds nothing, and the floor
            // is born with no way up — a soft-lock in a recoverable-
            // death RPG. Generating the level above first (recursively
            // to the mouth) guarantees every connection exists before
            // the level that consumes it builds. Sequential, not
            // reentrant: the recursive GetZone completes before this
            // zone generates; the cache makes repeat calls free.
            if (wz > 0 && wz <= 2 && WorldMap.InBounds(wx, wy)
                && !CachedZones.ContainsKey(zoneID))
            {
                var poiHere = WorldMap.GetPOI(wx, wy);
                if (poiHere != null && (poiHere.Type == POIType.Sinkhole || poiHere.Type == POIType.Root))
                    GetZone($"Overworld.{wx}.{wy}.{wz - 1}");
            }

            if (!WorldMap.InBounds(wx, wy) || wz != 0)
                return;

            var poi = WorldMap.GetPOI(wx, wy);
            // Authored scenery upgrades a previously cached legacy site without
            // regenerating unrelated saved occupants or changing the travel route.
            if (poi?.Type == POIType.FellingSite && zoneID == FellingSiteBuilder.ZoneID
                && CachedZones.TryGetValue(zoneID, out var cachedFelling))
                FellingSceneRuntime.UpgradeCachedZone(cachedFelling, Factory);
            if (poi == null || poi.Type != POIType.Village)
                return;

            SettlementManager.GetOrCreateSettlement(zoneID, poi);
            // Regenerating a silent settlement on a population tick would
            // resurrect residents and undo changes to the living wall.
            if (EarfoldPlan.Matches(zoneID, poi) && EarfoldPlan.Present(WorldMap))
                return;
            // Authored owners, finite stock and house state must survive visits.
            if (zoneID == MorrowfastSceneRuntime.ZoneID && poi.Profile == "Morrowfast")
            {
                if (CachedZones.TryGetValue(zoneID, out var morrowfast))
                    MorrowfastSceneRuntime.UpgradeCachedZone(morrowfast, Factory);
                return;
            }
            bool changed = SettlementManager.AdvanceSettlement(zoneID, GetCurrentTurn());
            if (changed && (ActiveZone == null || ActiveZone.ZoneID != zoneID))
                UnloadZone(zoneID);
        }

        private void EnsureAllotmentCourier(Zone allotment)
        {
            if (CachedZones.TryGetValue(MorrowfastSceneRuntime.ZoneID, out var town))
                WestBankProduceCourierPart.EnsureFieldCourier(allotment, town, Factory);
        }

        private PointOfInterest ResolvePointOfInterestForSettlement(string settlementId)
        {
            if (!WorldMap.IsOverworldZoneID(settlementId))
                return null;

            var (x, y, z) = WorldMap.FromZoneID(settlementId);
            if (z != 0 || !WorldMap.InBounds(x, y))
                return null;

            return WorldMap.GetPOI(x, y);
        }

        private int GetCurrentTurn()
        {
            return _turnProvider != null ? _turnProvider() : 0;
        }
    }
}
