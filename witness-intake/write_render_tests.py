from pathlib import Path
import uuid
r=Path('/Users/steven/caves-of-ooo'); folder=r/'Assets/Tests/EditMode/Presentation/Rendering'
s=(folder/'WorkshopBogRenderingTests.cs').read_text().replace('WorkshopBog','WitnessIntake').replace('Overworld.6.6.0','Overworld.17.5.0').replace('Overworld.15.6.0','Overworld.12.12.0').replace('Overworld.6.6.1','Overworld.17.5.1').replace('Overworld.15.6.1','Overworld.12.12.1').replace('Overworld.06.6.0','Overworld.017.5.0').replace('Overworld.15.06.0','Overworld.12.012.0')
a=s.index('        [TestCase("Overworld.17.5.0","MarketStall"');b=s.index('        public void DefiningOwners',a)
cases=[('17.5','PreFellingBody','drownedledger-preserved'),('17.5','SurveyStake','drownedledger-stake'),('17.5','ReadingTable','drownedledger-table'),('17.5','RecensionScribe','drownedledger-scribe'),('17.5','CurationSorter','drownedledger-sorter'),('17.5','SealedBogTakenBody','drownedledger-parcel'),('12.12','SealedBogTakenBody','drownedledger-parcel'),('12.12','Floor','marrowstye-ground'),('12.12','SandstoneWall','marrowstye-wall'),('12.12','StoneCoffer','marrowstye-coffer'),('12.12','SaltCuredBody','marrowstye-cured'),('12.12','FilerClerk','marrowstye-clerk'),('17.5','WaterPuddle','sumphold-water'),('17.5','MarketStall','cinderhold-stall'),('12.12','MarketStall','cinderhold-stall')]
s=s[:a]+''.join(f'        [TestCase("Overworld.{at}.0","{bp}","{prefix}-")]\n' for at,bp,prefix in cases)+s[b:]
s=s.replace('Assert.AreEqual(owner.HasTag("Creature"),recipe.Transient);','Assert.AreEqual(owner.HasTag("Creature")||owner.GetPart<PhysicsPart>()?.Takeable==true,recipe.Transient);')
# A fresh opaque floor owner must remain owner-driven in both sites.
p=folder/'WitnessIntakeRenderingTests.cs';p.write_text(s)
s=(folder/'WorkshopBogRenderingAdversarialTests.cs').read_text().replace('WorkshopBog','WitnessIntake').replace('Overworld.6.6.0','Overworld.17.5.0').replace('Overworld.15.6.0','Overworld.12.12.0')
s=s.replace('"ConcordFactor"','"RecensionScribe"').replace('"Weaponsmith"','"CurationSorter"').replace('"PeatCutter"','"FilerClerk"')
s=s.replace('"CinderholdNoticeBoard"','"SurveyStake"').replace('"TinkersForge"','"ReadingTable"').replace('"SmithAnvil"','"PreFellingBody"').replace('"BoatFrame"','"StoneCoffer"').replace('"TollRolls"','"SaltCuredBody"')
s=s.replace('SpawnRing3DIntegrationFixture("Overworld.12.12.0")','SpawnRing3DIntegrationFixture("Overworld.17.5.0")').replace('f.Zone=new Zone("Overworld.12.12.0")','f.Zone=new Zone("Overworld.17.5.0")')
a=s.rindex('    }\n}')
s=s[:a]+'''        [TestCase("StoneCoffer")] [TestCase("SaltCuredBody")] [TestCase("SealedBogTakenBody")]
        public void HaulableOrPortableOwnersRetainTheirModelAcrossMoveAndRemoval(string bp)
        {
            using(var f=new SpawnRing3DIntegrationFixture("Overworld.12.12.0"))
            {
                f.Zone=new Zone("Overworld.12.12.0");f.Bind(f.Zone);f.Set("FullReveal",true);
                var owner=f.Add(bp,20,10);f.Refresh();
                var before=SpawnRing3DRecipes.Resolve(f.Zone,owner,Catalog);Assert.NotNull(before.ModelId);
                Assert.IsTrue(f.Find(owner,out _,out _));
                for(int x=21;x<26;x++)
                {
                    f.Zone.RemoveEntity(owner);Assert.IsTrue(f.Zone.AddEntity(owner,x,10));f.Refresh(new System.Collections.Generic.HashSet<int>());
                    var after=SpawnRing3DRecipes.Resolve(f.Zone,owner,Catalog);
                    Assert.AreEqual(before.ModelId,after.ModelId,"Hauling must not change the cargo's shape.");
                    Assert.AreEqual(Village3DProjection.CellCentre(x,10),after.Position);
                    Assert.IsTrue(f.Find(owner,out _,out _));
                }
                f.Zone.RemoveEntity(owner);f.Refresh(new System.Collections.Generic.HashSet<int>());
                Assert.IsFalse(f.Find(owner,out _,out _));
            }
        }
        [Test]
        public void AllThreeBodyIdentitiesRemainDistinctAndParcelKeepsItsIdentityBetweenSites()
        {
            var factory=GrovelandsCompositionTests.Factory();var ids=new System.Collections.Generic.HashSet<string>();
            var z=new Zone("Overworld.12.12.0");
            foreach(string bp in new[]{"PreFellingBody","SaltCuredBody","SealedBogTakenBody"})
            {
                var e=factory.CreateEntity(bp);z.AddEntity(e,20,10);
                var recipe=SpawnRing3DRecipes.Resolve(z,e,Catalog);Assert.NotNull(recipe.ModelId);Assert.IsTrue(ids.Add(recipe.ModelId));
                if(bp=="SealedBogTakenBody")
                {
                    Assert.IsTrue(recipe.Transient);z.RemoveEntity(e);var ledger=new Zone("Overworld.17.5.0");ledger.AddEntity(e,40,10);
                    Assert.AreEqual(recipe.ModelId,SpawnRing3DRecipes.Resolve(ledger,e,Catalog).ModelId);
                    Assert.IsNull(SpawnRing3DRecipes.Resolve(z,e,Catalog).ModelId);
                }
            }
            Assert.AreEqual(3,ids.Count);
        }
'''+s[a:]
(folder/'WitnessIntakeRenderingAdversarialTests.cs').write_text(s)
for n in ['WitnessIntakeRenderingTests','WitnessIntakeRenderingAdversarialTests']:
 src=folder/'WorkshopBogRenderingTests.cs.meta';p=folder/(n+'.cs.meta');p.write_text(src.read_text().replace(src.read_text().split('guid: ')[1].splitlines()[0],uuid.uuid4().hex))
print('Native rendering assertions authored before integration.')
