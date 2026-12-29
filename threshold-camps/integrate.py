from pathlib import Path
r=Path('/Users/steven/caves-of-ooo')
def edit(path,old,new):
 p=r/path;s=p.read_text();assert old in s,(path,old);p.write_text(s.replace(old,new))
g='Assets/Scripts/Gameplay/World/'
f='Assets/Scripts/Presentation/Rendering/'
p=g+'Generation/AreaCompositionScope.cs'
edit(p,'||DrownedLedgerCompositionPlan.IsSupportedZone(id)||MarrowstyeCompositionPlan.IsSupportedZone(id);','||DrownedLedgerCompositionPlan.IsSupportedZone(id)||MarrowstyeCompositionPlan.IsSupportedZone(id)\n            ||FirstTentCompositionPlan.IsSupportedZone(id)||LastCounterCompositionPlan.IsSupportedZone(id);')
edit(p,'        /// <summary>Standalone native graphs','        internal static bool IsFirstTentSite(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Village&&poi.Profile=="TentCampFirst";\n        internal static bool IsLastCounterSite(PointOfInterest poi)\n            =>poi!=null&&poi.Type==POIType.Village&&poi.Profile=="ConcordPost";\n        /// <summary>Standalone native graphs')
edit(p,'            if(OlderdeepCompositionPlan.IsSupportedZone(zone.ZoneID))','            if(FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID))return IsFirstTentSite(poi);\n            if(LastCounterCompositionPlan.IsSupportedZone(zone.ZoneID))return IsLastCounterSite(poi);\n            if(OlderdeepCompositionPlan.IsSupportedZone(zone.ZoneID))')
p=g+'Map/OverworldZoneManager.cs'
edit(p,'            bool composed=wellmeet||cinderhold||sumphold||drownedLedger||marrowstye;','            bool firstTent=FirstTentCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsFirstTentSite(poi);\n            bool lastCounter=LastCounterCompositionPlan.IsSupportedZone(zoneID)&&AreaCompositionScope.IsLastCounterSite(poi);\n            bool composed=wellmeet||cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter;')
edit(p,'            pipeline.AddBuilder(wellmeet?(IZoneBuilder)camp:', '            var first=firstTent?new FirstTentCompositionBuilder(WorldSeed):null;\n            var last=lastCounter?new LastCounterCompositionBuilder(WorldSeed):null;\n            pipeline.AddBuilder(firstTent?(IZoneBuilder)first:lastCounter?last:wellmeet?camp:')
edit(p,'                    profileStamps.Add(StampCatalog.TentRightProfileCamp());\n                    profileStamps.Add(StampCatalog.FirstTentMonument());','                    if(firstTent)pipeline.AddBuilder(new FirstTentProfileBuilder(first));\n                    else\n                    {profileStamps.Add(StampCatalog.TentRightProfileCamp());profileStamps.Add(StampCatalog.FirstTentMonument());}')
edit(p,'                    profileStamps.Add(StampCatalog.LastCounterPost());','                    if(lastCounter)pipeline.AddBuilder(new LastCounterProfileBuilder(last));\n                    else profileStamps.Add(StampCatalog.LastCounterPost());')
edit(p,'FloorBlueprint=wellmeet?"Sand":"Floor"','FloorBlueprint=(wellmeet||firstTent||lastCounter)?"Sand":"Floor"')
edit(p,'            pipeline.AddBuilder(entrance);\n            // Narrow HTML','            if(firstTent)entrance.PlacementFilter=first.CanPlaceCaveEntrance;\n            if(lastCounter)entrance.PlacementFilter=last.CanPlaceCaveEntrance;\n            pipeline.AddBuilder(entrance);\n            // Narrow HTML')
edit(p,'            if(marrowstye)pipeline.AddBuilder(new MarrowstyeArrivalReservationBuilder(intake));','            if(marrowstye)pipeline.AddBuilder(new MarrowstyeArrivalReservationBuilder(intake));\n            if(firstTent)pipeline.AddBuilder(new FirstTentArrivalReservationBuilder(first));\n            if(lastCounter)pipeline.AddBuilder(new LastCounterArrivalReservationBuilder(last));')
edit(p,'RespectReservations=cinderhold||sumphold||drownedLedger||marrowstye','RespectReservations=cinderhold||sumphold||drownedLedger||marrowstye||firstTent||lastCounter')
# Extend catalog/presenter supported scope and build-visible assets.
for file,arg in [('SpawnRing3DCatalog.cs','id'),('SpawnRing3DPresenter.cs','id'),('VoxelWorldPresentation.cs','zoneId')]:
 p=f+file;s=(r/p).read_text();needle='MarrowstyeCompositionPlan.IsSupportedZone('+arg+')';assert needle in s;s=s.replace(needle,needle+' || FirstTentCompositionPlan.IsSupportedZone('+arg+') || LastCounterCompositionPlan.IsSupportedZone('+arg+')')
 # Voxel constructor local witnessIntake must remain only the original pair.
 if file=='VoxelWorldPresentation.cs':s=s.replace('bool witnessIntake=DrownedLedgerCompositionPlan.IsSupportedZone(zoneId)||MarrowstyeCompositionPlan.IsSupportedZone(zoneId) || FirstTentCompositionPlan.IsSupportedZone(zoneId) || LastCounterCompositionPlan.IsSupportedZone(zoneId);','bool witnessIntake=DrownedLedgerCompositionPlan.IsSupportedZone(zoneId)||MarrowstyeCompositionPlan.IsSupportedZone(zoneId);')
 (r/p).write_text(s)
for file,member in [('SpawnRing3DCatalog.cs','Spec'),('SpawnRing3DLibrary.cs','Prefab')]:
 edit(f+file,'MarrowstyeVoxelKitLibrary.Load()?.Find(modelId)?.'+member+';','MarrowstyeVoxelKitLibrary.Load()?.Find(modelId)?.'+member+' ?? FirstTentVoxelKitLibrary.Load()?.Find(modelId)?.'+member+' ?? LastCounterVoxelKitLibrary.Load()?.Find(modelId)?.'+member+';')
edit(f+'SpawnRing3DGroundPatches.cs','||DrownedLedgerCompositionPlan.IsSupportedZone(zone.ZoneID)||MarrowstyeCompositionPlan.IsSupportedZone(zone.ZoneID))return null;','||DrownedLedgerCompositionPlan.IsSupportedZone(zone.ZoneID)||MarrowstyeCompositionPlan.IsSupportedZone(zone.ZoneID)\n                ||FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID)||LastCounterCompositionPlan.IsSupportedZone(zone.ZoneID))return null;')
# Native recipes first, shared services afterward.
p=f+'SpawnRing3DRecipes.cs'
edit(p,'                bool workingTown=cinderhold||sumphold||witnessIntake;','''                bool firstTent=FirstTentCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool lastCounter=LastCounterCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool thresholdCamp=firstTent||lastCounter;
                if(thresholdCamp)
                {
                    bool firstArt=firstTent;
                    string family=firstArt?FirstTentVoxelKitLibrary.Family(entity.BlueprintName):LastCounterVoxelKitLibrary.Family(entity.BlueprintName);
                    // Named people retain their body when travelling between
                    // these places. Ground and buildings use only local aliases.
                    if(family==null&&entity.HasTag("Creature"))
                    {firstArt=!firstArt;family=firstArt?FirstTentVoxelKitLibrary.Family(entity.BlueprintName):LastCounterVoxelKitLibrary.Family(entity.BlueprintName);}
                    if(family!=null)
                    {
                        bool actor=entity.HasTag("Creature");
                        if(actor&&!MatchesNativeActorGlyph(entity.BlueprintName,render.RenderString))return Refused(entity,"reskinned-native-actor");
                        bool moving=actor||entity.GetPart<PhysicsPart>()?.Takeable==true;
                        int variant=Variant(moving?null:zone.ZoneID,entity.BlueprintName,entity.ID,moving?0:cell.X,moving?0:cell.Y,4);
                        int turn=0;
                        if(firstArt&&family=="tent")
                        {
                            int neighbors=TentNeighbors(zone,cell);
                            switch(neighbors)
                            {
                                case 3:family="corner";turn=0;break;
                                case 6:family="corner";turn=1;break;
                                case 12:family="corner";turn=2;break;
                                case 9:family="corner";turn=3;break;
                                default:turn=(neighbors&5)!=0&&(neighbors&10)==0?1:0;break;
                            }
                        }
                        string id=firstArt?FirstTentVoxelKitLibrary.ModelId(family,variant):LastCounterVoxelKitLibrary.ModelId(family,variant);
                        return new SpawnRing3DRecipe(entity,id,null,Village3DProjection.CellCentre(cell.X,cell.Y),moving,!moving,quarterTurns:turn);
                    }
                }
                bool workingTown=cinderhold||sumphold||witnessIntake||thresholdCamp;''')
edit(p,'(caveArt||witnessIntake)&&entity.BlueprintName=="Bones"','(caveArt||witnessIntake||thresholdCamp)&&entity.BlueprintName=="Bones"')
p=f+'VoxelWorldPresentation.cs'
edit(p,'            if(cinderhold||sumphold||witnessIntake)','''            bool thresholdCamp=FirstTentCompositionPlan.IsSupportedZone(zoneId)||LastCounterCompositionPlan.IsSupportedZone(zoneId);
            if(thresholdCamp)
            {
                var first=FirstTentVoxelKitLibrary.Load();var last=LastCounterVoxelKitLibrary.Load();
                if(first==null||last==null)throw new InvalidOperationException("Required threshold camp voxel kits missing.");
                first.Validate();last.Validate();
                foreach(var entry in first.Entries)generated.Add(entry.Mesh);
                foreach(var entry in last.Entries)generated.Add(entry.Mesh);
            }
            if(cinderhold||sumphold||witnessIntake||thresholdCamp)''')
edit(p,'bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId)||cinderhold||sumphold||witnessIntake;','bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId)||cinderhold||sumphold||witnessIntake||thresholdCamp;')
