from pathlib import Path

def edit(path,old,new):
 p=Path(path);s=p.read_text();assert old in s,(path,old[:90]);p.write_text(s.replace(old,new))
root='Assets/Scripts/'
scope=root+'Gameplay/World/Generation/AreaCompositionScope.cs'
edit(scope,'||CathedralCompositionPlan.IsSupportedZone(id)||StillleafCompositionPlan.IsSupportedZone(id);','||CathedralCompositionPlan.IsSupportedZone(id)||StillleafCompositionPlan.IsSupportedZone(id)\n            ||OlderdeepCompositionPlan.IsSupportedZone(id)||WellmeetCompositionPlan.IsSupportedZone(id);')
edit(scope,'        /// <summary>Standalone native graphs','        internal static bool IsOlderdeepSite(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Sinkhole&&poi.Profile==SinkholeSites.FoundingVillageProfile\n                &&SinkholeArchetypes.ForSite(poi)==SinkholeArchetype.StrandedSettlement;\n        internal static bool IsWellmeetSite(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Village&&poi.Profile=="TentCamp";\n        /// <summary>Standalone native graphs')
edit(scope,'            if(CathedralCompositionPlan.IsSupportedZone(zone.ZoneID))','            if(OlderdeepCompositionPlan.IsSupportedZone(zone.ZoneID))return IsOlderdeepSite(poi);\n            if(WellmeetCompositionPlan.IsSupportedZone(zone.ZoneID))return IsWellmeetSite(poi);\n            if(CathedralCompositionPlan.IsSupportedZone(zone.ZoneID))')
manager=root+'Gameplay/World/Map/OverworldZoneManager.cs'
edit(manager,'                return CreateSinkholePipeline(biome, poi, wx, wy, wz);','                if(OlderdeepCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsOlderdeepSite(poi))\n                    return CreateOlderdeepPipeline(biome,wx,wy,wz);\n                return CreateSinkholePipeline(biome, poi, wx, wy, wz);')
edit(manager,'        private ZoneGenerationPipeline CreateSinkholePipeline(','''        // The native FoundingVillage stamp remains the sole author of the body,
        // plume and attendants. This finite base supplies approaches and landings.
        private ZoneGenerationPipeline CreateOlderdeepPipeline(BiomeType biome,int wx,int wy,int depth)
        {
            int tier=GetTierForCoords(wx,wy);
            var pipeline=new ZoneGenerationPipeline();
            pipeline.AddBuilder(new OlderdeepCompositionBuilder(WorldSeed));
            string floor=depth==0?"Grass":"SandstoneFloor";
            pipeline.AddBuilder(new ConnectivityBuilder{FloorBlueprint=floor});
            if(depth==0)pipeline.AddBuilder(new SinkholeMouthBuilder(this));
            else
            {
                pipeline.AddBuilder(new StairsUpBuilder(this));
                pipeline.AddBuilder(new StairsDownBuilder(this));
                pipeline.AddBuilder(new StairConnectorBuilder(floor));
                if(depth==2)pipeline.AddBuilder(new FoundingVillageBuilder());
            }
            pipeline.AddBuilder(new OlderdeepArrivalReservationBuilder());
            pipeline.AddBuilder(new HazardTerrainBuilder(depth==0?biome:BiomeType.Cave,underground:depth>0));
            pipeline.AddBuilder(new PopulationBuilder(depth==0?PopulationTable.GetBiomeTable(biome,tier):PopulationTable.UndergroundTier(depth))
                {HabitatFilter=StumpFaunaHabitat.Allows});
            pipeline.AddBuilder(new ContainerBuilder(depth==0?biome:BiomeType.Cave,depth==0?tier:System.Math.Min(tier+1,8),
                depth==0?ContainerPlacementService.ZoneKind.Wilderness:ContainerPlacementService.ZoneKind.Underground));
            if(depth==0)pipeline.AddBuilder(new TradeStockBuilder(SettlementManager));
            return pipeline;
        }

        private ZoneGenerationPipeline CreateSinkholePipeline(''')
edit(manager,'            pipeline.AddBuilder(new VillageBuilder(biome, poi, SettlementManager, largeTown: isStartingTown));','''            bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsWellmeetSite(poi);
            var camp=wellmeet?new WellmeetCompositionBuilder(WorldSeed):null;
            pipeline.AddBuilder(wellmeet?(IZoneBuilder)camp:new VillageBuilder(biome, poi, SettlementManager, largeTown: isStartingTown));''')
edit(manager,'                    profileStamps.Add(StampCatalog.TentRightProfileCamp());\n                    break;','                    if(wellmeet)pipeline.AddBuilder(new WellmeetProfileBuilder(camp));\n                    else profileStamps.Add(StampCatalog.TentRightProfileCamp());\n                    break;')
# Restrict replacement to village section only.
p=Path(manager);s=p.read_text();a=s.index('        private ZoneGenerationPipeline CreateVillagePipeline');b=s.index('        private ZoneGenerationPipeline CreateLairPipeline',a);v=s[a:b]
v=v.replace('            pipeline.AddBuilder(new ConnectivityBuilder());\n            pipeline.AddBuilder(new CaveEntranceBuilder(this));','''            pipeline.AddBuilder(new ConnectivityBuilder{FloorBlueprint=wellmeet?"Sand":"Floor"});
            var entrance=new CaveEntranceBuilder(this);
            if(wellmeet)entrance.PlacementFilter=(zone,cell)=>!cell.IsInterior&&!zone.GenReservedCells.Contains((cell.X,cell.Y));
            pipeline.AddBuilder(entrance);''')
v=v.replace('            pipeline.AddBuilder(new RiverChunkBuilder(','            if(!wellmeet)pipeline.AddBuilder(new RiverChunkBuilder(')
v=v.replace('            pipeline.AddBuilder(new VillagePopulationBuilder(poi, SettlementManager));','            pipeline.AddBuilder(new VillagePopulationBuilder(poi, SettlementManager){RespectInteriorReservations=wellmeet});')
s=s[:a]+v+s[b:];p.write_text(s)
pop=root+'Gameplay/World/Generation/Builders/VillagePopulationBuilder.cs'
p=Path(pop);s=p.read_text();needle='        private List<(int x, int y)> GatherInteriorCells(Zone zone)';idx=s.index(needle)
s=s[:idx]+s[idx:].replace('                if (!cell.IsPassable()) return;','                if (!cell.IsPassable() || (RespectInteriorReservations && zone.GenReservedCells.Contains((x,y)))) return;',1)
# Public flag adjacent to class header.
i=s.index('        public override') if '        public override' in s else -1
needle='        public int Priority'
if needle not in s:
 print(s[:1000]);raise RuntimeError('inspect population header')
s=s.replace(needle,'        /// <summary>Opt-in for semantic camps whose reserved indoor routes must remain free. Ordinary villages retain their existing placement.</summary>\n        public bool RespectInteriorReservations { get; set; }\n\n'+needle,1);p.write_text(s)
for n in ['Well','Oven','Lantern']:
 edit(root+'Gameplay/Settlements/'+n+'SitePart.cs','        private RepairStage _lastAppliedStage = RepairStage.Fouled;','        private RepairStage _lastAppliedStage = RepairStage.Fouled;\n        /// <summary>Last native stage applied to this owner. Presentation can read it without consulting another active world.</summary>\n        public RepairStage VisualStage => _lastAppliedStage;')
# Now-obsolete exclusions move to still-unsupported controls with actual catalog support where needed.
edit('Assets/Tests/EditMode/VoxelWorldIntegrationTests.cs','[TestCase("Overworld.4.6.0")]','[TestCase("Overworld.4.6.3")]')
edit('Assets/Tests/EditMode/Presentation/Rendering/SanctumRenderingTests.cs','[TestCase("Overworld.4.6.2")]','[TestCase("Overworld.4.6.3")]')
# 4.6.0 remains a ring-supported address and is now voxel: nonvoxel equipment counter uses existing ring surface4.6? choose library catalog explicit zone.
edit('Assets/Tests/EditMode/Presentation/Rendering/SpawnRing3DIntegrationTests.cs','[TestCase("Overworld.4.6.0",false)]','[TestCase("Overworld.4.6.0",true)]')
edit('Assets/Tests/EditMode/Presentation/Rendering/SpawnRing3DIntegrationTests.cs','Ginmere now uses voxel art; Olderdeep retains the unchanged non-voxel equipment control.','Composed Ginmere and Olderdeep retain the shared native equipment contract.')
# Correct orientation against documented projection: rowzero=north=+Z.
edit('Assets/Tests/EditMode/Presentation/Rendering/FoundingCampRenderingAdversarialTests.cs','[TestCase(0,-1,0)] [TestCase(0,1,2)]','[TestCase(0,-1,2)] [TestCase(0,1,0)]')
