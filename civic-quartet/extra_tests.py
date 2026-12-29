from pathlib import Path
import re,uuid
r=Path('/Users/steven/caves-of-ooo')
s=(r/'Assets/Tests/EditMode/Presentation/Rendering/ThresholdCampsRenderingAdversarialTests.cs').read_text().replace('ThresholdCamps','CivicQuartet')
s=s.replace('[TestCase("Overworld.5.17.0")] [TestCase("Overworld.18.18.0")]','[TestCase("Overworld.7.8.0")][TestCase("Overworld.13.7.0")][TestCase("Overworld.14.9.0")][TestCase("Overworld.10.14.0")]')
a=s.index('        [TestCase("Overworld.5.17.0","TentRightHost")]');b=s.index('        public void ActorBody',a)
s=s[:a]+'''        [TestCase("Overworld.7.8.0","GantryRegistrar")][TestCase("Overworld.13.7.0","Scribe")]
        [TestCase("Overworld.14.9.0","Scribe")][TestCase("Overworld.10.14.0","Quartermaster")]
'''+s[b:]
a=s.index('        [TestCase("Overworld.5.17.0","GuestClothPole")]');b=s.index('        public void StaticArt',a)
s=s[:a]+'''        [TestCase("Overworld.7.8.0","GantryRegistryDesk")][TestCase("Overworld.13.7.0","Duckboard")]
        [TestCase("Overworld.14.9.0","QuillholdArchiveShelf")][TestCase("Overworld.10.14.0","Crate")]
'''+s[b:]
s=s.replace('[TestCase("Overworld.5.17.0","TentWall")]\n        [TestCase("Overworld.18.18.0","Crate")]','[TestCase("Overworld.7.8.0","GantryTimberWall")][TestCase("Overworld.13.7.0","SandstoneWall")]\n        [TestCase("Overworld.14.9.0","QuillholdArchiveShelf")][TestCase("Overworld.10.14.0","TentWall")]').replace('f.Add("Sand",','f.Add("StoneFloor",')
a=s.index('        [TestCase("GuestClothPole")]');s=s[:a]+r'''        [TestCase("Overworld.7.8.0")][TestCase("Overworld.13.7.0")][TestCase("Overworld.14.9.0")][TestCase("Overworld.10.14.0")]
        public void CrossMapFallbackRejectsSameProfileOnWrongPlaceType(string id)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),64);var at=WorldMap.FromZoneID(id);var z=m.GetZone(id);Assert.IsTrue(AreaCompositionScope.Allows(z));
            var p=m.WorldMap.GetPOI(at.x,at.y);string profile=p.Profile;m.WorldMap.SetPOI(at.x,at.y,new PointOfInterest(POIType.Lair,p.Name,profile:profile));
            Assert.IsFalse(AreaCompositionScope.Allows(z));var e=z.GetAllEntities().First();Assert.IsNull(SpawnRing3DRecipes.Resolve(z,e,Catalog).ModelId);
        }
        [Test] public void DestroyingTimberArmRefreshesSurvivingWallAcrossPatchBoundary()
        {
            using(var f=new SpawnRing3DIntegrationFixture("Overworld.7.8.0"))
            {
                f.Zone=new Zone("Overworld.7.8.0");f.Bind(f.Zone);f.Set("FullReveal",true);
                var corner=f.Add("GantryTimberWall",19,10);var arm=f.Add("GantryTimberWall",20,10);f.Add("GantryTimberWall",19,9);
                f.Add("Rock",61,21);f.Refresh();Assert.AreEqual(0,SpawnRing3DRecipes.Resolve(f.Zone,corner,Catalog).QuarterTurns);
                int before=f.Revision(19,10),far=f.Revision(61,21);Assert.AreEqual(DestroyVerdict.Destroyed,DestructionSystem.Damage(arm,1000,null,f.Zone));
                f.Refresh(SpawnRing3DIntegrationFixture.Dirty(20,10));Assert.Greater(f.Revision(19,10),before);Assert.AreEqual(far,f.Revision(61,21));
                Assert.AreEqual(1,SpawnRing3DRecipes.Resolve(f.Zone,corner,Catalog).QuarterTurns);Assert.IsFalse(f.Find(arm,out _,out _));Assert.IsTrue(f.Find(corner,out _,out _));
                int stable=f.Revision(19,10);f.Refresh(new System.Collections.Generic.HashSet<int>());Assert.AreEqual(stable,f.Revision(19,10));
            }
        }
    }
}
'''
p=r/'Assets/Tests/EditMode/Presentation/Rendering/CivicQuartetRenderingAdversarialTests.cs';p.write_text(s);p.with_suffix('.cs.meta').write_text(re.sub(r'guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,(r/'Assets/Tests/EditMode/Presentation/Rendering/ThresholdCampsRenderingAdversarialTests.cs.meta').read_text()))
p=r/'Assets/Tests/EditMode/Presentation/Rendering/CivicQuartetRenderingTests.cs';s=p.read_text().replace('[TestCase("Overworld.5.17.1")] [TestCase("Overworld.18.18.1")]','[TestCase("Overworld.7.8.1")][TestCase("Overworld.13.7.1")][TestCase("Overworld.14.9.1")][TestCase("Overworld.10.14.1")]');p.write_text(s)
p=r/'Assets/Tests/EditMode/Gameplay/World/GantryCompositionTests.cs';s=p.read_text();i=s.rfind('    }\n}')
s=s[:i]+r'''        [TestCase("GantryTimberWall")][TestCase("GantryRegistryDesk")][TestCase("GantryExchangeCounter")][TestCase("GantryWayboard")]
        public void NativeDestructionRemovesOnePhysicalOwnerAndNeverRegrowsIt(string bp)
        {
            var f=Factory();var z=new OverworldZoneManager(f,64).GetZone(Id);var owner=z.GetAllEntities().First(e=>e.BlueprintName==bp);var position=z.GetEntityPosition(owner);
            var box=owner.GetPart<ContainerPart>();Entity contents=null;if(box!=null){contents=f.CreateEntity("InkVial");Assert.IsTrue(box.AddItem(contents));}
            int count=z.EntityCount;Assert.IsTrue(DestructionSystem.IsBreakable(owner));Assert.AreEqual(DestroyVerdict.Destroyed,DestructionSystem.Damage(owner,10000,null,z));Assert.IsNull(z.GetEntityCell(owner));
            if(contents!=null)Assert.AreEqual(position,z.GetEntityPosition(contents));
            var remaining=z.GetAllEntities().ToArray();DestructionSystem.Damage(owner,10000,null,z);CollectionAssert.AreEquivalent(remaining,z.GetAllEntities());
            Assert.IsFalse(new GantryCompositionBuilder(64).BuildZone(z,f,new Random(64)));Assert.IsFalse(z.GetCell(position.x,position.y).Objects.Contains(owner));
        }
        [Test] public void RegistrarExplainsTheCrossingWithoutTakingCourierGoodsOrGrantingStanding()
        {
            var previous=ConversationActions.Factory;
            try
            {
                ConversationActions.Reset();ConversationPredicates.Reset();ConversationLoader.Reset();ConversationManager.EndConversation();PlayerReputation.Reset();
                var f=Factory();ConversationActions.Factory=f;ConversationLoader.LoadFromJson(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Conversations/Gantry.json")));
                var z=new OverworldZoneManager(f,64).GetZone(Id);var clerk=z.GetAllEntities().Single(e=>e.BlueprintName=="GantryRegistrar");var player=CinderholdCompositionTests.Player();var inv=player.GetPart<InventoryPart>();var carried=f.CreateEntity("InkVial");Assert.IsTrue(inv.AddObject(carried));int drams=TradeSystem.GetDrams(player);
                ConversationManager.StartConversation(clerk,player);Assert.IsTrue(CinderholdCompositionTests.Choose("Is this an intake office?"));Assert.IsTrue(CinderholdCompositionTests.Choose("Understood."));Assert.IsTrue(CinderholdCompositionTests.Choose("Who shares this crossing?"));Assert.IsTrue(CinderholdCompositionTests.Choose("Back."));
                Assert.AreEqual(0,PlayerReputation.Get("PaleCuration"));Assert.AreEqual(drams,TradeSystem.GetDrams(player));Assert.IsTrue(inv.Objects.Contains(carried));Assert.IsFalse(clerk.HasPart<WantsMineralPart>());
            }
            finally{ConversationManager.EndConversation();ConversationLoader.Reset();ConversationActions.Factory=previous;PlayerReputation.Reset();}
        }
''' +s[i:];p.write_text(s)
