from pathlib import Path
r=Path('Assets/Scripts/Presentation/Rendering')
def edit(n,old,new):
 p=r/n;s=p.read_text();assert old in s,(n,old[:70]);p.write_text(s.replace(old,new))
for n,suffix in [('SpawnRing3DLibrary.cs','Prefab'),('SpawnRing3DCatalog.cs','Spec')]:
 edit(n,'StillleafVoxelLibrary.Load()?.Find(modelId)?.'+suffix+';','StillleafVoxelLibrary.Load()?.Find(modelId)?.'+suffix+' ?? OlderdeepVoxelLibrary.Load()?.Find(modelId)?.'+suffix+' ?? WellmeetVoxelLibrary.Load()?.Find(modelId)?.'+suffix+';')
for n,var in [('SpawnRing3DCatalog.cs','zoneId'),('SpawnRing3DPresenter.cs','id'),('VoxelWorldPresentation.cs','zoneId')]:
 edit(n,'|| StillleafCompositionPlan.IsSupportedZone('+var+'));','|| StillleafCompositionPlan.IsSupportedZone('+var+') || OlderdeepCompositionPlan.IsSupportedZone('+var+') || WellmeetCompositionPlan.IsSupportedZone('+var+'));')
edit('SpawnRing3DGroundPatches.cs','||CathedralCompositionPlan.IsSupportedZone(zone.ZoneID)||StillleafCompositionPlan.IsSupportedZone(zone.ZoneID))return null;','||CathedralCompositionPlan.IsSupportedZone(zone.ZoneID)||StillleafCompositionPlan.IsSupportedZone(zone.ZoneID)\n                ||OlderdeepCompositionPlan.IsSupportedZone(zone.ZoneID)||WellmeetCompositionPlan.IsSupportedZone(zone.ZoneID))return null;')
edit('VoxelWorldPresentation.cs','            bool cathedral=CathedralCompositionPlan.IsSupportedZone(zoneId);','''            bool olderdeep=OlderdeepCompositionPlan.IsSupportedZone(zoneId);
            bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zoneId);
            if(olderdeep||wellmeet)
            {
                var founding=OlderdeepVoxelLibrary.Load();
                var camp=WellmeetVoxelLibrary.Load();
                if(founding==null||camp==null)throw new InvalidOperationException("Required founding/camp voxel kit missing.");
                founding.Validate();camp.Validate();
                foreach(var entry in founding.Entries)generated.Add(entry.Mesh);
                foreach(var entry in camp.Entries)generated.Add(entry.Mesh);
                // Existing native sandstone and debris can occur in the camp.
                if(wellmeet)
                {
                    var cave=GinmereVoxelLibrary.Load();
                    if(cave==null)throw new InvalidOperationException("Required shared cliff voxel kit missing.");
                    cave.Validate();foreach(var entry in cave.Entries)generated.Add(entry.Mesh);
                    RegisterWreckage(true);
                }
            }
            bool cathedral=CathedralCompositionPlan.IsSupportedZone(zoneId);''')
edit('VoxelWorldPresentation.cs','if(cathedral||stillleaf)','if(cathedral||stillleaf||olderdeep)')
edit('VoxelWorldPresentation.cs','if(stillleaf||cathedral)','if(stillleaf||cathedral||olderdeep)')
edit('VoxelWorldPresentation.cs','IsSupportedZone(zoneId)||cathedral||stillleaf)','IsSupportedZone(zoneId)||cathedral||stillleaf||olderdeep)')
edit('SpawnRing3DRecipes.cs','                bool cathedral=CathedralCompositionPlan.IsSupportedZone(zone.ZoneID);','''                bool olderdeep=OlderdeepCompositionPlan.IsSupportedZone(zone.ZoneID);
                bool wellmeet=WellmeetCompositionPlan.IsSupportedZone(zone.ZoneID);
                if(olderdeep||wellmeet)
                {
                    bool founding=olderdeep;
                    string family=founding?OlderdeepVoxelLibrary.Family(entity.BlueprintName):WellmeetVoxelLibrary.Family(entity.BlueprintName);
                    // Exact owner identities remain recognizable across the two
                    // supported areas; art never replays a layout to manufacture them.
                    if(family==null)
                    {founding=!founding;family=founding?OlderdeepVoxelLibrary.Family(entity.BlueprintName):WellmeetVoxelLibrary.Family(entity.BlueprintName);}
                    if(family!=null)
                    {
                        bool actor=entity.HasTag("Creature");
                        bool panicked=entity.BlueprintName=="Villager"&&render.RenderString=="p"
                            &&entity.GetPart<CavesOfOoo.Storylets.QuestBeaconPart>()?.Quest=="StrongestInOoo";
                        if(actor&&!panicked&&!MatchesNativeActorGlyph(entity.BlueprintName,render.RenderString))return Refused(entity,"reskinned-native-actor");
                        bool movable=actor||entity.GetPart<PhysicsPart>()?.Takeable==true;
                        int variant=Variant(movable?null:zone.ZoneID,entity.BlueprintName,entity.ID,movable?0:cell.X,movable?0:cell.Y,4);
                        if(!founding)
                        {
                            if(family=="well")variant=SiteVariant(entity.GetPart<WellSitePart>()?.VisualStage);
                            else if(family=="oven")variant=SiteVariant(entity.GetPart<OvenSitePart>()?.VisualStage);
                            else if(family=="lantern")variant=SiteVariant(entity.GetPart<LanternSitePart>()?.VisualStage);
                            else if(family=="adult")variant=AdultVariant(entity.BlueprintName);
                        }
                        string id=founding?OlderdeepVoxelLibrary.ModelId(family,variant):WellmeetVoxelLibrary.ModelId(family,variant);
                        int turn=family=="niche"?NicheOpening(zone,cell):0;
                        return new SpawnRing3DRecipe(entity,id,null,Village3DProjection.CellCentre(cell.X,cell.Y),movable,!movable,quarterTurns:turn);
                    }
                }
                bool cathedral=CathedralCompositionPlan.IsSupportedZone(zone.ZoneID);''')
edit('SpawnRing3DRecipes.cs','if(cathedral||stillleaf)','if(cathedral||stillleaf||olderdeep)')
edit('SpawnRing3DRecipes.cs','else if(family==null&&stillleaf)','else if(family==null&&(stillleaf||olderdeep))')
edit('SpawnRing3DRecipes.cs','IsSupportedZone(zone.ZoneID)||cathedral||stillleaf;','IsSupportedZone(zone.ZoneID)||cathedral||stillleaf||olderdeep;')
# Wellmeet can render current sandstone/ice owners and rubble; preserve solid removal.
edit('SpawnRing3DRecipes.cs','if(overwrit||caveArt)','if(overwrit||caveArt||wellmeet)')
edit('SpawnRing3DRecipes.cs','if(StumpCompositionPlan.IsWildernessZone(zone.ZoneID)||stillleaf)','if(StumpCompositionPlan.IsWildernessZone(zone.ZoneID)||stillleaf||olderdeep)')
edit('SpawnRing3DRecipes.cs','bool stableBody=stillleaf&&movable;','bool stableBody=(stillleaf||olderdeep)&&movable;')
edit('SpawnRing3DRecipes.cs','(StumpCompositionPlan.IsWildernessZone(zone.ZoneID)||stillleaf))','(StumpCompositionPlan.IsWildernessZone(zone.ZoneID)||stillleaf||olderdeep))')
edit('SpawnRing3DRecipes.cs','        private static bool MatchesNativeActorGlyph','''        // Native applied stage is per owner, so a preview/loaded graph cannot
        // borrow the currently active settlement's state. No stage is invented.
        private static int SiteVariant(RepairStage? stage)
        {
            switch(stage)
            {
                case RepairStage.Fouled:return 0;
                case RepairStage.TemporarilyPurified:return 1;
                case RepairStage.ImprovedWithCaretaker:return 3;
                default:return 2;
            }
        }
        private static int AdultVariant(string blueprint)
        {
            switch(blueprint)
            {
                case "Merchant":case "Quartermaster":case "Innkeeper":return 0;
                case "Scribe":return 1;
                case "Tinker":return 2;
                default:return 3;
            }
        }
        // Four native neighbour queries orient an open niche away from backing
        // rock. A destroyed wall changes the pose without reconstructing a room.
        private static int NicheOpening(Zone zone,Cell cell)
        {
            for(int d=0;d<4;d++)
            {
                var adjacent=zone.GetCell(cell.X+(d==2?-1:d==3?1:0),cell.Y+(d==0?-1:d==1?1:0));
                if(adjacent==null)continue;
                foreach(var owner in adjacent.Objects)
                    if(owner.HasTag("Wall")&&owner.GetPart<RenderPart>()?.Visible==true)
                        return d==0?2:d==1?0:d==2?1:3;
            }
            return 0;
        }
        private static bool MatchesNativeActorGlyph''')
edit('SpawnRing3DRecipes.cs','                    case "Player": case "EncasedElder": canonical = \'@\'; break;','''                    case "Player": case "EncasedElder":
                    case "FoundingListener":case "FoundingPlaqueTender":
                    case "TentRightHost":case "SaltMaster":case "Elder":case "Innkeeper":
                    case "Merchant":case "Quartermaster":case "Scribe":case "Tinker":
                    case "Villager":case "Warden": canonical = '@'; break;
                    case "VillageChild":canonical='c';break;''')
