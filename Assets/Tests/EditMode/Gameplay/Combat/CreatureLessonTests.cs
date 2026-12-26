using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using CavesOfOoo.Storylets;
using CavesOfOoo.Tests.TestSupport;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Docs/SYSTEMIC-DEPTH.md §S50. A hit says how heat, cold, shock or acid took. Seeing it once is enough to remember it about that kind of creature, and bodies of one sort answer
    /// alike, so what one scorpion taught holds for the next thing with a shell.
    /// </summary>
    public sealed class CreatureLessonTests : FiftyWorldFixture
    {
        Entity oldPlayer;
        [SetUp] public void Watch()
        {
            oldPlayer = StoryletPart.LocalPlayer; StoryletPart.LocalPlayer = Actor; Diag.ResetAll(); Pack.MaxWeight = 4000;
            Actor.GetStat("Strength").BaseValue = 40; Actor.GetStat("Strength").Max = 40;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            MessageLog.Clear();
        }
        [TearDown] public void LookAway() => StoryletPart.LocalPlayer = oldPlayer;

        Entity Enemy(string blueprint, int x = 11, int y = 10)
        {
            var who = Place(blueprint, x, y); if (who.GetPart<BrainPart>() is BrainPart brain) who.RemovePart(brain);
            if (who.GetPart<InventoryPart>() is InventoryPart pack) foreach (var worn in pack.GetAllEquipped()) InventorySystem.UnequipItem(who, worn);
            who.GetPart<RenderPart>().Visible = true; if (who.GetStat("Agility") is Stat quick) quick.BaseValue = 1;
            var hp = who.GetStat("Hitpoints"); hp.Max = 9000; hp.BaseValue = 9000; return who;
        }
        static List<string> Log => MessageLog.GetRecent(60).ToList();
        static string[] Notes => Log.Where(m => m.StartsWith("You notice: ")).ToArray();
        void Wield(string blueprint)
        { foreach (var held in Pack.GetAllEquipped()) InventorySystem.UnequipItem(Actor, held); Assert.True(InventorySystem.Equip(Actor, Carry(blueprint)), blueprint); MessageLog.Clear(); }
        /// <summary>Swings until one lands and gives back the line for it.</summary>
        string Strike(Entity target)
        {
            MessageLog.Clear();
            for (int i = 0; i < 300; i++)
            {
                CombatSystem.PerformMeleeAttack(Actor, target, Zone, new System.Random(i));
                var line = Log.FirstOrDefault(m => m.StartsWith("You") && m.Contains(" damage!") && !m.Contains("no damage!"));
                if (line != null) return line;
                MessageLog.Clear();
            }
            Assert.Fail("never landed"); return null;
        }
        void Hurt(Entity target, string element, int amount = 10)
        { var damage = new Damage(amount); if (element != null) damage.AddAttribute(element); CombatSystem.ApplyDamage(target, damage, Actor, Zone); }
        string Look(Entity target) { var at = Zone.GetEntityCell(target); return string.Join("|", LookQueryService.BuildSnapshot(Actor, Zone, at.X, at.Y).DetailLines); }

        // ── what a hit says ──────────────────────────────────────────────

        [TestCase("IceWight", "FlamingSword", "The heat bites deep.")] [TestCase("Scorpion", "AcidicDagger", "The acid bites deep.")]
        [TestCase("BrassHusk", "ThunderHammer", "The shock bites deep.")] [TestCase("CharredHusk", "IceSword", "The cold bites deep.")]
        [TestCase("Glowmaw", "FlamingSword", "The heat barely bites.")] [TestCase("MarlbackScrabbler", "IceSword", "The cold bites less than it should.")]
        [TestCase("IceWight", "IceSword", "The cold does nothing.")]
        public void AHitSaysHowTheElementTook(string blueprint, string weapon, string says)
        {
            var target = Enemy(blueprint); Wield(weapon); string first = Strike(target);
            StringAssert.DoesNotContain(says, first, "The first time it is noticed on a line of its own."); Assert.AreEqual(1, Notes.Length, string.Join("|", Log));
            StringAssert.EndsWith(says, Strike(target)); Assert.IsEmpty(Notes);
        }

        [TestCase("DesertBandit", "FlamingSword")] [TestCase("IceWight", "LongSword")] [TestCase("Glowmaw", "IceSword")]
        public void AnOrdinaryHitSaysNothingMore(string blueprint, string weapon)
        {
            var target = Enemy(blueprint); Wield(weapon); string line = Strike(target); StringAssert.EndsWith("HP remaining)", line);
            Assert.IsEmpty(Notes); StringAssert.DoesNotContain("Seen so far", Look(target)); Assert.IsEmpty(WorldLessons.Read(Actor));
        }

        [Test] public void ItIsNoticedOncePerKindAndElement()
        {
            var wight = Enemy("IceWight"); Wield("FlamingSword"); Strike(wight); CollectionAssert.AreEqual(new[] { "You notice: heat bites deep into the ice wight." }, Notes);
            Assert.AreEqual("heat bites deep into the ice wight.", MessageLog.RecentDiscovery(Zone.ZoneID).Latest);
            MessageLog.Clear(); Hurt(wight, "Heat"); Hurt(Enemy("IceWight", 12), "Fire"); Assert.IsEmpty(Notes, "The next one is known already.");
            Assert.Null(MessageLog.RecentDiscovery(Zone.ZoneID));
            Hurt(wight, "Cold"); CollectionAssert.AreEqual(new[] { "You notice: cold does nothing to the ice wight." }, Notes);
            MessageLog.Clear(); Hurt(Enemy("CharredHusk", 13), "Heat"); CollectionAssert.AreEqual(new[] { "You notice: heat does nothing to the charred husk." }, Notes);
            Assert.AreEqual(3, DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "CreatureLessonLearned" }).Records.Count);
        }

        [TestCase("MarlbackScrabbler", "Cold", "You notice: cold bites the marlback scrabbler less than it should.")] [TestCase("Glowmaw", "Heat", "You notice: heat barely bites the glowmaw.")]
        [TestCase("BrassHusk", "Electric", "You notice: shock bites deep into the brass husk.")]
        public void TheNoticeNamesTheKind(string blueprint, string element, string says)
        { var who = Enemy(blueprint); who.GetPart<RenderPart>().DisplayName = "Old Nib"; Hurt(who, element); CollectionAssert.AreEqual(new[] { says }, Notes); }

        [Test] public void ASpellSaysItToo()
        {
            var husk = Enemy("CharredHusk"); var lance = new Cryomancy_IceLance(); Assert.True(Actor.GetPart<SkillsPart>().AddSkill(lance));
            string Cast() { MessageLog.Clear(); Assert.True(SpellCastFixture.Cast(Actor, Zone, lance.DeclareActivatedAbility(Actor).Command)); return Log.Single(m => m.EndsWith("damage!") || m.Contains("damage! ")); }
            StringAssert.EndsWith("damage!", Cast()); int hit = Log.FindIndex(m => m.EndsWith("damage!")); Assert.AreEqual("You notice: cold bites deep into the charred husk.", Log[hit + 1], "The hit, then what it showed.");
            foreach (var ability in Actor.GetPart<ActivatedAbilitiesPart>().AbilityList) ability.CooldownRemaining = 0;
            StringAssert.EndsWith("damage! The cold bites deep.", Cast());
        }

        [Test] public void AHitThatDidNothingIsToldBeforeWhatItShowed()
        {
            var wight = Enemy("IceWight"); Wield("IceSword"); Strike(wight); int hit = Log.FindIndex(m => m.Contains(" for 0 damage!")); Assert.GreaterOrEqual(hit, 0);
            Assert.AreEqual("You notice: cold does nothing to the ice wight.", Log[hit + 1]);
        }

        [Test] public void AnUnseenAttackerIsNotGivenAwayByTheElement()
        {
            var husk = Enemy("CharredHusk"); var other = Enemy("DesertBandit", 14); void Hit() { var cold = new Damage(9); cold.AddAttribute("Cold"); CombatSystem.ApplyDamage(husk, cold, other, Zone); }
            other.GetPart<RenderPart>().Visible = false; Hit(); Assert.IsEmpty(Notes); StringAssert.DoesNotContain("cold", string.Join("|", Log));
            other.GetPart<RenderPart>().Visible = true; Hit(); Assert.AreEqual(1, Notes.Length, "Watching somebody else do it is enough.");
        }

        [Test] public void WhatHitsThePlayerIsSaidButNotNoted()
        {
            Actor.Statistics["ColdResistance"] = new Stat { Name = "ColdResistance", Owner = Actor, BaseValue = -50, Min = -100, Max = 200 }; Actor.GetStat("Hitpoints").Max = 500; Actor.GetStat("Hitpoints").BaseValue = 500;
            var lance = new Cryomancy_IceLance(); var wight = Enemy("CaveBear", 13); if (!wight.HasPart<SkillsPart>()) wight.AddPart(new SkillsPart()); if (!wight.HasPart<ActivatedAbilitiesPart>()) wight.AddPart(new ActivatedAbilitiesPart());
            Assert.True(wight.GetPart<SkillsPart>().AddSkill(lance)); MessageLog.Clear(); Assert.True(SpellCastFixture.Cast(wight, Zone, lance.DeclareActivatedAbility(wight).Command, -1, 0));
            StringAssert.EndsWith("damage! The cold bites deep.", Log.Single(m => m.Contains(" damage!"))); Assert.IsEmpty(Notes);
        }

        [Test] public void AnElementThatDoesNothingIsNoticedEvenWhenItOnlyRunsOff()
        {
            var wight = Enemy("IceWight"); wight.ApplyEffect(new FrozenEffect(cold: 0.6f), Actor, Zone);
            CollectionAssert.IsSubsetOf(new[] { "The ice wight shrugs off the freezing.", "You notice: cold does nothing to the ice wight." }, Log);
            MessageLog.Clear(); wight.ApplyEffect(new FrozenEffect(cold: 0.6f), Actor, Zone); Assert.IsEmpty(Notes);
        }

        [Test] public void SlowDamageTeachesWithoutRepeatingItself()
        {
            var scorpion = Enemy("Scorpion"); scorpion.ApplyEffect(new AcidicEffect(corrosion: 1f), Actor, Zone); MessageLog.Clear();
            void Tick() { var e = GameEvent.New("BeginTakeAction"); e.SetParameter("Zone", (object)Zone); scorpion.FireEventAndRelease(e); }
            for (int i = 0; i < 6; i++) Tick();
            Assert.True(Log.Any(m => m.Contains("acid damage")), string.Join("|", Log)); Assert.AreEqual(1, Notes.Length); Assert.False(Log.Any(m => m.Contains("The acid bites deep")));
        }

        // ── what proves nothing ──────────────────────────────────────────

        [Test] public void MetalOrACoatChangesTheHitAndTeachesNothingAboutTheKind()
        {
            var bandit = Enemy("DesertBandit"); bandit.GetPart<InventoryPart>().AddObject(Factory.CreateEntity("IronHelmet"));
            Assert.True(InventorySystem.Equip(bandit, bandit.GetPart<InventoryPart>().Objects.Single(o => o.BlueprintName == "IronHelmet")));
            Wield("ThunderHammer"); StringAssert.EndsWith("The shock bites deep.", Strike(bandit)); Assert.IsEmpty(Notes); StringAssert.DoesNotContain("Seen so far", Look(bandit));
            var maw = Enemy("Glowmaw", 12); maw.ApplyEffect(new CoatedInPlasmaEffect(20), Actor, Zone); MessageLog.Clear();
            Assert.Less(maw.GetStatValue("HeatResistance"), 0); Hurt(maw, "Heat"); Assert.IsEmpty(Notes, "Plasma did that, not the glowmaw.");
        }

        [TestCase("unseen cell")] [TestCase("unseen creature")] [TestCase("dead")] [TestCase("elsewhere")] [TestCase("nobody")] [TestCase("not the player")]
        public void NothingIsLearnedUnseen(string why)
        {
            var wight = Enemy("IceWight", 14);
            if (why == "unseen cell") Zone.GetCell(14, 10).IsVisible = false;
            if (why == "unseen creature") wight.GetPart<RenderPart>().Visible = false;
            if (why == "dead") Actor.GetStat("Hitpoints").BaseValue = 0;
            if (why == "elsewhere") Zone.RemoveEntity(Actor);
            if (why == "nobody") StoryletPart.LocalPlayer = null;
            if (why == "not the player") StoryletPart.LocalPlayer = Place("Villager", 9);
            Assert.DoesNotThrow(() => Hurt(wight, "Heat")); Assert.IsEmpty(Notes); Assert.IsEmpty(WorldLessons.Read(Actor));
        }

        [Test] public void AThingOrThePlayerIsNotAKindToLearn()
        {
            Actor.Statistics["HeatResistance"] = new Stat { Name = "HeatResistance", Owner = Actor, BaseValue = 50, Min = -100, Max = 200 }; Hurt(Actor, "Heat"); Hurt(Place("Chest", 12), "Heat"); Assert.IsEmpty(Notes); Assert.IsEmpty(WorldLessons.Read(Actor));
        }

        // ── remembering ──────────────────────────────────────────────────

        [Test] public void LookingRemindsYouOfThatKindOnly()
        {
            var wight = Enemy("IceWight"); var other = Enemy("IceWight", 14, 12); var husk = Enemy("CharredHusk", 8, 12);
            StringAssert.DoesNotContain("Seen so far", Look(wight)); Hurt(wight, "Heat"); StringAssert.Contains("Seen so far: heat bites deep.", Look(other)); StringAssert.DoesNotContain("cold", Look(other));
            Hurt(wight, "Cold"); StringAssert.Contains("Seen so far: heat bites deep; cold does nothing.", Look(other)); StringAssert.DoesNotContain("Seen so far", Look(husk));
        }

        [Test] public void ExamineAndTheJournalKeepIt()
        {
            var wight = Enemy("IceWight"); string Seen() => ExamineDocumentBuilder.BuildWorld(wight, Zone, Zone.GetEntityCell(wight), Actor).Sections.SingleOrDefault(s => s.Heading == "What you've seen")?.Text;
            Assert.Null(Seen()); Hurt(wight, "Heat"); Hurt(wight, "Cold"); Assert.AreEqual("Heat bites deep; cold does nothing.", Seen());
            Hurt(Enemy("CharredHusk", 12), "Cold"); CollectionAssert.AreEqual(new[] { "Charred husk: cold bites deep.", "Ice wight: heat bites deep; cold does nothing." }, WorldLessons.Read(Actor));
        }

        [Test] public void ItSurvivesASave()
        {
            var wight = Enemy("IceWight"); Hurt(wight, "Heat"); var loaded = PartRoundTripHelper.RoundTripEntity(Actor);
            CollectionAssert.AreEqual(WorldLessons.Read(Actor), WorldLessons.Read(loaded)); Assert.AreEqual(1, WorldLessons.Read(loaded).Count);
        }

        [TestCase("")] [TestCase("nonsense")] [TestCase("Heat:")] [TestCase("Heat:abc,Cold:100")] [TestCase("Light:-50")]
        public void AStrangeRecordIsSkipped(string raw)
        {
            Actor.Properties[CreatureLessons.Prefix + "ice wight"] = raw; var wight = Enemy("IceWight"); Assert.DoesNotThrow(() => Look(wight));
            StringAssert.DoesNotContain("abc", string.Join("|", WorldLessons.Read(Actor))); Hurt(wight, "Heat"); Assert.AreEqual(1, Notes.Length); StringAssert.Contains("heat bites deep", Look(wight));
        }

        // ── bodies of one sort answer alike ──────────────────────────────

        [TestCase("Scorpion,GiantSpider", "Acid", -50, TestName = "A shell")]
        [TestCase("GlassScorpion", "Cold", -50, TestName = "Glass")]
        [TestCase("CaveSlime,Reedfrog,Bandfrog,HelmwoodFrog,GlasspaneFrog,CascadeFather,SummitSinger,MawToad", "Electric", -50, TestName = "A wet skin")]
        [TestCase("Viper,SpreadLatchcoil,SariSnake,Wardline,SunStriker,PrickleBrowGecko,BrocchiniaSentinel,CanopyStrangler,Riverwarden,OldRiverwarden,YellowfootWayfarer", "Cold", -50, TestName = "Cold blood")]
        [TestCase("Rotling,SporeShambler,Shambler,BloomedWarden,BloomedHound,CurationHalfSet,Mosshulk", "Heat", -50, TestName = "Growth")]
        [TestCase("SkeletalSentry", "Heat", -50, TestName = "Dry bone")]
        [TestCase("StoneGolem,AncientGuardian,VaultSentinel,ObsidianBrute", "Electric", 50, TestName = "Stone")]
        [TestCase("CaveBear,JungleApe", "Cold", 25, TestName = "Fur")]
        public void BodiesOfOneSortAnswerAlike(string kinds, string element, int resistance)
        { foreach (var kind in kinds.Split(',')) Assert.AreEqual(resistance, Factory.CreateEntity(kind).GetStatValue(element + "Resistance", 0), kind); }

        /// <summary>The rule for whoever adds the next one: what a creature is visibly made of decides it, the way the material reactions already treat things (fire on fungus and bone, cold on
        /// crystal, shock through a conductor). Acid eats nothing but the living, so stone does not mind it.</summary>
        [TestCase("Organic,Chitinous", "Acid", -50)] [TestCase("Crystal", "Cold", -50)] [TestCase("Stone", "Electric", 50)] [TestCase("Stone", "Acid", 0)] [TestCase("Fungal", "Heat", -50)] [TestCase("Bone", "Heat", -50)] [TestCase("Fur", "Cold", 25)] [TestCase("Conductor", "Electric", -50)]
        public void TheMaterialDecides(string material, string element, int resistance)
        {
            var made = Factory.Blueprints.Keys.Select(Factory.CreateEntity).Where(e => e != null && e.HasTag("Creature") && !e.HasTag("Player") && material.Split(',').All(tag => e.GetPart<MaterialPart>()?.HasMaterialTag(tag) == true)).ToArray();
            Assert.IsNotEmpty(made); foreach (var who in made) Assert.AreEqual(resistance, who.GetStatValue(element + "Resistance", 0), who.BlueprintName);
        }

        static readonly string[] Wild = { "Beasts", "OutlandRaiders", "Wildlife", "GlassblownRemnant", "Cultists" };
        /// <summary>The gin frog explains nothing, on purpose (DensityPhase1ContentTests).</summary>
        [Test] public void EveryWildKindCanBeRead_AndNoneGivesTheAnswerAway()
        {
            foreach (string name in Factory.Blueprints.Keys.Where(n => n != "GinFrog"))
            {
                var who = Factory.CreateEntity(name); if (who == null || !who.HasTag("Creature") || !Wild.Contains(who.GetTag("Faction"))) continue;
                string words = who.GetPart<ExaminablePart>()?.GetDescriptionText(); Assert.IsNotEmpty(words ?? "", name); Assert.LessOrEqual(words.Length, 420, name);
                Assert.False(System.Text.RegularExpressions.Regex.IsMatch(words, @"\b(weak|weakness|resist|resists|resistant|resistance|vulnerable|immune|element)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase), name + ": " + words);
            }
        }
    }
}
