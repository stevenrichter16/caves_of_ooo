from pathlib import Path
r=Path('/Users/steven/caves-of-ooo')
def edit(rel,old,new):
 p=r/rel;s=p.read_text();assert old in s,(rel,old);p.write_text(s.replace(old,new))
g='Assets/Scripts/Gameplay/World/';f='Assets/Scripts/Presentation/Rendering/'
areas=['Gantry','Tine','Quillhold','Tally'];vars=['gantry','tine','quillhold','tally'];profiles=['CrossroadsExchange','LakesideVillage','PrimaryArchive','CentralExchange']
p=g+'Generation/AreaCompositionScope.cs'
edit(p,'||FirstTentCompositionPlan.IsSupportedZone(id)||LastCounterCompositionPlan.IsSupportedZone(id);','||FirstTentCompositionPlan.IsSupportedZone(id)||LastCounterCompositionPlan.IsSupportedZone(id)\n            '+''.join('||'+a+'CompositionPlan.IsSupportedZone(id)' for a in areas)+';')
edit(p,'        /// <summary>Standalone native graphs',''.join('        internal static bool Is'+a+'Site(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Village&&poi.Profile=='+a+'CompositionPlan.ProfileID;\n' for a in areas)+'        /// <summary>Standalone native graphs')
edit(p,'            if(FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID))',''.join('            if('+a+'CompositionPlan.IsSupportedZone(zone.ZoneID))return Is'+a+'Site(poi);\n' for a in areas)+'            if(FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID))')
p=g+'Map/WorldMapAuthoring.cs'
for a,profile in zip(areas,profiles):
 s=(r/p).read_text();line=next(x for x in s.splitlines() if 'new Place(' in x and '"'+a+'"' in x)
 assert 'profile:' not in line,line
 i=line.rfind(')');edit(p,line,line[:i]+', profile: "'+profile+'"'+line[i:])
p=g+'Map/OverworldZoneManager.cs'
edit(p,'            bool composed=wellmeet||cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter;',''.join('            bool '+v+'='+a+'CompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.Is'+a+'Site(poi);\n' for a,v in zip(areas,vars))+'            bool civicQuartet=gantry||tine||quillhold||tally;\n            bool composed=wellmeet||cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter||civicQuartet;')
edit(p,'            pipeline.AddBuilder(firstTent?(IZoneBuilder)first:', ''.join('            var '+v+'Base='+v+'?new '+a+'CompositionBuilder(WorldSeed):null;\n' for a,v in zip(areas,vars))+'            pipeline.AddBuilder(gantry?(IZoneBuilder)gantryBase:tine?tineBase:quillhold?quillholdBase:tally?tallyBase:firstTent?first:')
edit(p,'                case null:\n                case "":', ''.join('                case '+a+'CompositionPlan.ProfileID:\n                    if('+v+')pipeline.AddBuilder(new '+a+'ProfileBuilder('+v+'Base));\n                    break;\n' for a,v in zip(areas,vars))+'                case null:\n                case "":')
edit(p,'            pipeline.AddBuilder(entrance);\n            // Narrow HTML',''.join('            if('+v+')entrance.PlacementFilter='+v+'Base.CanPlaceCaveEntrance;\n' for v in vars)+'            pipeline.AddBuilder(entrance);\n            // Narrow HTML')
edit(p,'            pipeline.AddBuilder(new VillagePopulationBuilder(poi, SettlementManager){RespectInteriorReservations=composed});',''.join('            if('+v+')pipeline.AddBuilder(new '+a+'ArrivalReservationBuilder('+v+'Base));\n' for a,v in zip(areas,vars))+'''            var population=new VillagePopulationBuilder(poi, SettlementManager){RespectInteriorReservations=composed};
'''+''.join('            if('+v+')population.PreferredServiceCell=(zone,blueprint)=>'+v+'Base.TryGetServiceCell(blueprint,out int x,out int y)?zone.GetCell(x,y):null;\n' for v in vars)+'            pipeline.AddBuilder(population);')
edit(p,'RespectReservations=cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter','RespectReservations=cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter||civicQuartet')
# Exact finite support plus explicit build-visible lookup; do not mutate catalog source JSON.
for file,arg in [('SpawnRing3DCatalog.cs','zoneId'),('SpawnRing3DPresenter.cs','id'),('VoxelWorldPresentation.cs','zoneId')]:
 p=f+file;s=(r/p).read_text();needle=' || LastCounterCompositionPlan.IsSupportedZone('+arg+')';assert needle in s
 s=s.replace(needle,needle+''.join(' || '+a+'CompositionPlan.IsSupportedZone('+arg+')' for a in areas));(r/p).write_text(s)
for file,member in [('SpawnRing3DCatalog.cs','Spec'),('SpawnRing3DLibrary.cs','Prefab')]:
 old='LastCounterVoxelKitLibrary.Load()?.Find(modelId)?.'+member+';';new=old[:-1]+''.join(' ?? '+a+'VoxelKitLibrary.Load()?.Find(modelId)?.'+member for a in areas)+';';edit(f+file,old,new)
edit(f+'SpawnRing3DGroundPatches.cs','||FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID)||LastCounterCompositionPlan.IsSupportedZone(zone.ZoneID))return null;','||FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID)||LastCounterCompositionPlan.IsSupportedZone(zone.ZoneID)\n                '+''.join('||'+a+'CompositionPlan.IsSupportedZone(zone.ZoneID)' for a in areas)+')return null;')
p=f+'SpawnRing3DRecipes.cs'
edit(p,'                bool workingTown=cinderhold||sumphold||witnessIntake||thresholdCamp;',r'''                bool gantry=GantryCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool tine=TineCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool quillhold=QuillholdCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool tally=TallyCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool civicQuartet=gantry||tine||quillhold||tally;
                if(civicQuartet)
                {
                    int kit=gantry?0:tine?1:quillhold?2:3;
                    string family=gantry?GantryVoxelKitLibrary.Family(entity.BlueprintName):tine?TineVoxelKitLibrary.Family(entity.BlueprintName):quillhold?QuillholdVoxelKitLibrary.Family(entity.BlueprintName):TallyVoxelKitLibrary.Family(entity.BlueprintName);
                    // The registrar has one native body wherever they travel.
                    if(family==null&&entity.BlueprintName=="GantryRegistrar"){kit=0;family="registrar";}
                    if(family!=null)
                    {
                        bool actor=entity.HasTag("Creature");
                        if(actor&&!MatchesNativeActorGlyph(entity.BlueprintName,render.RenderString))return Refused(entity,"reskinned-native-actor");
                        bool moving=actor||entity.GetPart<PhysicsPart>()?.Takeable==true;
                        int v=Variant(moving?null:zone.ZoneID,entity.BlueprintName,entity.ID,moving?0:cell.X,moving?0:cell.Y,4);
                        string id=kit==0?GantryVoxelKitLibrary.ModelId(family,v):kit==1?TineVoxelKitLibrary.ModelId(family,v):kit==2?QuillholdVoxelKitLibrary.ModelId(family,v):TallyVoxelKitLibrary.ModelId(family,v);
                        int turn=0;
                        if(gantry&&family=="wall")
                        {int n=NativeWallNeighbors(zone,cell,"GantryTimberWall");turn=(n&5)!=0&&(n&10)==0?1:0;}
                        return new SpawnRing3DRecipe(entity,id,null,Village3DProjection.CellCentre(cell.X,cell.Y),moving,!moving,quarterTurns:turn);
                    }
                    if(tine&&entity.BlueprintName=="BoatFrame")
                        return new SpawnRing3DRecipe(entity,SumpholdVoxelKitLibrary.ModelId("boat",Variant(zone.ZoneID,entity.BlueprintName,entity.ID,cell.X,cell.Y,4)),null,Village3DProjection.CellCentre(cell.X,cell.Y),false,true);
                    if(gantry&&(entity.BlueprintName=="TentRightHost"||entity.BlueprintName=="GuestClothPole"))
                    {
                        bool actor=entity.HasTag("Creature");if(actor&&!MatchesNativeActorGlyph(entity.BlueprintName,render.RenderString))return Refused(entity,"reskinned-native-actor");
                        return new SpawnRing3DRecipe(entity,FirstTentVoxelKitLibrary.ModelId(actor?"host":"cloth",Variant(actor?null:zone.ZoneID,entity.BlueprintName,entity.ID,actor?0:cell.X,actor?0:cell.Y,4)),null,Village3DProjection.CellCentre(cell.X,cell.Y),actor,!actor);
                    }
                }
                bool workingTown=cinderhold||sumphold||witnessIntake||thresholdCamp||civicQuartet;''')
edit(p,'(caveArt||witnessIntake||thresholdCamp)&&entity.BlueprintName=="Bones"','(caveArt||witnessIntake||thresholdCamp||civicQuartet)&&entity.BlueprintName=="Bones"')
# Helper uses current adjacent owners, so native removal drives topology changes.
needle='        private static int TentNeighbors('
s=(r/p).read_text();assert needle in s
s=s.replace(needle,r'''        private static int NativeWallNeighbors(Zone zone,Cell cell,string blueprint)
        {
            int mask=0;
            var n=zone.GetCell(cell.X,cell.Y-1);if(n!=null)foreach(var e in n.Objects)if(e.BlueprintName==blueprint){mask|=1;break;}
            n=zone.GetCell(cell.X+1,cell.Y);if(n!=null)foreach(var e in n.Objects)if(e.BlueprintName==blueprint){mask|=2;break;}
            n=zone.GetCell(cell.X,cell.Y+1);if(n!=null)foreach(var e in n.Objects)if(e.BlueprintName==blueprint){mask|=4;break;}
            n=zone.GetCell(cell.X-1,cell.Y);if(n!=null)foreach(var e in n.Objects)if(e.BlueprintName==blueprint){mask|=8;break;}
            return mask;
        }

'''+needle);(r/p).write_text(s)
p=f+'VoxelWorldPresentation.cs'
edit(p,'            bool olderdeep=OlderdeepCompositionPlan.IsSupportedZone(zoneId);',r'''            bool civicQuartet=GantryCompositionPlan.IsSupportedZone(zoneId)||TineCompositionPlan.IsSupportedZone(zoneId)||QuillholdCompositionPlan.IsSupportedZone(zoneId)||TallyCompositionPlan.IsSupportedZone(zoneId);
            if(civicQuartet)
            {
                var gantry=GantryVoxelKitLibrary.Load();var tine=TineVoxelKitLibrary.Load();var quillhold=QuillholdVoxelKitLibrary.Load();var tally=TallyVoxelKitLibrary.Load();
                if(gantry==null||tine==null||quillhold==null||tally==null)throw new InvalidOperationException("Required civic quartet voxel kits missing.");
                gantry.Validate();tine.Validate();quillhold.Validate();tally.Validate();
                foreach(var e in gantry.Entries)generated.Add(e.Mesh);foreach(var e in tine.Entries)generated.Add(e.Mesh);
                foreach(var e in quillhold.Entries)generated.Add(e.Mesh);foreach(var e in tally.Entries)generated.Add(e.Mesh);
                var market=CinderholdVoxelKitLibrary.Load();var landscape=SpreadVoxelLibrary.Load();
                if(market==null||landscape==null)throw new InvalidOperationException("Required civic service and vegetation art missing.");
                market.Validate();landscape.Validate();foreach(var e in market.Entries)generated.Add(e.Mesh);foreach(var e in landscape.Entries)generated.Add(e.Mesh);
                if(GantryCompositionPlan.IsSupportedZone(zoneId))
                {var host=FirstTentVoxelKitLibrary.Load();if(host==null)throw new InvalidOperationException("Required guest-cloth art missing.");host.Validate();foreach(var e in host.Entries)generated.Add(e.Mesh);}
                if(TineCompositionPlan.IsSupportedZone(zoneId))
                {var frames=SumpholdVoxelKitLibrary.Load();if(frames==null)throw new InvalidOperationException("Required native boat-frame art missing.");frames.Validate();foreach(var e in frames.Entries)generated.Add(e.Mesh);}
            }
            bool olderdeep=OlderdeepCompositionPlan.IsSupportedZone(zoneId);''')
edit(p,'bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId)||cinderhold||sumphold||witnessIntake||thresholdCamp;','bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId)||cinderhold||sumphold||witnessIntake||thresholdCamp||civicQuartet;')
