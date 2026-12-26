using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>Bone is porous: dipped in a liquid or in venom, a bone weapon leaves some in the next few wounds (Docs/SYSTEMIC-DEPTH.md S49).</summary>
    public sealed class BoneDippingTests : FiftySecondPreparationFixture
    {
        const string Dip = "DipWeapon|";
        [SetUp] public void World()
        {
            TinkerRecipeRegistry.ResetForTests(); TinkerRecipeRegistry.EnsureInitialized(); Pack.MaxWeight = 4000; Diag.ResetAll();
            LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/LiquidDefinitions"), "*.json").Select(File.ReadAllText));
            foreach (var cell in Enumerable.Range(6, 10).SelectMany(x => Enumerable.Range(6, 8).Select(y => Zone.GetCell(x, y)))) cell.IsVisible = cell.Explored = true;
            MessageLog.Clear();
        }
        [TearDown] public void Forget() { TinkerRecipeRegistry.ResetForTests(); LiquidRegistry.ResetForTests(); }

        Entity Of(string blueprint, string with = "Bone", int count = 1)
        {
            var made = Carry(blueprint);
            if (with.Length > 0)
                Assert.True(GearPlan.Create(Factory, TinkerRecipeRegistry.GetAllRecipes().First(r => r.Needs.Count > 0 && GearMaking.IsBuild(r) && r.Blueprint == blueprint), with).Apply(made));
            if (count > 1) made.GetPart<StackerPart>().StackCount = count;
            return made;
        }
        Entity Wield(Entity weapon) { Assert.True(InventorySystem.Equip(Actor, weapon)); MessageLog.Clear(); return weapon; }
        InventoryAction[] Rows(Entity item) => Actions(item).Where(a => a.Name == "DipWeapon").ToArray();
        string Row(Entity item) => Choice(item, Dip);
        Entity Dipped(string blueprint, string liquid) { var weapon = Of(blueprint); Assert.True(Act(weapon, Row2(weapon, Flask(1, liquid)))); return Wield(weapon); }
        string Row2(Entity weapon, Entity source) => Rows(weapon).Single(r => r.Command.Contains(Id(source))).Command;
        static int Left(Entity weapon) => weapon.GetPart<DippedWeaponPart>()?.Hits ?? 0;
        static string Log => string.Join("|", MessageLog.GetRecent(20));
        static int Records(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "liquid", Kind = kind }).Records.Count;

        Entity Target(string blueprint = "Villager", int x = 11)
        {
            var who = Place(blueprint, x); if (who.GetPart<BrainPart>() is BrainPart brain) who.RemovePart(brain);
            if (who.GetPart<InventoryPart>() is InventoryPart pack) foreach (var worn in pack.GetAllEquipped()) InventorySystem.UnequipItem(who, worn);
            who.GetStat("Agility").BaseValue = 1; var hp = who.GetStat("Hitpoints"); hp.Max = 500; hp.BaseValue = 500; return who;
        }
        void Strike(Entity target)
        {
            int hp = target.GetStatValue("Hitpoints");
            for (int i = 0; i < 80; i++) { CombatSystem.PerformMeleeAttack(Actor, target, Zone, new System.Random(i)); if (target.GetStatValue("Hitpoints") < hp) return; }
            Assert.Fail("never landed");
        }

        // ── dipping ─────────────────────────────────────────────────────

        [TestCase("Dagger", "oil")] [TestCase("Mace", "acid")] [TestCase("Spear", "brine")] [TestCase("Dagger", "water")] [TestCase("Dagger", "honey")]
        public void OneMeasureFromAFlaskSoaksIn(string blueprint, string liquid)
        {
            var weapon = Of(blueprint); var flask = Flask(3, liquid); Assert.True(Act(weapon, Row(weapon)));
            Assert.AreEqual(2, Units(flask)); Assert.AreEqual(3, Left(weapon)); Assert.AreEqual(liquid + "-soaked bone " + blueprint.ToLowerInvariant(), weapon.GetDisplayName());
            StringAssert.Contains("You dip the bone " + blueprint.ToLowerInvariant() + " in " + liquid + ".", Log); Assert.AreEqual(1, Records("WeaponDipped"));
        }

        [Test] public void TheLastMeasureEmptiesTheFlask()
        { var weapon = Of("Dagger"); var flask = Flask(1, "oil"); Assert.True(Act(weapon, Row(weapon))); Assert.AreEqual(0, Units(flask)); Assert.AreEqual("", flask.GetPart<LiquidVesselPart>().LiquidId); }

        [Test] public void TheFlaskOffersItToo()
        { var weapon = Of("Dagger"); var flask = Flask(2, "oil"); Assert.True(Act(flask, Row(flask))); Assert.AreEqual(1, Units(flask)); Assert.AreEqual(3, Left(weapon)); }

        [Test] public void AWeaponInTheHandCanBeDipped()
        { var weapon = Wield(Of("Dagger")); Flask(2, "acid"); Assert.True(Act(weapon, Row(weapon))); Assert.AreEqual(3, Left(weapon)); Assert.AreSame(Actor, weapon.GetPart<PhysicsPart>().Equipped); }

        [TestCase("VenomGland", "venom", 0)] [TestCase("LampOil", "oil", 0)] [TestCase("FrogOil", "oil", 0)] [TestCase("PoisonTonic", "venom", 1)] [TestCase("AcidTonic", "acid", 1)]
        public void SuppliesThatHoldItWorkAsWell(string blueprint, string carries, int flasks)
        {
            var weapon = Of("Dagger"); var supply = Carry(blueprint); Assert.True(Act(supply, Row(supply)));
            Assert.AreEqual(0, PackCount(blueprint)); Assert.AreEqual(flasks, PackCount("TonicFlask")); Assert.AreEqual(carries, weapon.GetPart<DippedWeaponPart>().Carries);
        }

        [Test] public void APoolBesideYouGivesOneMeasure()
        {
            var weapon = Of("Dagger"); var pool = Pool(5, "acid"); var row = Rows(weapon).Single(); Assert.True(row.ActsOnCell(11, 10));
            Assert.True(Act(weapon, row.Command)); Assert.AreEqual(4, pool.GetPart<LiquidPoolPart>().Volume); Assert.AreEqual(3, Left(weapon));
        }

        [TestCase(false)] [TestCase(true)] public void ThePoolsOwnMenuOffersIt(bool wielded)
        {
            var weapon = Of("Dagger"); if (wielded) Wield(weapon); var pool = Pool(5, "oil"); var row = CellMenu(11, 10).Single(r => r.Command.StartsWith(Dip));
            Assert.True(ChooseRow(row, 11, 10)); Assert.AreEqual(3, Left(weapon)); Assert.AreEqual(4, pool.GetPart<LiquidPoolPart>().Volume);
        }

        [Test] public void APoolOutOfReachDoesNot_Counter()
        {
            var weapon = Of("Dagger"); var pool = Pool(5, "acid"); string command = Rows(weapon).Single().Command; Zone.MoveEntity(pool, 13, 10);
            Assert.IsEmpty(Rows(weapon)); Assert.False(Act(weapon, command)); Assert.AreEqual(5, pool.GetPart<LiquidPoolPart>().Volume); Assert.AreEqual(0, Left(weapon));
        }

        [TestCase("Dagger", "")] [TestCase("Dagger", "ChoirIron")] [TestCase("Dagger", "Tepuibone")]
        public void OnlyBoneSoaksItUp_Counter(string blueprint, string with)
        {
            var bone = Of("Mace"); var other = Of(blueprint, with); var flask = Flask(3, "oil"); Assert.IsEmpty(Rows(other)); string command = Row(bone).Replace(Id(bone), Id(other));
            Assert.False(Act(other, command)); Assert.AreEqual(3, Units(flask)); Assert.AreEqual(0, Left(other)); Assert.AreEqual(1, Records("WeaponDipRefused")); StringAssert.Contains("runs straight off", Log);
            Assert.AreEqual(1, Rows(flask).Length, "the flask offers only the mace");
        }

        [Test] public void FoundBoneWorksLikeHomeMade()
        { var spine = Carry("ChoirSpine"); Flask(1, "oil"); Assert.True(Act(spine, Row(spine))); Assert.AreEqual("oil-soaked choir spine", spine.GetDisplayName()); }

        [Test] public void AnEmptyFlaskOrPlainSupplyOffersNothing_Counter()
        { var weapon = Of("Dagger"); Flask(0); Carry("Bone"); Carry("WaterTonic"); Assert.IsEmpty(Rows(weapon)); }

        [Test] public void LavaWouldBurnTheBone()
        {
            var weapon = Of("Dagger"); var flask = Flask(2, "lava"); var row = Rows(weapon).Single(); Assert.True(row.IsDisabled); StringAssert.Contains("burn", row.DisabledReason);
            string command = Dip + Id(weapon) + "|" + Id(flask) + "|lava|"; Assert.False(Act(weapon, command)); Assert.AreEqual(2, Units(flask)); Assert.AreEqual(0, Left(weapon));
        }

        [Test] public void AFullOneTakesNoMoreAndAnotherLiquidReplacesIt()
        {
            var weapon = Of("Dagger"); var oil = Flask(3, "oil"); string stale = Row(weapon); Assert.True(Act(weapon, stale)); Assert.True(Rows(weapon).Single().IsDisabled);
            Assert.False(Act(weapon, stale)); Assert.AreEqual(2, Units(oil)); var acid = Flask(1, "acid");
            var row = Rows(weapon).Single(r => r.Command.Contains(Id(acid))); StringAssert.Contains("Replaces the oil", row.Hint); Assert.True(Act(weapon, row.Command));
            Assert.AreEqual("acid", weapon.GetPart<DippedWeaponPart>().Carries); Assert.AreEqual(3, Left(weapon)); Assert.AreEqual(1, weapon.Parts.Count(p => p is DippedWeaponPart));
        }

        [Test] public void OneOfAStackIsDipped()
        {
            var stack = Of("Dagger", "Bone", 3); Flask(3, "oil"); Assert.True(Act(stack, Row(stack)));
            Assert.AreEqual(2, stack.GetPart<StackerPart>().StackCount); Assert.AreEqual(0, Left(stack)); var one = Pack.Objects.Single(e => e.HasPart<DippedWeaponPart>());
            Assert.AreEqual(1, one.GetPart<StackerPart>().StackCount); Assert.False(stack.GetPart<StackerPart>().CanStackWith(one)); Assert.False(one.GetPart<StackerPart>().CanStackWith(stack));
        }

        [TestCase("flask")] [TestCase("gland")] [TestCase("tonic")] [TestCase("pool")] [TestCase("stack")]
        public void AVetoedDipGivesEverythingBack(string from)
        {
            var weapon = Of("Dagger", "Bone", from == "stack" ? 2 : 1); Entity flask = null, pool = null;
            if (from == "gland") Carry("VenomGland"); else if (from == "tonic") Carry("PoisonTonic"); else if (from == "pool") pool = Pool(5, "oil"); else flask = Flask(2, "oil");
            string command = Rows(weapon).Single().Command; int held = Pack.Objects.Count; FailAfter();
            Assert.Catch(() => { if (!Act(weapon, command)) throw new System.InvalidOperationException(); });
            Assert.AreEqual(0, Left(weapon)); Assert.False(weapon.HasPart<DippedWeaponPart>()); Assert.AreEqual(held, Pack.Objects.Count); Assert.AreEqual(from == "stack" ? 2 : 1, weapon.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, flask == null ? 2 : Units(flask)); Assert.AreEqual(5, pool == null ? 5 : pool.GetPart<LiquidPoolPart>().Volume); Assert.AreEqual(0, PackCount("TonicFlask"));
        }

        // ── what the wounds take ────────────────────────────────────────

        [TestCase("oil")] [TestCase("acid")] [TestCase("brine")]
        public void TheNextThreeHitsCarryItAndThenItIsGone(string liquid)
        {
            var weapon = Dipped("Dagger", liquid); var target = Target();
            for (int hit = 1; hit <= 3; hit++)
            {
                target.RemoveEffect<LiquidCoveredEffect>(); Strike(target); Assert.AreEqual(liquid, target.GetEffect<LiquidCoveredEffect>()?.LiquidId, "hit " + hit);
                Assert.AreEqual(3 - hit, Left(weapon));
            }
            Assert.AreEqual("bone dagger", weapon.GetDisplayName()); Assert.False(weapon.HasPart<DippedWeaponPart>()); StringAssert.Contains("no " + liquid + " left in", Log);
            target.RemoveEffect<LiquidCoveredEffect>(); Strike(target); Assert.False(target.HasEffect<LiquidCoveredEffect>(), "the fourth is a plain hit"); Assert.AreEqual(3, Records("DipDelivered"));
        }

        [Test] public void VenomPoisons()
        {
            var weapon = Of("Dagger"); var gland = Carry("VenomGland"); Assert.True(Act(gland, Row(gland))); Wield(weapon); var target = Target();
            Strike(target); Assert.AreSame(Actor, target.GetEffect<PoisonedEffect>()?.DamageSource); Assert.AreEqual(2, Left(weapon));
        }

        [Test] public void AMissOrATurnedBlowKeepsIt_Counter()
        {
            var weapon = Dipped("Dagger", "oil"); var target = Target(); target.GetStat("Agility").BaseValue = 60; int hp = target.GetStatValue("Hitpoints"), swings = 0;
            for (int i = 0; i < 40 && target.GetStatValue("Hitpoints") == hp; i++) { CombatSystem.PerformMeleeAttack(Actor, target, Zone, new System.Random(i)); if (target.GetStatValue("Hitpoints") == hp) { swings++; Assert.AreEqual(3, Left(weapon)); } }
            Assert.Greater(swings, 0, "some blows missed");
        }

        [Test] public void AKillingBlowWastesNone()
        { var weapon = Dipped("Dagger", "oil"); var target = Target(); target.GetStat("Hitpoints").BaseValue = 1; Strike(target); Assert.AreEqual(3, Left(weapon)); }

        [Test] public void AcidGoesOnWorkingAndOilMakesFireWorse()
        {
            var acid = Dipped("Dagger", "acid"); var target = Target(); Strike(target); int hp = target.GetStatValue("Hitpoints");
            var turn = GameEvent.New("BeginTakeAction"); turn.SetParameter("Zone", (object)Zone); target.GetEffect<LiquidCoveredEffect>().OnTurnStart(target, turn); turn.Release(); Assert.Less(target.GetStatValue("Hitpoints"), hp);
            InventorySystem.UnequipItem(Actor, acid); Dipped("Mace", "oil"); var oiled = Target("Villager", 9); var dry = Target("Villager", 12); int Fire(Entity who) { int before = who.GetStatValue("Hitpoints"); CombatSystem.ApplyDamage(who, 20, "Fire", null, Zone); return before - who.GetStatValue("Hitpoints"); }
            Strike(oiled); Assert.Greater(Fire(oiled), Fire(dry));
        }

        [Test] public void ItRunsOffShellAndIsSpent()
        {
            var weapon = Dipped("Dagger", "oil"); var target = Target("Scorpion"); Strike(target); Assert.False(target.HasEffect<LiquidCoveredEffect>()); Assert.AreEqual(2, Left(weapon));
        }

        [Test] public void AThrownOneCarriesItToo()
        {
            var weapon = Of("Dagger"); Flask(1, "oil"); Assert.True(Act(weapon, Row(weapon))); var target = Target("Villager", 13);
            for (int i = 0; i < 30 && !target.HasEffect<LiquidCoveredEffect>(); i++)
            {
                if (!Pack.Objects.Contains(weapon)) { Zone.RemoveEntity(weapon); Assert.True(Pack.AddObject(weapon)); }
                Assert.True(InventorySystem.ExecuteCommand(new ThrowItemCommand(weapon, 13, 10, rng: new System.Random(i)), Actor, Zone).Success);
            }
            Assert.AreEqual("oil", target.GetEffect<LiquidCoveredEffect>()?.LiquidId); Assert.AreEqual(2, Left(weapon));
        }

        [Test] public void ItWorksInAnyHand()
        {
            var weapon = Of("Dagger"); Flask(1, "oil"); Assert.True(Act(weapon, Row(weapon))); var guard = Target(); Assert.True(Pack.RemoveObject(weapon)); Assert.True(guard.GetPart<InventoryPart>().AddObject(weapon)); Assert.True(InventorySystem.Equip(guard, weapon));
            var foe = Target("Villager", 12); int hp = foe.GetStatValue("Hitpoints"); for (int i = 0; i < 80 && foe.GetStatValue("Hitpoints") == hp; i++) CombatSystem.PerformMeleeAttack(guard, foe, Zone, new System.Random(i));
            Assert.True(foe.HasEffect<LiquidCoveredEffect>()); Assert.AreEqual(2, Left(weapon));
        }

        // ── what a player can read, and saves ───────────────────────────

        [Test] public void ALookAndTheRecipeSayIt()
        {
            var weapon = Of("Dagger"); StringAssert.Contains("porous", MaterialBehaviour.Describe(weapon)); Assert.False((MaterialBehaviour.Describe(Of("Dagger", "")) ?? "").Contains("porous"));
            Flask(1, "oil"); var row = Rows(weapon).Single(); StringAssert.Contains("next 3 hits", row.Hint); Assert.True(Act(weapon, row.Command));
            Assert.True(ItemExamineService.TryDescribeEquipmentSections(weapon, out var sections)); StringAssert.Contains("Next 3 hits: leaves oil on the target.", string.Join("\n", sections.Select(s => s.Text)));
        }

        [Test] public void SuppliesFromAnOlderSaveWork()
        {
            Entity Reload(string blueprint)
            {
                var old = Factory.CreateEntity(blueprint); old.Tags.Remove("Dip"); var loaded = new Entity();
                using var stream = new MemoryStream(); SaveGraphSerializer.SaveEntityBody(old, new SaveWriter(stream)); stream.Position = 0;
                SaveGraphSerializer.LoadEntityBody(loaded, new SaveReader(stream, Factory)); return loaded;
            }
            Assert.AreEqual("venom", Reload("VenomGland").GetTag("Dip")); Assert.AreEqual("oil", Reload("LampOil").GetTag("Dip")); Assert.False(Reload("Bone").HasTag("Dip"));
        }

        [Test] public void BoneRecipesDescribeThePropertyAndLeaveTheExperimentToThePlayer()
        {
            string About(string blueprint, string with) => string.Join(" ", PackRecipeEffects.FromBlueprint(Factory, blueprint, with == null ? null
                : GearPlan.Create(Factory, TinkerRecipeRegistry.GetAllRecipes().First(r => r.Needs.Count > 0 && GearMaking.IsBuild(r) && r.Blueprint == blueprint), with)).Details);
            foreach (string text in new[] { About("ChoirSpine", null), About("Dagger", "Bone") })
            {
                StringAssert.Contains("porous", text);
                StringAssert.Contains("coating", text);
                foreach (string solution in new[] { "dip", "oil", "venom", "acid", "next " + BoneDipping.Hits + " hits" })
                    StringAssert.DoesNotContain(solution, text.ToLowerInvariant());
            }
            Assert.False(About("Dagger", null).Contains("porous")); Assert.False(About("Dagger", "Tepuibone").Contains("porous"));
        }

        [Test] public void ASaveKeepsIt()
        {
            var weapon = Of("Dagger"); Flask(1, "acid"); Assert.True(Act(weapon, Row(weapon))); weapon.GetPart<DippedWeaponPart>().Hits = 2; string id = weapon.ID;
            var saved = RoundTrip().Player.GetPart<InventoryPart>().Objects.Single(e => e.ID == id); Assert.AreEqual(2, Left(saved)); Assert.AreEqual("acid-soaked bone dagger", saved.GetDisplayName());
        }
    }
}
