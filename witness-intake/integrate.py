from pathlib import Path
r=Path('/Users/steven/caves-of-ooo')
def edit(path,pairs):
 p=r/path;s=p.read_text()
 for a,b in pairs:
  assert a in s,(path,a);s=s.replace(a,b)
 p.write_text(s)
g='Assets/Scripts/Gameplay/World/Generation/AreaCompositionScope.cs'
edit(g,[('||CinderholdCompositionPlan.IsSupportedZone(id)||SumpholdCompositionPlan.IsSupportedZone(id);','||CinderholdCompositionPlan.IsSupportedZone(id)||SumpholdCompositionPlan.IsSupportedZone(id)\n            ||DrownedLedgerCompositionPlan.IsSupportedZone(id)||MarrowstyeCompositionPlan.IsSupportedZone(id);'),('        /// <summary>Standalone native graphs','        internal static bool IsDrownedLedgerSite(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Village&&poi.Profile=="ExcavationCamp";\n        internal static bool IsMarrowstyeSite(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Village&&poi.Profile=="Intake";\n        /// <summary>Standalone native graphs'),('            if(SumpholdCompositionPlan.IsSupportedZone(zone.ZoneID))return IsSumpholdSite(poi);','            if(SumpholdCompositionPlan.IsSupportedZone(zone.ZoneID))return IsSumpholdSite(poi);\n            if(DrownedLedgerCompositionPlan.IsSupportedZone(zone.ZoneID))return IsDrownedLedgerSite(poi);\n            if(MarrowstyeCompositionPlan.IsSupportedZone(zone.ZoneID))return IsMarrowstyeSite(poi);')])
g='Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs'
edit(g,[('            bool composed=wellmeet||cinderhold||sumphold;','            bool drownedLedger=DrownedLedgerCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsDrownedLedgerSite(poi);\n            bool marrowstye=MarrowstyeCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsMarrowstyeSite(poi);\n            bool composed=wellmeet||cinderhold||sumphold||drownedLedger||marrowstye;'),('            pipeline.AddBuilder(wellmeet?(IZoneBuilder)camp:cinderhold?post:sumphold?yard:new VillageBuilder(biome, poi, SettlementManager, largeTown: isStartingTown));','            var ledger=drownedLedger?new DrownedLedgerCompositionBuilder(WorldSeed):null;\n            var intake=marrowstye?new MarrowstyeCompositionBuilder(WorldSeed):null;\n            pipeline.AddBuilder(wellmeet?(IZoneBuilder)camp:cinderhold?post:sumphold?yard:drownedLedger?ledger:marrowstye?intake:new VillageBuilder(biome, poi, SettlementManager, largeTown: isStartingTown));'),('                    profileStamps.Add(StampCatalog.ExcavationCamp());','                    if(drownedLedger)pipeline.AddBuilder(new DrownedLedgerProfileBuilder(ledger));\n                    else profileStamps.Add(StampCatalog.ExcavationCamp());'),('                    profileStamps.Add(StampCatalog.CurationIntake());','                    if(marrowstye)pipeline.AddBuilder(new MarrowstyeProfileBuilder(intake));\n                    else profileStamps.Add(StampCatalog.CurationIntake());'),('            if(sumphold)pipeline.AddBuilder(new SumpholdArrivalReservationBuilder(yard));','            if(sumphold)pipeline.AddBuilder(new SumpholdArrivalReservationBuilder(yard));\n            if(drownedLedger)pipeline.AddBuilder(new DrownedLedgerArrivalReservationBuilder(ledger));\n            if(marrowstye)pipeline.AddBuilder(new MarrowstyeArrivalReservationBuilder(intake));'),('RespectReservations=cinderhold||sumphold','RespectReservations=cinderhold||sumphold||drownedLedger||marrowstye')])
# Append narrow address support and resource lookup, preserving existing families.
for name,var in [('SpawnRing3DCatalog','zoneId'),('SpawnRing3DPresenter','id'),('VoxelWorldPresentation','zoneId')]:
 edit('Assets/Scripts/Presentation/Rendering/'+name+'.cs',[(f'|| SumpholdCompositionPlan.IsSupportedZone({var})',f'|| SumpholdCompositionPlan.IsSupportedZone({var}) || DrownedLedgerCompositionPlan.IsSupportedZone({var}) || MarrowstyeCompositionPlan.IsSupportedZone({var})')])
for name,field in [('SpawnRing3DCatalog','Spec'),('SpawnRing3DLibrary','Prefab')]:
 edit('Assets/Scripts/Presentation/Rendering/'+name+'.cs',[(f'?? SumpholdVoxelKitLibrary.Load()?.Find(modelId)?.{field};',f'?? SumpholdVoxelKitLibrary.Load()?.Find(modelId)?.{field} ?? DrownedLedgerVoxelKitLibrary.Load()?.Find(modelId)?.{field} ?? MarrowstyeVoxelKitLibrary.Load()?.Find(modelId)?.{field};')])
edit('Assets/Scripts/Presentation/Rendering/SpawnRing3DGroundPatches.cs',[('||SumpholdCompositionPlan.IsSupportedZone(zone.ZoneID))return null;','||SumpholdCompositionPlan.IsSupportedZone(zone.ZoneID)\n                ||DrownedLedgerCompositionPlan.IsSupportedZone(zone.ZoneID)||MarrowstyeCompositionPlan.IsSupportedZone(zone.ZoneID))return null;')])
edit('Assets/Scripts/Presentation/Rendering/VoxelWorldPresentation.cs',[
('            if(cinderhold||sumphold)\n','            bool witnessIntake=DrownedLedgerCompositionPlan.IsSupportedZone(zoneId)||MarrowstyeCompositionPlan.IsSupportedZone(zoneId);\n            if(witnessIntake)\n            {\n                var ledger=DrownedLedgerVoxelKitLibrary.Load();var intake=MarrowstyeVoxelKitLibrary.Load();\n                if(ledger==null||intake==null)throw new InvalidOperationException("Required witness/intake voxel kits missing.");\n                ledger.Validate();intake.Validate();\n                foreach(var entry in ledger.Entries)generated.Add(entry.Mesh);\n                foreach(var entry in intake.Entries)generated.Add(entry.Mesh);\n            }\n            if(cinderhold||sumphold||witnessIntake)\n'),('bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId)||cinderhold||sumphold;','bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId)||cinderhold||sumphold||witnessIntake;')])
edit('Assets/Scripts/Presentation/Rendering/SpawnRing3DRecipes.cs',[
('                bool workingTown=cinderhold||sumphold;','''                bool drownedLedger=DrownedLedgerCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool marrowstye=MarrowstyeCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool witnessIntake=drownedLedger||marrowstye;
                if(witnessIntake)
                {
                    bool ledgerArt=drownedLedger;
                    string family=ledgerArt?DrownedLedgerVoxelKitLibrary.Family(entity.BlueprintName):MarrowstyeVoxelKitLibrary.Family(entity.BlueprintName);
                    // Cargo and inhabitants retain native identity on either end
                    // of the courier route. Architecture remains local.
                    if(family==null)
                    {
                        string shared=ledgerArt?MarrowstyeVoxelKitLibrary.Family(entity.BlueprintName):DrownedLedgerVoxelKitLibrary.Family(entity.BlueprintName);
                        if(shared!=null&&shared!="ground"&&shared!="wall"){family=shared;ledgerArt=!ledgerArt;}
                    }
                    if(family!=null)
                    {
                        bool actor=entity.HasTag("Creature");
                        if(actor&&!MatchesNativeActorGlyph(entity.BlueprintName,render.RenderString))return Refused(entity,"reskinned-native-actor");
                        bool moving=actor||entity.GetPart<PhysicsPart>()?.Takeable==true;
                        // Massive cargo stays batched but moving it must not
                        // select a different shape from its new cell coordinate.
                        bool stable=moving||entity.BlueprintName=="StoneCoffer"||entity.BlueprintName=="SaltCuredBody";
                        int variant=Variant(stable?null:zone.ZoneID,entity.BlueprintName,entity.ID,stable?0:cell.X,stable?0:cell.Y,4);
                        string id=ledgerArt?DrownedLedgerVoxelKitLibrary.ModelId(family,variant):MarrowstyeVoxelKitLibrary.ModelId(family,variant);
                        return new SpawnRing3DRecipe(entity,id,null,Village3DProjection.CellCentre(cell.X,cell.Y),moving,!moving);
                    }
                    if(drownedLedger&&entity.BlueprintName=="WaterPuddle")
                        return new SpawnRing3DRecipe(entity,SumpholdVoxelKitLibrary.ModelId("water",Variant(zone.ZoneID,entity.BlueprintName,entity.ID,cell.X,cell.Y,4)),
                            null,Village3DProjection.CellCentre(cell.X,cell.Y),false,true);
                }
                bool workingTown=cinderhold||sumphold||witnessIntake;'''),
('                    string ownFamily=CinderholdVoxelKitLibrary.Family(entity.BlueprintName);','                    string ownFamily=cinderhold?CinderholdVoxelKitLibrary.Family(entity.BlueprintName):null;'),
('                    if(!cinderhold)ownFamily=SumpholdVoxelKitLibrary.Family(entity.BlueprintName);','                    if(sumphold)ownFamily=SumpholdVoxelKitLibrary.Family(entity.BlueprintName);'),
('                    if(ownFamily==null&&entity.HasTag("Creature"))','                    if(ownFamily==null&&(cinderhold||sumphold)&&entity.HasTag("Creature"))'),
('if(SoddenCompositionPlan.IsWildernessZone(zone.ZoneID)||sumphold)','if(SoddenCompositionPlan.IsWildernessZone(zone.ZoneID)||sumphold||drownedLedger)'),
('((SoddenCompositionPlan.IsWildernessZone(zone.ZoneID)||sumphold) && entity.BlueprintName=="Reeds")','((SoddenCompositionPlan.IsWildernessZone(zone.ZoneID)||sumphold||drownedLedger) && entity.BlueprintName=="Reeds")'),
('                    case "ConcordFactor":case "Weaponsmith":case "PeatCutter":','                    case "ConcordFactor":case "Weaponsmith":case "PeatCutter":\n                    case "RecensionScribe":case "CurationSorter":case "FilerClerk":')])
print('Exact native generation and owner-driven voxel integration applied.')
