from pathlib import Path
o,d,e,p,k,a,f,h,b,w,i=map(Path,Path(__file__).with_name('runtime').read_text().splitlines())
def swap(file,old,new,num=1):
 s=file.read_text()
 assert s.count(old)==num,(file,old,s.count(old))
 file.write_text(s.replace(old,new))
def before(file,old,new):
 swap(file,old,new+old)
if __name__=='__main__':
 start='    {\n      "Name": "CampAwning"'
 s=o.read_text()
 aw=s[s.index(start):s.index('    {\n      "Name": "CampSettlingTray"',s.index(start))]
 roll=aw.replace('CampAwning','CampBedroll').replace('shade awning','woven bedroll').replace('camp-awning','camp-bedroll').replace('"^"','"="').replace('&y','&w').replace('"16"','"3"').replace('"70"','"9"').replace('"2"','"1"').replace('Waxed cloth on a frame of collapsible poles.', 'A sleeping mat woven from knotflax cord.')
 before(o,start,''.join(l for l in roll.splitlines(True) if '"Shade"' not in l))
 start='    {\n      "Kind": "camp-awning"'
 s=d.read_text()
 before(d,start,s[s.index(start):s.index('    {\n      "Kind": "camp-guard"',s.index(start))].replace('camp-awning','camp-bedroll').replace('CampAwning','CampBedroll').replace('      "ShelteredDrying": true,\n',''))
 before(e,'                "TimberWallPanel" =>','                "CampBedroll" => "Set it down and stand on it to sleep. Take it up to carry it again.",\n')
 before(p,'        internal const string WovenTrapRecipe','        internal const string BedrollRecipe = "weave_bedroll";\n')
 before(p,'            new Recipe(WovenTrapRecipe,','            new Recipe(BedrollRecipe, "KnotflaxCord", "CampBedroll", 3, false, "weave bedroll · 3 knotflax cord", PackRecipeCategory.FieldSupplies),\n')
 before(p,'                        || recipe.Id == PreparationRecipeService.WovenTrapRecipe','                        || recipe.Id == PreparationRecipeService.BedrollRecipe\n')
 before(p,'                    WovenTrapRecipe =>','''                    BedrollRecipe => product.GetPart<PackableFixturePart>() is { Kind: CampKinds.Bedroll, SetTick: -1 }
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 3 }
                        && !product.HasPart<BedPart>() && !product.HasPart<StackerPart>() && !product.HasPart<InstallationMarkerPart>(),
''')
 before(k,'        public const string Hearth =','        public const string Bedroll = "camp-bedroll";\n')
 before(k,'            bool pumpIntake = Kind == CampKinds.PumpIntake;', '''            if (Kind == CampKinds.Bedroll)
            {
                guide.How.Add(installed ? "Stand on the bedroll and press C to sleep. Choose Take up to pack it."
                    : "Choose Set down on open ground. Dropping it leaves it rolled up.");
                return;
            }
''')
 before(f,'            if (def.Doorway)','''            if (part.Kind == CampKinds.Bedroll)
                return fixture.GetPart<BedPart>() is BedPart bed
                    ? (bed.Occupied ? "In use." : "Your bedroll. Stand on it to sleep.")
                    : "Rolled up. Set it down to sleep here.";
''')
 swap(h,'CampKinds.Bench or CampKinds.Awning;', 'CampKinds.Bench or CampKinds.Awning or CampKinds.Bedroll;')
 swap(h,'(CampKinds.Awning or CampKinds.Bench)', '(CampKinds.Awning or CampKinds.Bench or CampKinds.Bedroll)')
