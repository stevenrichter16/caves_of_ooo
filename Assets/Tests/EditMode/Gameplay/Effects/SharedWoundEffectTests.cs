using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SharedWoundEffectTests
    {
        Zone zone;
        Entity caster, root, leaf;
        HotbarSaveFixture scope;
        readonly List<SharedWoundEffect> active = new();

        [SetUp]
        public void Setup()
        {
            scope = new HotbarSaveFixture(false,false);
            zone = new Zone("Overworld.8.8.0");
            foreach (var cell in zone.Cells) cell.IsVisible = cell.Explored = true;
            caster = Body(7,10);
            caster.SetTag("Player");
            caster.BlueprintName = "Player";
            root = Body(10,10);
            leaf = Body(11,10);
        }

        [TearDown] public void Cleanup() => scope.Dispose();

        Entity Body(int x, int y)
        {
            var body = new Entity { ID = $"wound-{x}-{y}", BlueprintName = "Creature" };
            body.SetTag("Creature");
            body.AddPart(new RenderPart { Visible = true, DisplayName = body.ID, RenderString = "c" });
            body.AddPart(new PhysicsPart { Solid = true });
            foreach (var stat in new[]{"Speed","Hitpoints"})
                body.Statistics[stat] = new Stat { Owner=body, Name=stat, BaseValue=100, Min=0, Max=100 };
            Assert.True(zone.AddEntity(body,x,y));
            return body;
        }

        static int Hp(Entity actor) => actor.GetStatValue("Hitpoints");
        void Bind() => Assert.True(SharedWoundEffect.TryLink(caster,root,zone));
        static void End(Entity actor) => actor.FireEventAndRelease(GameEvent.New("EndTurn"));

        [Test]
        public void SelectsFiveVisibleBodiesInOrderAndNeverTheCaster()
        {
            var far = Body(14,10);
            var hidden = Body(10,11);
            zone.GetEntityCell(hidden).IsVisible = false;
            var north = Body(10,9);
            var west = Body(9,10);
            var near = Body(11,11);
            var members = new List<Entity>();
            SharedWoundEffect.Preview(caster,root,zone,members);
            CollectionAssert.AreEqual(new[]{root,north,west,leaf,near},members);
            Assert.False(root.HasEffect<SharedWoundEffect>());
            Bind();
            SharedWoundEffect.Collect(zone,active);
            CollectionAssert.AreEqual(members,active.Select(a => a.Owner));
            Assert.False(SharedWoundEffect.CanLink(caster,root,zone));
            Assert.False(far.HasEffect<SharedWoundEffect>());
            Assert.False(caster.HasEffect<SharedWoundEffect>());
        }

        [Test]
        public void NoSecondBodyOrNoSightLeavesTheFirstUntouched()
        {
            zone.GetEntityCell(leaf).IsVisible = false;
            Assert.False(SharedWoundEffect.TryLink(caster,root,zone));
            zone.GetEntityCell(leaf).IsVisible = true;
            Assert.True(zone.MoveEntity(leaf,14,10));
            zone.GetCell(12,10).IsVisible = false;
            Assert.False(SharedWoundEffect.TryLink(caster,root,zone));
            zone.GetCell(12,10).IsVisible = true;
            Assert.True(zone.MoveEntity(caster,3,10));
            Assert.False(SharedWoundEffect.TryLink(caster,root,zone));
            Assert.False(root.HasEffect<SharedWoundEffect>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CommittedLossTravelsOnceFromEitherEnd(bool strikeLeaf)
        {
            var third = Body(9,10);
            Bind();
            var hit = strikeLeaf ? leaf : root;
            hit.AddPart(new BeforeTakeDamageReducerProbe { ReduceBy=10 });
            CombatSystem.ApplyDamage(hit,30,caster,zone);
            Assert.AreEqual(80,Hp(hit));
            Assert.AreEqual(94,Hp(strikeLeaf ? root : leaf));
            Assert.AreEqual(94,Hp(third));
            Assert.AreEqual(100,Hp(caster));
        }

        [Test]
        public void VetoAndOverkillReportOnlyTheActualEchoAndPreserveBothCells()
        {
            var blocked = Body(9,10);
            blocked.AddPart(new BeforeTakeDamageVetoProbe());
            root.GetStat("Hitpoints").BaseValue = 10;
            leaf.GetStat("Hitpoints").BaseValue = 2;
            Bind();
            var sent = new List<Entity>();
            var pairs = new List<(Entity,Entity,Entity,int,Cell,Cell)>();
            void Mark(Entity a,Entity hit,Entity recipient,Cell from,Cell to) => sent.Add(recipient);
            void Record(Entity a,Entity hit,Entity recipient,int amount,Cell from,Cell to)
                => pairs.Add((a,hit,recipient,amount,from,to));
            SharedWoundEffect.Sending += Mark;
            SharedWoundEffect.Echoed += Record;
            try { CombatSystem.ApplyDamage(root,90,caster,zone); }
            finally { SharedWoundEffect.Sending -= Mark; SharedWoundEffect.Echoed -= Record; }
            CollectionAssert.AreEqual(new[]{blocked,leaf},sent);
            Assert.AreEqual(2,pairs.Count);
            Assert.AreEqual((root,root,blocked,0,zone.GetCell(10,10),zone.GetCell(9,10)),pairs[0]);
            Assert.AreEqual((root,root,leaf,2,zone.GetCell(10,10),zone.GetCell(11,10)),pairs[1]);
            Assert.AreEqual(100,Hp(blocked));
            Assert.False(blocked.HasEffect<SharedWoundEffect>());
            SharedWoundEffect.Collect(zone,active);
            Assert.IsEmpty(active);
        }

        [Test]
        public void ADeadAnchorStillPassesOnTheFinalWound()
        {
            root.GetStat("Hitpoints").BaseValue = 1;
            var other = Body(9,10);
            Bind();
            CombatSystem.ApplyDamage(leaf,10,caster,zone);
            Assert.AreEqual(97,Hp(other));
            Assert.False(other.HasEffect<SharedWoundEffect>());
            Assert.False(leaf.HasEffect<SharedWoundEffect>());
        }

        [Test]
        public void SeveredStrandDoesNotReappearWhenCreatureReturns()
        {
            var other = Body(9,10);
            Bind();
            Assert.True(zone.MoveEntity(leaf,14,10));
            Assert.True(leaf.HasEffect<SharedWoundEffect>());
            Assert.True(zone.MoveEntity(leaf,15,10));
            Assert.True(zone.MoveEntity(leaf,11,10));
            Assert.False(leaf.HasEffect<SharedWoundEffect>());
            CombatSystem.ApplyDamage(root,1,null,zone);
            Assert.AreEqual(100,Hp(leaf));
            Assert.AreEqual(99,Hp(other));
            Assert.True(zone.RemoveEntity(other));
            Assert.False(other.HasEffect<SharedWoundEffect>());
            Assert.False(root.HasEffect<SharedWoundEffect>());
        }

        [Test]
        public void FourAnchorTurnsExpireEveryStrandTogether()
        {
            Bind();
            for (int i=0; i<8; i++) End(leaf);
            Assert.AreEqual(4,leaf.GetEffect<SharedWoundEffect>().Duration);
            for (int i=0; i<3; i++) End(root);
            Assert.AreEqual(1,leaf.GetEffect<SharedWoundEffect>().Duration);
            End(root);
            Assert.False(root.HasEffect<SharedWoundEffect>());
            Assert.False(leaf.HasEffect<SharedWoundEffect>());
        }

        [Test]
        public void RetaliationWithoutAZoneAndDispellingOnlyAffectOneNetwork()
        {
            Bind();
            var second = Body(13,10);
            var third = Body(14,10);
            Assert.True(SharedWoundEffect.TryLink(caster,second,zone));
            CombatSystem.ApplyDamage(leaf,5,null,null);
            Assert.AreEqual(98,Hp(root));
            Assert.AreEqual(100,Hp(second));
            Assert.AreEqual(100,Hp(third));
            Assert.True(root.RemoveEffect<SharedWoundEffect>());
            Assert.False(leaf.HasEffect<SharedWoundEffect>());
            SharedWoundEffect.Collect(zone,active);
            CollectionAssert.AreEquivalent(new[]{second,third},active.Select(link=>link.Owner));
        }

        [Test]
        public void LoadRebuildsOnlyLiveStrandsAndPreservesTheirClock()
        {
            Bind();
            End(root);
            var manager = OverworldZoneManager.CreateDetached(null,64);
            manager.SetActiveZone(zone);
            var state = GameSessionState.Capture("wound","test",manager,new TurnManager(),caster);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream,null));
            var restored = loaded.ZoneManager.ActiveZone;
            SharedWoundEffect.Collect(restored,active);
            Assert.AreEqual(2,active.Count);
            var anchor = active.Single(e=>e.Owner.ID == root.ID);
            var branch = active.Single(e=>e.Owner.ID == leaf.ID);
            Assert.AreSame(anchor.Owner,branch.Primary);
            Assert.AreNotSame(root,branch.Primary);
            Assert.AreEqual(3,anchor.Duration);
            CombatSystem.ApplyDamage(branch.Owner,10,loaded.Player,restored);
            Assert.AreEqual(97,Hp(anchor.Owner));
            Assert.AreEqual(100,Hp(root));
        }
    }
}
