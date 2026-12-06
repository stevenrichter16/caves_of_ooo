using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class LookQueryServiceTests
    {
        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            FactionManager.Reset();
        }

        [Test]
        public void EmptyCell_ReturnsEmptyGround()
        {
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            zone.AddEntity(player, 10, 10);

            LookSnapshot snapshot = LookQueryService.BuildSnapshot(player, zone, 1, 1);

            Assert.AreEqual("[1,1] empty ground", snapshot.Header);
            Assert.AreEqual("You see empty ground.", snapshot.Summary);
            Assert.IsNull(snapshot.PrimaryEntity);
        }

        [Test]
        public void CreatureCell_IncludesHpAndRelation()
        {
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var marlback = CreateCreature("MarlbackScrabbler", "s", "&g");
            marlback.SetTag("Faction", "OutlandRaiders");
            marlback.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 6, Min = 0, Max = 10 };

            zone.AddEntity(player, 10, 10);
            zone.AddEntity(marlback, 11, 10);

            LookSnapshot snapshot = LookQueryService.BuildSnapshot(player, zone, 11, 10);

            Assert.AreEqual("[11,10] MarlbackScrabbler", snapshot.Header);
            Assert.IsTrue(snapshot.DetailLines.Any(line => line.Contains("HP 6/10")));
            Assert.IsTrue(snapshot.DetailLines.Any(line => line.Contains("hostile")));
        }

        [Test]
        public void PacifiedHostile_ShowsPacifiedNotHostile()
        {
            // Regression: player casts Calm on a faction-hostile MarlbackScrabbler.
            // The MarlbackScrabbler's brain now carries NoFightGoal — it will not
            // initiate combat. But the faction relationship is unchanged,
            // so the old GetRelationLabel returned "hostile" and the player
            // saw a misleading readout.
            //
            // Fix: NoFightGoal presence overrides faction in the label.
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var marlback = CreateCreature("MarlbackScrabbler", "s", "&g");
            marlback.SetTag("Faction", "OutlandRaiders");
            marlback.AddPart(new BrainPart());

            zone.AddEntity(player, 10, 10);
            zone.AddEntity(marlback, 11, 10);

            // Precondition: untouched MarlbackScrabbler reads as hostile.
            var pre = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            Assert.IsTrue(pre.DetailLines.Any(line => line.Contains("hostile")),
                "Precondition: a faction-hostile MarlbackScrabbler with no NoFightGoal should read as hostile.");
            Assert.IsFalse(pre.DetailLines.Any(line => line.Contains("pacified")),
                "Precondition: no pacified label before the goal is pushed.");

            // Act: pacify the marlback.
            marlback.GetPart<BrainPart>().PushGoal(new NoFightGoal(duration: 50));

            var post = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            Assert.IsTrue(post.DetailLines.Any(line => line.Contains("pacified")),
                "A MarlbackScrabbler with NoFightGoal on its brain must read as 'pacified' in look mode.");
            Assert.IsFalse(post.DetailLines.Any(line => line.Contains("hostile")),
                "'pacified' must REPLACE 'hostile' — showing both would be contradictory.");
        }

        [Test]
        public void PacifiedLabelReverts_AfterNoFightGoalRemoved()
        {
            // Counter-check: once NoFightGoal pops (duration expired or
            // manual RemoveGoal), the label reverts to the underlying
            // faction relationship. Confirms the pacified state isn't
            // sticky on the target.
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var marlback = CreateCreature("MarlbackScrabbler", "s", "&g");
            marlback.SetTag("Faction", "OutlandRaiders");
            marlback.AddPart(new BrainPart());
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(marlback, 11, 10);

            var brain = marlback.GetPart<BrainPart>();
            var goal = new NoFightGoal(duration: 50);
            brain.PushGoal(goal);
            Assume.That(
                LookQueryService.BuildSnapshot(player, zone, 11, 10)
                    .DetailLines.Any(line => line.Contains("pacified")));

            brain.RemoveGoal(goal);

            var post = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            Assert.IsTrue(post.DetailLines.Any(line => line.Contains("hostile")),
                "After NoFightGoal is removed, faction relationship re-emerges — label should revert to 'hostile'.");
            Assert.IsFalse(post.DetailLines.Any(line => line.Contains("pacified")),
                "'pacified' label must not persist once the goal is gone.");
        }

        [Test]
        public void MagicalCalm_LookFollowsTargetTurnsAndHotbarFollowsCasterTurns()
        {
            var (zone, player, target) = CreateCalmEncounter();
            var brain = target.GetPart<BrainPart>();
            brain.PushGoal(new WaitGoal(12));
            brain.PushGoal(new NoFightGoal(3) { BreakOnDamage = true });
            var abilities = new ActivatedAbilitiesPart();
            player.AddPart(abilities);
            var spell = abilities.AddAbility("Calm", "CommandCalm", "Spellcraft");
            abilities.CooldownAbility(spell, 7);

            LookSnapshot Look() => LookQueryService.BuildSnapshot(player, zone, 11, 10);
            string Hotbar() => HudHotbarPresentation.StateLabel(HotbarStateBuilder.Build(player, 0, null).Slots[0]);
            void TargetTurn() => target.FireEventAndRelease(GameEvent.New("TakeTurn"));

            CollectionAssert.Contains(Look().DetailLines, "Calm: up to 3 of its turns left.");
            Assert.AreEqual("CD7", Hotbar());
            player.FireEventAndRelease(GameEvent.New("EndTurn"));
            Assert.AreEqual("CD6", Hotbar());
            CollectionAssert.Contains(Look().DetailLines, "Calm: up to 3 of its turns left.");

            TargetTurn();
            CollectionAssert.Contains(Look().DetailLines, "Calm: up to 2 of its turns left.");
            TargetTurn();
            CollectionAssert.Contains(Look().DetailLines, "Calm is wearing off.");
            TargetTurn();
            var finalPeace = Look();
            CollectionAssert.Contains(finalPeace.DetailLines, "Calm is wearing off.");
            Assert.IsTrue(finalPeace.DetailLines.Any(line => line.Contains("pacified")));
            TargetTurn();
            var after = Look();
            Assert.IsFalse(after.DetailLines.Any(line => line.StartsWith("Calm")));
            Assert.IsTrue(after.DetailLines.Any(line => line.Contains("hostile")));
            Assert.AreEqual("CD6", Hotbar());
        }

        [Test]
        public void FrozenObserverCanStillInspectVisibleCalm()
        {
            var (zone, player, target) = CreateCalmEncounter();
            target.GetPart<BrainPart>().PushGoal(new NoFightGoal(8) { BreakOnDamage = true });
            Assert.True(player.ApplyEffect(new FrozenEffect(1), target, zone));
            Assert.That(LookQueryService.BuildSnapshot(player, zone, 11, 10).DetailLines,
                Does.Contain("Calm: up to 8 of its turns left."));
        }

        [Test]
        public void MagicalCalm_CoveredExpiredGoalKeepsWarningUntilRemoved()
        {
            var (zone, player, target) = CreateCalmEncounter();
            var brain = target.GetPart<BrainPart>();
            var calm = new NoFightGoal(1) { BreakOnDamage = true };
            brain.PushGoal(calm);
            brain.PushGoal(new WaitGoal(8));
            target.FireEventAndRelease(GameEvent.New("TakeTurn"));
            target.FireEventAndRelease(GameEvent.New("TakeTurn"));

            var during = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            CollectionAssert.Contains(during.DetailLines, "Calm is wearing off.");
            brain.RemoveGoal(calm);
            var after = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            Assert.IsFalse(after.DetailLines.Any(line => line.StartsWith("Calm")));
        }

        [TestCase(8, false)]
        [TestCase(0, true)]
        [TestCase(-1, true)]
        public void QuestOrIndefinitePeace_OnlyShowsPacified(int duration, bool breaksOnDamage)
        {
            var (zone, player, target) = CreateCalmEncounter();
            target.GetPart<BrainPart>().PushGoal(new NoFightGoal(duration) { BreakOnDamage = breaksOnDamage });

            var look = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            Assert.IsTrue(look.DetailLines.Any(line => line.Contains("pacified")));
            Assert.IsFalse(look.DetailLines.Any(line => line.StartsWith("Calm")));
        }

        [TestCase("fog")]
        [TestCase("unexplored")]
        [TestCase("invisible target")]
        [TestCase("dead target")]
        [TestCase("observer in a different zone")]
        [TestCase("nonplayer observer")]
        [TestCase("missing observer")]
        public void MagicalCalm_RequiresVisibleLivingTargetAndLocalObserver(string condition)
        {
            var (zone, player, target) = CreateCalmEncounter();
            target.GetPart<BrainPart>().PushGoal(new NoFightGoal(5) { BreakOnDamage = true });
            CollectionAssert.Contains(LookQueryService.BuildSnapshot(player, zone, 11, 10).DetailLines,
                "Calm: up to 5 of its turns left.");

            switch (condition)
            {
                case "fog": zone.GetCell(11, 10).IsVisible = false; break;
                case "unexplored": zone.GetCell(11, 10).Explored = false; break;
                case "invisible target": target.GetPart<RenderPart>().Visible = false; break;
                case "dead target": target.Statistics["Hitpoints"].BaseValue = 0; break;
                case "observer in a different zone":
                    zone.RemoveEntity(player);
                    new Zone(zone.ZoneID).AddEntity(player, 10, 10);
                    break;
                case "nonplayer observer": player = target; break;
                case "missing observer": player = null; break;
            }

            var look = LookQueryService.BuildSnapshot(player, zone, 11, 10);
            Assert.IsFalse(look.DetailLines.Any(line => line.StartsWith("Calm")));
        }

        private static (Zone zone, Entity player, Entity target) CreateCalmEncounter()
        {
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var target = CreateCreature("MarlbackScrabbler", "s", "&g");
            player.ID = "player";
            target.ID = "marlback";
            target.SetTag("Faction", "OutlandRaiders");
            target.AddPart(new BrainPart { CurrentZone = zone });
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(target, 11, 10);
            foreach (var entity in new[] { player, target })
            {
                var cell = zone.GetEntityCell(entity);
                cell.Explored = true;
                cell.IsVisible = true;
            }
            return (zone, player, target);
        }

        [Test]
        public void CellFlags_ReportTakeableContainerAndStairs()
        {
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var satchel = CreateWorldObject("Satchel", "[", "&y");
            satchel.AddPart(new PhysicsPart { Takeable = true });
            var chest = CreateWorldObject("Chest", "C", "&Y");
            chest.AddPart(new ContainerPart());
            var stairs = CreateWorldObject("StairsDown", ">", "&W");
            stairs.AddPart(new StairsDownPart());

            zone.AddEntity(player, 10, 10);
            zone.AddEntity(satchel, 12, 10);
            zone.AddEntity(chest, 12, 10);
            zone.AddEntity(stairs, 12, 10);

            LookSnapshot snapshot = LookQueryService.BuildSnapshot(player, zone, 12, 10);

            Assert.IsTrue(snapshot.DetailLines.Any(line => line.Contains("takeable")));
            Assert.IsTrue(snapshot.DetailLines.Any(line => line.Contains("container")));
            Assert.IsTrue(snapshot.DetailLines.Any(line => line.Contains("stairs")));
            Assert.IsTrue(snapshot.DetailLines.Any(line => line.Contains("Contents:")));
        }

        [Test]
        public void CreatureWithStatusEffects_DetailLinesListEachEffect()
        {
            // Look-mode hover (sidebar FOCUS) must show WHAT afflicts the
            // target and what that does — one exact line per live effect,
            // via the same EffectDescriber the tonic Examine popup uses.
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var marlback = CreateCreature("MarlbackScrabbler", "s", "&g");
            marlback.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 6, Min = 0, Max = 10 };

            zone.AddEntity(player, 10, 10);
            zone.AddEntity(marlback, 11, 10);

            Assert.IsTrue(marlback.ApplyEffect(new PoisonedEffect(5, "1d3")));
            Assert.IsTrue(marlback.ApplyEffect(new BurningEffect(2f)));

            LookSnapshot snapshot = LookQueryService.BuildSnapshot(player, zone, 11, 10);

            Assert.IsTrue(snapshot.DetailLines.Any(l => l.Contains("Afflicted")),
                "an Afflicted header precedes the effect lines");
            Assert.IsTrue(snapshot.DetailLines.Any(l => l.Contains("Poisoned") && l.Contains("1d3")),
                "poison line carries the live dice");
            Assert.IsTrue(snapshot.DetailLines.Any(l => l.Contains("ablaze") && l.Contains("2")),
                "burning line carries the live intensity");

            // Budget-order pin (live finding: the FOCUS panel truncates on a
            // line budget — afflictions must come right after the vitals
            // line, ahead of anything expendable).
            int hpIndex = IndexOfContaining(snapshot, "HP");
            int afflictedIndex = IndexOfContaining(snapshot, "Afflicted");
            Assert.GreaterOrEqual(hpIndex, 0);
            Assert.AreEqual(hpIndex + 1, afflictedIndex,
                "Afflicted follows the vitals line immediately");
        }

        private static int IndexOfContaining(LookSnapshot snapshot, string fragment)
        {
            for (int i = 0; i < snapshot.DetailLines.Count; i++)
                if (snapshot.DetailLines[i].Contains(fragment))
                    return i;
            return -1;
        }

        [Test]
        public void CreatureWithoutEffects_NoAfflictedLine()
        {
            // Counter-check: a clean target adds zero affliction noise.
            var zone = new Zone("LookZone");
            var player = CreateCreature("Player", "@", "&Y", isPlayer: true);
            var marlback = CreateCreature("MarlbackScrabbler", "s", "&g");

            zone.AddEntity(player, 10, 10);
            zone.AddEntity(marlback, 11, 10);

            LookSnapshot snapshot = LookQueryService.BuildSnapshot(player, zone, 11, 10);

            Assert.IsFalse(snapshot.DetailLines.Any(l => l.Contains("Afflicted")));
        }

        private static Entity CreateCreature(string name, string glyph, string color, bool isPlayer = false)
        {
            var entity = new Entity { BlueprintName = name };
            entity.SetTag("Creature");
            if (isPlayer)
                entity.SetTag("Player");

            entity.AddPart(new RenderPart
            {
                DisplayName = name,
                RenderString = glyph,
                ColorString = color,
                RenderLayer = 10
            });
            entity.AddPart(new PhysicsPart { Solid = true });
            entity.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 10, Min = 0, Max = 10 };
            entity.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            return entity;
        }

        private static Entity CreateWorldObject(string name, string glyph, string color)
        {
            var entity = new Entity { BlueprintName = name };
            entity.AddPart(new RenderPart
            {
                DisplayName = name,
                RenderString = glyph,
                ColorString = color,
                RenderLayer = 5
            });
            return entity;
        }
    }
}
