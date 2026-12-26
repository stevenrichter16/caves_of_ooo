using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>What gear is made of does something: one trait to a material, for whoever wears it (Docs/SYSTEMIC-DEPTH.md S47).</summary>
    public sealed class MaterialTraitTests : FiftySecondPreparationFixture
    {
        const string Cord = "KnotflaxCord", Leather = "CuredLeatherOffcut";
        [SetUp] public void World()
        {
            TinkerRecipeRegistry.ResetForTests(); TinkerRecipeRegistry.EnsureInitialized(); Pack.MaxWeight = 4000;
            LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/LiquidDefinitions"), "*.json").Select(File.ReadAllText));
            MessageLog.Clear();
        }
        [TearDown] public void Forget()
        { TinkerRecipeRegistry.ResetForTests(); LiquidRegistry.ResetForTests(); GasBloomSporesPart.TestRng = GasFungalSporesPart.TestRng = null; GasRegistry.ResetForTests(); }

        // A finished piece of the named material, by the same step the recipe uses.
        Entity Of(string blueprint, string with)
        {
            var made = Factory.CreateEntity(blueprint);
            if (with.Length == 0) return made;
            var plan = GearPlan.Create(Factory, TinkerRecipeRegistry.GetAllRecipes().First(r => r.Needs.Count > 0 && GearMaking.IsBuild(r) && r.Blueprint == blueprint), with);
            Assert.NotNull(plan, blueprint + " of " + with); Assert.True(plan.Apply(made)); return made;
        }
        Entity Wear(Entity who, string blueprint, string with = "")
        {
            var piece = Of(blueprint, with); Assert.True(who.GetPart<InventoryPart>().AddObject(piece));
            Assert.True(InventorySystem.Equip(who, piece), blueprint); MessageLog.Clear(); return piece;
        }
        Entity Person(string blueprint = "Villager")
        {
            var who = Place(blueprint, 12); who.RemovePart(who.GetPart<BrainPart>());
            foreach (var worn in who.GetPart<InventoryPart>().GetAllEquipped()) InventorySystem.UnequipItem(who, worn);
            var hp = who.GetStat("Hitpoints"); hp.Max = 200; hp.BaseValue = 200; return who;
        }
        int Shock(Entity who, int amount)
        {
            int before = who.GetStatValue("Hitpoints"); CombatSystem.ApplyDamage(who, amount, "Lightning", null, Zone);
            return before - who.GetStatValue("Hitpoints");
        }
        static string Log => string.Join("|", MessageLog.GetRecent(20));

        // ── worn metal and shocks ───────────────────────────────────────

        [TestCase("ChainMail")] [TestCase("PlateArmor")] [TestCase("IronHelmet")] [TestCase("IronBuckler")] [TestCase("IronshodBoots")]
        public void WornMetalMakesAShockWorseForAnyone(string blueprint)
        {
            var guard = Person(); Assert.AreEqual(20, Shock(guard, 20)); Wear(guard, blueprint); Assert.AreEqual(23, Shock(guard, 20));
            Assert.AreEqual(20, Hurt("Lightning", 20)); Wear(Actor, blueprint); Assert.AreEqual(23, Hurt("Lightning", 20));
        }

        [TestCase("LeatherArmor", "")] [TestCase("LeatherCap", "ShellPlate")] [TestCase("IronHelmet", "Tepuibone")] [TestCase("IronBuckler", "Tepuibone")]
        [TestCase("Buckler", "")] [TestCase("Cloak", "")]
        public void OtherMaterialsDoNot_Counter(string blueprint, string with)
        { var guard = Person(); Wear(guard, blueprint, with); Assert.AreEqual(20, Shock(guard, 20)); }

        [Test] public void MetalOnlyMattersForShocksAndOnlyWhileItIsWorn_Counter()
        {
            var helmet = Wear(Actor, "IronHelmet"); Assert.AreEqual(20, Hurt("Fire", 20)); Assert.AreEqual(20, Hurt("Cold", 20)); Assert.AreEqual(20, Hurt(null, 20));
            Assert.True(InventorySystem.UnequipItem(Actor, helmet)); Assert.AreEqual(20, Hurt("Lightning", 20));
            Carry("PlateArmor"); Assert.AreEqual(20, Hurt("Lightning", 20));
            var sword = Carry("LongSword"); Assert.True(InventorySystem.Equip(Actor, sword)); Assert.AreEqual(20, Hurt("Lightning", 20));
        }

        [Test] public void EachPieceAddsUp()
        {
            Wear(Actor, "IronHelmet"); Assert.AreEqual(5, Hurt("Lightning", 4)); Assert.AreEqual(2, Hurt("Lightning", 2));
            Wear(Actor, "PlateArmor"); Wear(Actor, "IronshodBoots"); Assert.AreEqual(3, Hurt("Lightning", 2));
            Assert.AreEqual(29, Hurt("Lightning", 20)); Assert.AreEqual("ChoirIron", Wear(Actor, "IronBuckler", "ChoirIron").GetPart<MaterialPart>().MaterialID);
            Assert.AreEqual(32, Hurt("Lightning", 20));
        }

        [Test] public void AGroundwireScreenStillHelpsUnderMetal()
        {
            Wear(Actor, "GroundwireScreen"); Assert.AreEqual(10, Hurt("Lightning", 20)); Wear(Actor, "IronHelmet"); Assert.AreEqual(13, Hurt("Lightning", 20));
            Actor.ApplyEffect(new ElectrifiedEffect(1f)); Assert.Less(Actor.GetEffect<ElectrifiedEffect>().StunScale, 1f); Assert.AreEqual(.65f, Actor.GetEffect<ElectrifiedEffect>().StunScale, .001f);
        }

        [Test] public void TheShockSaysWhatItRanThrough()
        {
            var sentry = Place("SkeletalSentry", 12); Assert.AreEqual("IronHelmet", sentry.GetPart<LoadoutPart>().Equip); Wear(sentry, "IronHelmet"); sentry.ApplyEffect(new ElectrifiedEffect(1f), Actor, Zone);
            StringAssert.Contains("runs through the " + sentry.GetDisplayName() + "'s iron helmet", Log);
            Wear(Actor, "IronHelmet"); Actor.ApplyEffect(new ElectrifiedEffect(1f)); StringAssert.Contains("The shock runs through your iron helmet.", Log);
            Actor.RemoveEffect<ElectrifiedEffect>(); Wear(Actor, "ChainMail"); Actor.ApplyEffect(new ElectrifiedEffect(1f)); StringAssert.Contains("all the metal you are wearing", Log);
            var bare = Person(); MessageLog.Clear(); bare.ApplyEffect(new ElectrifiedEffect(1f), Actor, Zone); StringAssert.DoesNotContain("runs through", Log);
        }

        // ── shell and liquids ───────────────────────────────────────────

        [TestCase("oil")] [TestCase("brine")] [TestCase("water")]
        public void LiquidsRunOffAShellBreastplate(string liquid)
        {
            Assert.True(Actor.ApplyEffect(new LiquidCoveredEffect(liquid, 9))); Actor.RemoveEffect<LiquidCoveredEffect>(); Actor.RemoveEffect<WetEffect>();
            Wear(Actor, "LeatherArmor", "ShellPlate");
            Assert.False(Actor.ApplyEffect(new LiquidCoveredEffect(liquid, 9))); Assert.False(Actor.HasEffect<LiquidCoveredEffect>()); Assert.False(Actor.HasEffect<WetEffect>());
            StringAssert.Contains("runs off your shell armor", Log);
        }

        [TestCase("acid")] [TestCase("lava")] [TestCase("honey")] [TestCase("pitch")]
        public void WhatCorrodesBurnsOrSticksStaysOnShell_Counter(string liquid)
        { Wear(Actor, "LeatherArmor", "ShellPlate"); Assert.True(Actor.ApplyEffect(new LiquidCoveredEffect(liquid, 9))); Assert.AreEqual(9, Actor.GetEffect<LiquidCoveredEffect>().Amount); }

        [Test] public void LeatherAndIronShedNothing_Counter()
        { Wear(Actor, "LeatherArmor"); Wear(Actor, "IronHelmet"); Assert.True(Actor.ApplyEffect(new LiquidCoveredEffect("oil", 9))); Assert.AreEqual(9, Actor.GetEffect<LiquidCoveredEffect>().Amount); }

        [Test] public void SmallShellPiecesEachTurnAwayAThird()
        {
            void Coat(int left) { Actor.RemoveEffect<LiquidCoveredEffect>(); Actor.ApplyEffect(new LiquidCoveredEffect("oil", 30)); Assert.AreEqual(left, Actor.GetEffect<LiquidCoveredEffect>()?.Amount ?? 0); }
            Coat(30); Wear(Actor, "LeatherCap", "ShellPlate"); Coat(20); Wear(Actor, "LeatherGloves", "ShellPlate"); Coat(10); Wear(Actor, "LeatherBoots", "ShellPlate"); Coat(0);
        }

        [TestCase("Scorpion")] [TestCase("GiantSpider")]
        public void TheCreatureTheShellCameFromStaysDryToo(string blueprint)
        {
            var beast = Place(blueprint, 12); Assert.False(beast.ApplyEffect(new LiquidCoveredEffect("oil", 9), Actor, Zone));
            StringAssert.Contains("Oil runs off the " + beast.GetDisplayName() + "'s shell.", Log);
            Assert.True(beast.ApplyEffect(new LiquidCoveredEffect("acid", 9), Actor, Zone));
            var soft = Person(); Assert.True(soft.ApplyEffect(new LiquidCoveredEffect("oil", 9), Actor, Zone));
        }

        [Test] public void WaterStillPutsOutAFireButDoesNotStayOnShell()
        {
            Wear(Actor, "LeatherArmor", "ShellPlate"); Assert.True(Actor.ApplyEffect(new WetEffect(1f))); var wet = Actor.GetEffect<WetEffect>(); Assert.AreEqual(1f, wet.Moisture);
            wet.OnTurnEnd(Actor); Assert.AreEqual(0, wet.Duration);
            var bare = Person(); bare.ApplyEffect(new WetEffect(1f)); var damp = bare.GetEffect<WetEffect>(); damp.OnTurnEnd(bare); Assert.Greater(damp.Moisture, .9f);
        }

        [Test] public void WadingInShellIsMentionedOnce()
        {
            Wear(Actor, "LeatherArmor", "ShellPlate"); for (int i = 0; i < 4; i++) Actor.ApplyEffect(new LiquidCoveredEffect("water", 9));
            Assert.AreEqual(1, MessageLog.GetRecent(20).Count(m => m.Contains("runs off")));
            Actor.ApplyEffect(new LiquidCoveredEffect("oil", 9)); StringAssert.Contains("Oil runs off", Log);
        }

        [Test] public void APoolDoesNotClaimToHaveCoatedShell()
        {
            Wear(Actor, "LeatherArmor", "ShellPlate"); var pool = Place("OilSlick", 11); Diag.ResetAll();
            var step = GameEvent.New("EntityEnteredCell"); step.SetParameter("Actor", (object)Actor); step.SetParameter("Zone", (object)Zone); pool.FireEvent(step); step.Release();
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            Assert.AreEqual(0, DiagQuery.Apply(new DiagQuery.Filter { Category = "liquid", Kind = "Coated" }).Records.Count);
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "liquid", Kind = "CoatRejected" }).Records.Count);
        }

        // ── choir-iron and spores ───────────────────────────────────────

        sealed class Always : System.Random { public override int Next(int max) => 0; }
        bool Breathe(string gas)
        {
            GasRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/GasDefinitions/" + gas + ".json")));
            GasBloomSporesPart.TestRng = GasFungalSporesPart.TestRng = new Always(); Actor.GetStat("Toughness").BaseValue = 10;
            var cloud = GasFactory.SpawnGas(Zone, 10, 10, gas); Assert.NotNull(cloud);
            Actor.RemoveEffect<BloomedEffect>(); Actor.RemoveEffect<FungalInfectionEffect>(); MessageLog.Clear();
            cloud.Parts.OfType<IObjectGasBehaviorPart>().Single().ApplyGas(Actor, Zone);
            return Actor.HasEffect<BloomedEffect>() || Actor.HasEffect<FungalInfectionEffect>();
        }

        [TestCase("bloom-spores")] [TestCase("fungal-spores")]
        public void SporesFindNoHoldOnChoirIron(string gas)
        {
            Assert.True(Breathe(gas)); Wear(Actor, "IronHelmet"); Assert.True(Breathe(gas), "ordinary iron is no ward");
            foreach (var worn in Pack.GetAllEquipped()) InventorySystem.UnequipItem(Actor, worn);
            Wear(Actor, "IronHelmet", "ChoirIron"); Assert.False(Breathe(gas)); StringAssert.Contains("The spores find no hold on your choir-iron helmet.", Log);
        }

        [Test] public void ItHasToBeWornAndItCuresNothing_Counter()
        {
            Assert.True(Pack.AddObject(Of("IronHelmet", "ChoirIron"))); Assert.True(Breathe("bloom-spores"));
            Wear(Actor, "IronBuckler", "ChoirIron"); Assert.True(Actor.HasEffect<BloomedEffect>());
            var sword = Of("LongSword", "ChoirIron"); foreach (var worn in Pack.GetAllEquipped()) InventorySystem.UnequipItem(Actor, worn);
            Assert.True(Pack.AddObject(sword)); Assert.True(InventorySystem.Equip(Actor, sword)); Assert.True(Breathe("fungal-spores"));
        }

        // ── tepuibone: weight ───────────────────────────────────────────

        (int x, int y) At(Entity who) => Zone.GetEntityPosition(who);
        int Pushed(Entity who, int cells) { int x = At(who).x; Skills.SkillCombatHelpers.TryPush(Actor, who, Zone, cells); return At(who).x - x; }

        [Test] public void EachWornPieceTakesACellOffAnyShove()
        {
            var guard = Person(); Assert.AreEqual(3, Pushed(guard, 3)); Wear(guard, "IronHelmet", "Tepuibone"); Assert.AreEqual(1, Pushed(guard, 2)); StringAssert.DoesNotContain("budge", Log);
            Assert.AreEqual(0, Pushed(guard, 1)); StringAssert.Contains("The " + guard.GetDisplayName() + " does not budge.", Log);
            Wear(guard, "IronBuckler", "Tepuibone"); Assert.AreEqual(1, Pushed(guard, 3)); Assert.AreEqual(0, Pushed(guard, 2));
        }

        [Test] public void OrdinaryIronIsShovedAsBefore_Counter()
        { var guard = Person(); Wear(guard, "IronHelmet"); Wear(guard, "ChainMail"); Assert.AreEqual(2, Pushed(guard, 2)); }

        [Test] public void ItHoldsAgainstDraggingToo()
        {
            var guard = Place("Villager", 14); guard.RemovePart(guard.GetPart<BrainPart>()); foreach (var worn in guard.GetPart<InventoryPart>().GetAllEquipped()) InventorySystem.UnequipItem(guard, worn);
            Assert.True(Skills.SkillCombatHelpers.TryPull(Actor, guard, Zone, 1)); Assert.AreEqual(13, At(guard).x);
            Wear(guard, "IronHelmet", "Tepuibone"); Assert.False(Skills.SkillCombatHelpers.TryPull(Actor, guard, Zone, 1)); Assert.AreEqual(13, At(guard).x);
        }

        [TestCase(false)] [TestCase(true)] public void ARiverwardenCannotHaulIt(bool stone)
        {
            Place("WaterPuddle", 5, 10); var warden = Place("Riverwarden", 9, 10); if (stone) Wear(Actor, "IronHelmet", "Tepuibone"); MessageLog.Clear();
            Actor.ApplyEffect(new GrappledEffect(warden, 0), warden, Zone); int x = At(Actor).x;
            Assert.AreEqual(!stone, warden.GetPart<GrapplePart>().TryAct(Actor, Zone, new Always(), true)); Assert.AreEqual(stone ? x : x - 1, At(Actor).x);
            Assert.True(Actor.HasEffect<GrappledEffect>(), "it still has hold"); if (stone) StringAssert.Contains("You do not budge.", Log);
        }

        [TestCase(false)] [TestCase(true)] public void AHookCannotDragIt(bool stone)
        {
            var hooker = Place("Villager", 14, 10); if (stone) Wear(Actor, "IronBuckler", "Tepuibone"); int x = At(Actor).x;
            Actor.ApplyEffect(new HookedEffect(3, hooker, 100, new System.Random(0)), hooker, Zone); int now = At(Actor).x;
            var end = GameEvent.New("EndTurn"); end.SetParameter("Zone", (object)Zone); Actor.FireEvent(end); end.Release();
            Assert.AreEqual(!stone, At(Actor).x > x, now + " " + At(Actor).x);
        }

        [Test] public void ASlamSendsItLessFar()
        {
            int Slam(params string[] stone)
            {
                var target = Person(); foreach (string piece in stone) Wear(target, piece, "Tepuibone"); Zone.MoveEntity(target, 11, 10);
                var skill = new Skills.Cudgel_Slam(); var ctx = new Skills.SkillEventContext { Attacker = Actor, Zone = Zone, Rng = new System.Random(1), TargetCell = Zone.GetCell(11, 10) };
                Actor.AddPart(skill); skill.OnCommand(ctx); Actor.RemovePart(skill); int x = At(target).x; Zone.RemoveEntity(target); return x - 11;
            }
            Wear(Actor, "Mace"); int plain = Slam(); Assert.AreEqual(3, plain); Assert.AreEqual(2, Slam("IronHelmet")); Assert.AreEqual(1, Slam("IronHelmet", "IronBuckler"));
        }

        [Test] public void AStoneBodyDoesNotBudgeAtAll()
        { var golem = Place("StoneGolem", 12); Assert.AreEqual(0, Pushed(golem, 9)); StringAssert.Contains("does not budge", Log); }

        [Test] public void ItSlowsWhoeverWearsOrWieldsIt()
        {
            int pace = Actor.GetStatValue("Speed"); var helmet = Wear(Actor, "IronHelmet", "Tepuibone"); Assert.AreEqual(pace - 5, Actor.GetStatValue("Speed"));
            Wear(Actor, "Mace", "Tepuibone"); Assert.AreEqual(pace - 10, Actor.GetStatValue("Speed")); Assert.True(InventorySystem.UnequipItem(Actor, helmet)); Assert.AreEqual(pace - 5, Actor.GetStatValue("Speed"));
        }

        // A stationary target with no armour and no answer, struck until a blow lands.
        Entity Dummy() { var who = Person(); who.GetStat("Agility").BaseValue = 1; return who; }
        int Strike(Entity target)
        {
            for (int i = 0; i < 60; i++)
            {
                int hp = target.GetStatValue("Hitpoints"), x = At(target).x;
                CombatSystem.PerformMeleeAttack(Actor, target, Zone, new System.Random(i)); if (target.GetStatValue("Hitpoints") < hp) return At(target).x - x;
            }
            Assert.Fail("never landed"); return 0;
        }

        [TestCase("Mace")] [TestCase("LongSword")] [TestCase("Warhammer")]
        public void AHeavyStoneWeaponKnocksBackWhatItHitsNowAndThen(string blueprint)
        {
            var target = Dummy(); Zone.MoveEntity(target, 11, 10); Wear(Actor, blueprint, "Tepuibone"); Assert.AreEqual(1, Strike(target)); StringAssert.Contains("The blow knocks the " + target.GetDisplayName() + " back.", Log);
            Assert.True(target.HasEffect<FirmFootingEffect>()); Zone.MoveEntity(target, 11, 10); Assert.AreEqual(0, Strike(target), "it is ready for the next one");
            var footing = target.GetEffect<FirmFootingEffect>(); for (int i = 0; i < FirmFootingEffect.Turns; i++) footing.OnTurnEnd(target); Assert.AreEqual(0, footing.Duration);
            target.RemoveEffect<FirmFootingEffect>(); Assert.AreEqual(1, Strike(target));
        }

        [TestCase("Mace", "")] [TestCase("Mace", "ChoirIron")] [TestCase("Dagger", "Tepuibone")] [TestCase("ShortSword", "Tepuibone")]
        public void LightOrOrdinaryWeaponsDoNot_Counter(string blueprint, string with)
        { var target = Dummy(); Zone.MoveEntity(target, 11, 10); Wear(Actor, blueprint, with); Assert.AreEqual(0, Strike(target)); Assert.False(target.HasEffect<FirmFootingEffect>()); }

        [Test] public void AHeavyBlowDoesNotSpoilASkillOrMoveStone()
        {
            var target = Dummy(); Zone.MoveEntity(target, 11, 10); Wear(Actor, "Mace", "Tepuibone"); Strike(target); Assert.AreEqual(2, Pushed(target, 2), "firm footing is for the next blow only");
            var golem = Place("StoneGolem", 9); golem.RemovePart(golem.GetPart<BrainPart>()); golem.GetStat("Hitpoints").Max = 500; golem.GetStat("Hitpoints").BaseValue = 500; Actor.GetStat("Strength").BaseValue = 40;
            Assert.AreEqual(0, Strike(golem)); Assert.False(golem.HasEffect<FirmFootingEffect>());
        }

        // ── iron and the smith ──────────────────────────────────────────

        static readonly string[] Works = { "SilverSand", "CoarseGrit", "CinderpeaOil", Leather, Cord, "RecoveredIronBlank", "KnucklecapWax", "ShalebeanWax", "Bone", "KnitmossPad" };
        InventoryAction[] Improvements(Entity item) => Actions(item).Where(a => a.Command?.StartsWith("ImproveGear|") == true).ToArray();
        Entity Bench(string blueprint, string with)
        {
            Forge(); var knife = Carry("Dagger"); knife.Tags["NoTrade"] = "";
            foreach (string stuff in Works) Stock(stuff, 12);
            var item = Of(blueprint, with); Assert.True(Pack.AddObject(item)); return item;
        }

        [Test] public void AnIronBladeTakesTwoImprovements()
        {
            var sword = Bench("LongSword", ""); int pen = sword.GetPart<MeleeWeaponPart>().PenBonus, hit = sword.GetPart<MeleeWeaponPart>().HitBonus;
            Assert.AreEqual(2, Improvements(sword).Length); StringAssert.Contains("twice", Improvements(sword)[0].Hint);
            Assert.True(Act(sword, "ImproveGear|mod_sharp_melee")); StringAssert.Contains("last", Improvements(sword).Single().Hint);
            Assert.True(Act(sword, "ImproveGear|mod_balanced_melee")); Assert.AreEqual("balanced sharp long sword", sword.GetDisplayName());
            Assert.AreEqual(pen + 1, sword.GetPart<MeleeWeaponPart>().PenBonus); Assert.AreEqual(hit + 1, sword.GetPart<MeleeWeaponPart>().HitBonus);
            Assert.IsEmpty(Improvements(sword)); Assert.False(Act(sword, "ImproveGear|mod_sharp_melee")); Assert.False(Act(sword, "ImproveGear|mod_balanced_melee"));
        }

        [Test] public void AnIronHelmetTakesTwoAndNoMore()
        {
            var helmet = Bench("IronHelmet", ""); int av = helmet.GetPart<ArmorPart>().AV;
            Assert.True(Act(helmet, "ImproveGear|mod_reinforced_plating_armor")); Assert.True(Act(helmet, "ImproveGear|mod_hardened_shell_armor"));
            Assert.AreEqual(av + 3, helmet.GetPart<ArmorPart>().AV); Assert.False(Act(helmet, "ImproveGear|mod_flexweave_armor"));
        }

        [TestCase("LongSword", "ChoirIron")] [TestCase("LongSword", "Tepuibone")] [TestCase("Dagger", "Bone")]
        public void NothingElseTakesMoreThanOne_Counter(string blueprint, string with)
        {
            var item = Bench(blueprint, with); StringAssert.Contains("once", Improvements(item)[0].Hint);
            Assert.True(Act(item, "ImproveGear|mod_balanced_melee")); Assert.IsEmpty(Improvements(item)); Assert.False(Act(item, "ImproveGear|mod_sharp_melee"));
        }

        [Test] public void AMaceCanBeBalancedButNotSharpened()
        { var mace = Bench("Mace", ""); Assert.True(Act(mace, "ImproveGear|mod_balanced_melee")); Assert.False(Act(mace, "ImproveGear|mod_sharp_melee")); }

        // ── words ───────────────────────────────────────────────────────

        [Test] public void ARecipeSaysWhatTheMaterialDoesBeforeItIsMade()
        {
            string For(string blueprint, string with) => PackRecipeEffects.FromBlueprint(Factory, blueprint,
                GearPlan.Create(Factory, TinkerRecipeRegistry.GetAllRecipes().First(r => r.Needs.Count > 0 && GearMaking.IsBuild(r) && r.Blueprint == blueprint), with)).Details;
            StringAssert.Contains("Shock resistance: -15", For("IronHelmet", "")); StringAssert.Contains("improved twice", For("IronHelmet", ""));
            StringAssert.Contains("Shock resistance: -15", For("IronHelmet", "ChoirIron")); StringAssert.Contains("Spores find no hold", For("IronHelmet", "ChoirIron")); StringAssert.DoesNotContain("twice", For("IronHelmet", "ChoirIron"));
            StringAssert.Contains("one step less", For("IronHelmet", "Tepuibone")); StringAssert.Contains("Speed: -5", For("IronHelmet", "Tepuibone")); StringAssert.Contains("shoves what it hits", For("Mace", "Tepuibone")); StringAssert.DoesNotContain("shoves", For("Dagger", "Tepuibone"));
            StringAssert.DoesNotContain("Shock", For("IronHelmet", "Tepuibone")); StringAssert.DoesNotContain("Shock", For("LeatherArmor", "ShellPlate"));
            StringAssert.DoesNotContain("Shock", For("LongSword", "")); StringAssert.DoesNotContain("Spores", For("LongSword", "ChoirIron")); StringAssert.DoesNotContain("twice", For("LeatherArmor", ""));
        }

        [Test] public void ALookSaysWhatItDoes()
        {
            string Look(string blueprint, string with = "") => MaterialBehaviour.Describe(Of(blueprint, with)) ?? "";
            StringAssert.Contains("shocks worse", Look("IronHelmet")); StringAssert.Contains("shocks worse", Look("IronshodBoots")); StringAssert.DoesNotContain("shocks", Look("LongSword"));
            StringAssert.Contains("spores", Look("IronHelmet", "ChoirIron")); StringAssert.Contains("shocks worse", Look("IronHelmet", "ChoirIron"));
            StringAssert.Contains("one step less", Look("IronHelmet", "Tepuibone")); StringAssert.Contains("shove what it hits", Look("Mace", "Tepuibone")); StringAssert.DoesNotContain("shove", Look("Dagger", "Tepuibone"));
            StringAssert.Contains("liquids run off", Look("LeatherCap", "ShellPlate")); StringAssert.DoesNotContain("liquids", Look("LeatherCap"));
            Assert.True(ItemExamineService.TryDescribeEquipmentDetails(Of("ChainMail", ""), out string mail)); StringAssert.Contains("Shock resistance -15", mail);
            Assert.True(ItemExamineService.TryDescribeEquipmentDetails(Of("LeatherArmor", ""), out string hide)); StringAssert.DoesNotContain("Shock", hide);
        }
    }
}
