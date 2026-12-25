using System;
using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    public sealed class ThermalShatterCreditTests : FiftyWorldFixture
    {
        sealed class DeathReceipt : Part
        {
            public override string Name => "DeathReceipt";
            public Entity Killer;
            public Zone Location;
            public int Count;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Died")
                {
                    Count++;
                    Killer = e.GetParameter<Entity>("Killer");
                    Location = e.GetParameter<Zone>("Zone");
                }
                return true;
            }
        }

        [SetUp] public void PrepareCaster()
        {
            Actor.SetStatValue("Level", 4);
            Actor.SetStatValue("Experience", 221);
            for (int x = 10; x <= 13; x++)
                Zone.GetCell(x, 10).IsVisible = Zone.GetCell(x, 10).Explored = true;
            MessageLog.Clear();
        }

        Entity Wight(int hp, out DeathReceipt death)
        {
            var target = Place("IceWight", 13, 10);
            Assert.AreEqual(24, target.GetStat("Hitpoints").Max);
            target.SetStatValue("Hitpoints", hp);
            death = new DeathReceipt();
            target.AddPart(death);
            return target;
        }

        void Cast(CavesOfOoo.Skills.SpellSkillPart skill, string command)
        {
            if (!Actor.HasPart<ActivatedAbilitiesPart>()) Actor.AddPart(new ActivatedAbilitiesPart());
            if (!Actor.HasPart<CavesOfOoo.Skills.SkillsPart>()) Actor.AddPart(new CavesOfOoo.Skills.SkillsPart());
            Assert.True(Actor.GetPart<CavesOfOoo.Skills.SkillsPart>().AddSkill(skill));
            var cast = GameEvent.New(command);
            cast.SetParameter("Zone", (object)Zone);
            // Fix a roll that leaves one point for the material response.
            cast.SetParameter("RNG", (object)new Random(command == "CommandKindle" ? 3 : 0));
            cast.SetParameter("SourceCell", (object)Zone.GetEntityCell(Actor));
            cast.SetParameter("DirectionX", 1);
            cast.SetParameter("DirectionY", 0);
            cast.SetParameter("Range", 5);
            Actor.FireEvent(cast);
            bool handled = cast.Handled;
            cast.Release();
            Assert.True(handled);
        }

        void CheckDeath(Entity victim, DeathReceipt death, Entity killer)
        {
            Assert.True(CombatSystem.IsDeathHandled(victim));
            Assert.AreEqual(1, death.Count);
            Assert.AreSame(killer, death.Killer, "the actual source of the fatal hit");
            Assert.AreSame(Zone, death.Location, "drops and removal need the actual zone");
            Assert.Null(Zone.GetEntityCell(victim));
            Assert.Null(victim.SpatialZone);
            CollectionAssert.DoesNotContain(Zone.GetCell(13, 10).Objects, victim);
            int reward = killer == Actor ? ProgressionCurve.ScaleKillXP(victim.GetStatValue("XPValue"), 4, victim.GetStatValue("Level")) : 0;
            if (killer == Actor) Assert.Greater(reward, 0);
            Assert.AreEqual(221 + reward, Actor.GetStatValue("Experience"));
            CombatSystem.HandleDeath(victim, Actor, Zone);
            Assert.AreEqual(1, death.Count);
            Assert.AreEqual(221 + reward, Actor.GetStatValue("Experience"));
        }

        [TestCase(4)]
        [TestCase(1)]
        public void KindleCanFinishAnIceWightByShockOrByTheBoltItself(int hp)
        {
            var target = Wight(hp, out var death);
            if (!target.HasPart<InventoryPart>()) target.AddPart(new InventoryPart());
            var key = Factory.CreateEntity("IronKey");
            Assert.True(target.GetPart<InventoryPart>().AddObject(key));
            Cast(new CavesOfOoo.Skills.Pyromancy_Kindle(), "CommandKindle");
            string log = string.Join("\n", MessageLog.GetMessages());
            if (hp == 4) Assert.That(log, Does.Contain("for 3 damage"));
            CheckDeath(target, death, Actor);
            Assert.AreEqual((13, 10), Zone.GetEntityPosition(key));
            Assert.That(log, Does.Not.Contain("is killed by something"));
            if (hp == 4)
            {
                Assert.That(log, Does.Contain("1 damage from thermal shock"));
                Assert.Less(log.IndexOf("thermal shock", StringComparison.Ordinal), log.IndexOf("is killed", StringComparison.Ordinal));
            }
            else Assert.That(log, Does.Not.Contain("thermal shock"));
        }

        [Test]
        public void AThermalCrackOnALivingWightCostsSevenAndDoesNotImplyBurning()
        {
            var target = Wight(24, out var death);
            Cast(new CavesOfOoo.Skills.Pyromancy_Kindle(), "CommandKindle");
            Assert.AreEqual(14, target.GetStatValue("Hitpoints"));
            Assert.False(target.HasEffect<BurningEffect>());
            Assert.AreEqual(0, death.Count);
            Assert.AreSame(Zone, target.SpatialZone);
            Assert.AreEqual(221, Actor.GetStatValue("Experience"));
            Assert.That(string.Join("\n", MessageLog.GetMessages()), Does.Contain("7 damage from thermal shock"));
        }

        [Test]
        public void IceLanceCanFinishAGlassScorpionThroughTheFreezeItCauses()
        {
            var target = Place("GlassScorpion", 13, 10);
            var death = new DeathReceipt();
            target.AddPart(death);
            Assert.AreEqual(6, target.GetStatValue("Hitpoints"));
            Cast(new CavesOfOoo.Skills.Cryomancy_IceLance(), "CommandIceLance");
            Assert.That(string.Join("\n", MessageLog.GetMessages()), Does.Contain("for 5 damage"));
            CheckDeath(target, death, Actor);
            Assert.False(target.HasEffect<FrozenEffect>(), "a lethal onset must not install a new effect on the dead");
            Assert.That(string.Join("\n", MessageLog.GetMessages()), Does.Contain("1 damage from freezing"));
        }

        [TestCase(true, false)] [TestCase(false, false)] [TestCase(false, true)]
        public void ACrackCanRemoveItsVictimWithoutGivingTheTravelerSomeoneElsesCredit(bool named, bool hidden)
        {
            var target = Wight(2, out var death);
            var source = named ? Place("MarlbackScrabbler", 11, 10) : null;
            Zone.GetEntityCell(target).IsVisible = !hidden;
            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)600f);
            heat.SetParameter("Zone", (object)Zone);
            if (source != null) heat.SetParameter("Source", (object)source);
            target.FireEventAndRelease(heat);
            CheckDeath(target, death, source);
            string log = string.Join("\n", MessageLog.GetMessages());
            if (hidden) Assert.That(log, Does.Not.Contain("wight").And.Not.Contain("shock").And.Not.Contain("crack"));
            else if (!named) Assert.That(log, Does.Contain("killed by thermal shock"));
        }

        static ThermalPart HeatProbe(Zone zone, int x, int y)
        {
            var receiver = new Entity { ID = "witness", BlueprintName = "receiver" };
            var thermal = new ThermalPart { HeatCapacity = 1f, Temperature = 20f, FlameTemperature = 5000f };
            receiver.AddPart(new RenderPart { RenderLayer = 100 });
            receiver.AddPart(thermal);
            Assert.True(zone.AddEntity(receiver, x, y));
            return thermal;
        }

        [Test]
        public void ADeathCannotEraseTheRestOfTheHeatPulseOrAddItsDropsToThatPulse()
        {
            var source = Place("FieldCampfire", 12, 10);
            var target = Wight(1, out var death);
            var last = HeatProbe(Zone, 13, 10);
            var carried = Factory.CreateEntity("IronKey");
            // Draw above the victim and the last contact. Order determines
            // whether a mutating walk would skip a neighbor and heat the drop.
            carried.GetPart<RenderPart>().RenderLayer = 110;
            if (!carried.HasPart<ThermalPart>()) carried.AddPart(new ThermalPart());
            var thermal = carried.GetPart<ThermalPart>();
            float original = thermal.Temperature;
            if (!target.HasPart<InventoryPart>()) target.AddPart(new InventoryPart());
            Assert.True(target.GetPart<InventoryPart>().AddObject(carried));
            MaterialSimSystem.EmitHeatToAdjacent(source, Zone, 8f * 600f);
            Assert.AreEqual(620f, last.Temperature);
            Assert.AreEqual(original, thermal.Temperature, "the dropped key was not present at impact");
            CheckDeath(target, death, source);
            Assert.AreSame(Zone, carried.SpatialZone);
        }

        [Test]
        public void HeatFromTheImpactStillReachesTheNextCellWhenTheWightIsRemoved()
        {
            Wight(4, out _);
            var adjacent = HeatProbe(Zone, 14, 10);
            Cast(new CavesOfOoo.Skills.Pyromancy_Kindle(), "CommandKindle");
            Assert.AreEqual(27.5f, adjacent.Temperature);
        }

        [Test]
        public void IceLanceStillFreezesWaterUnderAFracture()
        {
            bool loadedHere = !TileReactionSystem.IsInitialized;
            try
            {
                if (loadedHere)
                    TileReactionSystem.Initialize(UnityEngine.Resources.Load<UnityEngine.TextAsset>(
                        "Content/Data/TileReactions/Reactions").text);
                Assert.True(TileReactionSystem.IsInitialized);
                var target = Place("GlassScorpion", 13, 10);
                Zone.TileState.WriteCoating(13, 10, "water", 6);
                Cast(new CavesOfOoo.Skills.Cryomancy_IceLance(), "CommandIceLance");
                Assert.Null(target.SpatialZone);
                Assert.True(Zone.TileState.HasCoating(13, 10, "ice"));
            }
            finally { if (loadedHere) TileReactionSystem.ResetForTests(); }
        }

        [Test]
        public void AFreezeDoesNotCarryTheCastersCreditOnToAnotherTurnOrActor()
        {
            var target = Place("GlassScorpion", 13, 10);
            target.GetPart<ThermalPart>().Temperature = -55f;
            var frozen = new FrozenEffect();
            Assert.True(target.ApplyEffect(frozen, Actor, Zone));
            Assert.AreEqual(5, target.GetStatValue("Hitpoints"));
            Assert.Null(frozen.OnsetSource);
            Assert.True(target.HasEffect<FrozenEffect>());
            Assert.AreEqual(221, Actor.GetStatValue("Experience"));
            target.RemoveEffect<FrozenEffect>();
            target.SetStatValue("Hitpoints", 1);
            var death = new DeathReceipt();
            target.AddPart(death);
            target.ApplyEffect(new FrozenEffect(), null, Zone);
            CheckDeath(target, death, null);
        }

        [Test]
        public void CatastrophicFailureUsesTheActualVictimsCellEvenWithoutAnExplicitZone()
        {
            var target = Wight(24, out var death);
            target.GetPart<MaterialPart>().Brittleness = 0.95f;
            var shock = GameEvent.New("TryShatter");
            shock.SetParameter("Source", (object)Actor);
            target.FireEventAndRelease(shock);
            CheckDeath(target, death, Actor);
        }
    }

    /// <summary>
    /// Phase A coverage: new frost / electricity / acid / vapor primitives
    /// and the MaterialPart field consumers they wire up.
    /// </summary>
    public class MaterialPrimitivesPhaseATests
    {
        [SetUp]
        public void Setup()
        {
            MessageLog.Clear();
        }

        // ========================
        // Helpers
        // ========================

        private Entity CreateEntity(
            string materialID = "Wood",
            float combustibility = 0.7f,
            string tags = "Organic,Flammable",
            float flameTemp = 400f,
            float heatCapacity = 1.0f,
            float volatility = 0f,
            float porosity = 0f,
            float brittleness = 0f,
            float conductivity = 0f,
            float brittleTemp = -100f,
            int hp = 100)
        {
            var e = new Entity();
            e.BlueprintName = "TestObject";
            e.Statistics["Hitpoints"] = new Stat { BaseValue = hp, Max = hp, Owner = e };
            e.AddPart(new RenderPart { DisplayName = "test object" });
            e.AddPart(new MaterialPart
            {
                MaterialID = materialID,
                Combustibility = combustibility,
                MaterialTagsRaw = tags,
                Volatility = volatility,
                Porosity = porosity,
                Brittleness = brittleness,
                Conductivity = conductivity
            });
            e.AddPart(new ThermalPart
            {
                FlameTemperature = flameTemp,
                HeatCapacity = heatCapacity,
                BrittleTemperature = brittleTemp
            });
            return e;
        }

        private Entity CreateCreature(int hp = 100)
        {
            var e = new Entity();
            e.BlueprintName = "TestCreature";
            e.Statistics["Hitpoints"] = new Stat { BaseValue = hp, Max = hp, Owner = e };
            e.Statistics["HP"] = new Stat { BaseValue = hp, Max = hp, Owner = e };
            e.SetTag("Creature");
            e.AddPart(new RenderPart { DisplayName = "test creature" });
            e.AddPart(new MaterialPart
            {
                MaterialID = "Flesh",
                Combustibility = 0.15f,
                MaterialTagsRaw = "Organic"
            });
            e.AddPart(new ThermalPart
            {
                FlameTemperature = 500f,
                HeatCapacity = 2.0f
            });
            return e;
        }

        // ========================
        // FrozenEffect
        // ========================

        [Test]
        public void FrozenEffect_DeepCold_BlocksAction()
        {
            var e = CreateCreature();
            var frozen = new FrozenEffect(cold: 1.0f);
            e.ApplyEffect(frozen);

            Assert.IsFalse(frozen.AllowAction(e),
                "Any positive Cold should block action like stun.");
        }

        [Test]
        public void FrozenEffect_ShallowCold_StillBlocksAction()
        {
            // Historical note: this test originally asserted that Cold=0.3
            // allowed action (the old threshold was Cold > 0.5 blocks). That
            // created a "log says frozen but player can move" UX bug — the
            // partial-thaw window let the player act while the FrozenEffect
            // was still visibly present. The fix is to block at any Cold > 0.
            // See Docs/QUD-PARITY.md / git blame on FrozenEffect.cs for the
            // reproduction log trace.
            var e = CreateCreature();
            var frozen = new FrozenEffect(cold: 0.3f);
            e.ApplyEffect(frozen);

            Assert.IsFalse(frozen.AllowAction(e),
                "Shallow Cold (0.3) must still block — 'effect present' means 'frozen'.");
        }

        [Test]
        public void FrozenEffect_ZeroCold_AllowsAction()
        {
            // Cold == 0 is the natural expiry state — OnTurnEnd sets
            // Duration=0 when this becomes true, so the effect shouldn't
            // still be in _effects by then. But pin the predicate itself.
            var e = CreateCreature();
            var frozen = new FrozenEffect(cold: 1.0f);
            frozen.Cold = 0f;

            Assert.IsTrue(frozen.AllowAction(e),
                "Fully-thawed Cold (0) must allow action.");
        }

        [Test]
        public void FrozenEffect_OnApply_ExtinguishesBurningTarget()
        {
            var e = CreateEntity();
            e.ApplyEffect(new BurningEffect(intensity: 1.0f, rng: new Random(42)));
            Assert.IsTrue(e.HasEffect<BurningEffect>());

            e.ApplyEffect(new FrozenEffect(cold: 1.0f));

            Assert.IsFalse(e.HasEffect<BurningEffect>(),
                "Cold applied to a burning target should extinguish it.");
        }

        [Test]
        public void FrozenEffect_ThawsAboveFreezing()
        {
            var e = CreateEntity();
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 20f; // well above freeze
            var frozen = new FrozenEffect(cold: 1.0f);
            e.ApplyEffect(frozen);
            float coldBefore = frozen.Cold;

            e.FireEvent(GameEvent.New("EndTurn"));

            Assert.Less(frozen.Cold, coldBefore,
                "Frozen should thaw when the owner's temperature is above freezing.");
        }

        [Test]
        public void FrozenEffect_RemovedAtZeroCold()
        {
            var e = CreateEntity();
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 200f; // very warm, fast thaw
            var frozen = new FrozenEffect(cold: 0.02f);
            e.ApplyEffect(frozen);

            for (int i = 0; i < 20; i++)
            {
                e.FireEvent(GameEvent.New("EndTurn"));
                if (!e.HasEffect<FrozenEffect>())
                    break;
            }

            Assert.IsFalse(e.HasEffect<FrozenEffect>(),
                "FrozenEffect should be removed when Cold reaches zero.");
        }

        // ========================
        // ElectrifiedEffect
        // ========================

        [Test]
        public void ElectrifiedEffect_DefaultDuration_IsShort()
        {
            var zap = new ElectrifiedEffect(charge: 1.0f);
            Assert.AreEqual(2, zap.Duration);
        }

        [Test]
        public void ElectrifiedEffect_WetTarget_AmplifiesCharge()
        {
            // The wet-amplifies-shock rule is a CREATURE mechanic (soak
            // the target, then shock it). Through the step-3 door, a wet
            // wooden OBJECT is still not conductive — so this test's
            // subject is tagged Creature, which is what it always modeled.
            var e = CreateEntity();
            e.Tags["Creature"] = "";
            e.ApplyEffect(new WetEffect(moisture: 0.5f));

            var zap = new ElectrifiedEffect(charge: 1.0f);
            e.ApplyEffect(zap);

            Assert.AreEqual(2.0f, zap.Charge, 0.01f,
                "Wet targets should have their charge doubled.");
            Assert.AreEqual(3, zap.Duration,
                "Wet targets should extend duration by 1 turn.");
        }

        [Test]
        public void ElectrifiedEffect_StunsCreatureOnApply()
        {
            var e = CreateCreature();
            e.ApplyEffect(new ElectrifiedEffect(charge: 1.0f));

            Assert.IsTrue(e.HasEffect<StunnedEffect>(),
                "Creature should be stunned by electricity on apply.");
        }

        [Test]
        public void ElectrifiedEffect_NonCreature_NoStun()
        {
            var e = CreateEntity();
            e.ApplyEffect(new ElectrifiedEffect(charge: 1.0f));

            Assert.IsFalse(e.HasEffect<StunnedEffect>(),
                "Non-creature entities should not be stunned by electricity.");
        }

        // ========================
        // AcidicEffect
        // ========================

        [Test]
        public void AcidicEffect_DealsDamageToOrganic()
        {
            var e = CreateCreature();
            e.ApplyEffect(new AcidicEffect(corrosion: 1.0f));
            int hpBefore = e.GetStatValue("Hitpoints");

            e.FireEvent(GameEvent.New("TakeTurn"));

            Assert.Less(e.GetStatValue("Hitpoints"), hpBefore,
                "Acid should damage organic creatures each turn.");
        }

        [Test]
        public void AcidicEffect_DegradesCombustibility()
        {
            var e = CreateEntity(combustibility: 0.7f, tags: "Organic");
            var material = e.GetPart<MaterialPart>();
            float combBefore = material.Combustibility;

            e.ApplyEffect(new AcidicEffect(corrosion: 1.0f));
            e.FireEvent(GameEvent.New("TakeTurn"));

            Assert.Less(material.Combustibility, combBefore,
                "Acid should degrade organic material's combustibility.");
        }

        [Test]
        public void AcidicEffect_SkipsNonOrganic()
        {
            var e = CreateEntity(tags: "Metal");
            var material = e.GetPart<MaterialPart>();
            float combBefore = material.Combustibility;

            e.ApplyEffect(new AcidicEffect(corrosion: 1.0f));
            e.FireEvent(GameEvent.New("TakeTurn"));

            Assert.AreEqual(combBefore, material.Combustibility, 0.01f,
                "Acid should not degrade non-organic materials.");
        }

        [Test]
        public void AcidicEffect_DecaysOverTime()
        {
            var e = CreateEntity(tags: "Organic");
            var acid = new AcidicEffect(corrosion: 0.5f);
            e.ApplyEffect(acid);
            float before = acid.Corrosion;

            e.FireEvent(GameEvent.New("EndTurn"));

            Assert.Less(acid.Corrosion, before,
                "Corrosion should tick down each turn end.");
        }

        // ========================
        // SteamEffect
        // ========================

        [Test]
        public void SteamEffect_DissipatesOverTime()
        {
            var e = CreateEntity();
            var steam = new SteamEffect(density: 1.0f);
            e.ApplyEffect(steam);
            float before = steam.Density;

            e.FireEvent(GameEvent.New("EndTurn"));

            Assert.Less(steam.Density, before,
                "Steam density should decay each turn end.");
        }

        [Test]
        public void SteamEffect_RemovedWhenDensityZero()
        {
            var e = CreateEntity();
            var steam = new SteamEffect(density: 0.05f);
            e.ApplyEffect(steam);

            for (int i = 0; i < 5; i++)
                e.FireEvent(GameEvent.New("EndTurn"));

            Assert.IsFalse(e.HasEffect<SteamEffect>(),
                "SteamEffect should be removed once density reaches zero.");
        }

        // ========================
        // MaterialPart.Volatility → ThermalPart.TryIgnite
        // ========================

        [Test]
        public void Volatility_LowersEffectiveFlameTemperature()
        {
            // Oil-like target: flame temp 400 baseline, volatility 0.5 → effective 350.
            var e = CreateEntity(flameTemp: 400f, volatility: 0.5f);
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 340f;

            // Small heat pulse that would not cross baseline flame temp but does cross effective.
            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)15f);
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            Assert.IsTrue(e.HasEffect<BurningEffect>(),
                "Volatile material should ignite below the nominal flame temperature.");
        }

        [Test]
        public void Volatility_IgnoredWhenZero()
        {
            var e = CreateEntity(flameTemp: 400f, volatility: 0f);
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 340f;

            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)15f);
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            Assert.IsFalse(e.HasEffect<BurningEffect>(),
                "Zero-volatility material should not ignite below nominal flame temp.");
        }

        [Test]
        public void Volatility_BumpsInitialBurnIntensity()
        {
            // Effective flame temp for volatility 0.5 is 400 - 50 = 350.
            var e = CreateEntity(flameTemp: 400f, volatility: 0.5f);
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 340f;

            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)20f);
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            var burn = e.GetEffect<BurningEffect>();
            Assert.IsNotNull(burn);
            Assert.Greater(burn.Intensity, 1.0f,
                "Volatile material should start burning hotter than baseline 1.0.");
        }

        // ========================
        // MaterialPart.Porosity → WetEffect
        // ========================

        [Test]
        public void Porosity_ScalesMoistureAbsorptionOnApply()
        {
            var e = CreateEntity(porosity: 0.6f);
            var wet = new WetEffect(moisture: 0.5f);
            e.ApplyEffect(wet);

            Assert.Greater(wet.Moisture, 0.5f,
                "Porous material should absorb more moisture than raw input.");
            Assert.LessOrEqual(wet.Moisture, 1.0f,
                "Moisture absorption should still cap at 1.0.");
        }

        [Test]
        public void Porosity_SlowsEvaporation()
        {
            var dry = CreateEntity(porosity: 0f);
            var porous = CreateEntity(porosity: 1.0f);

            // Start both at matched moisture at neutral temperature (slow evaporation path).
            var dryWet = new WetEffect(moisture: 0.5f);
            var porousWet = new WetEffect(moisture: 0.5f);
            dry.ApplyEffect(dryWet);
            porous.ApplyEffect(porousWet);
            // Porosity may have bumped porous moisture up — re-floor for apples-to-apples.
            porousWet.Moisture = 0.5f;

            dry.FireEvent(GameEvent.New("EndTurn"));
            porous.FireEvent(GameEvent.New("EndTurn"));

            Assert.Greater(porousWet.Moisture, dryWet.Moisture,
                "Porous material should retain more moisture than dry material after one tick.");
        }

        // ========================
        // ThermalPart crossings
        // ========================

        [Test]
        public void ThermalPart_FreezeCrossing_AppliesFrozenEffect()
        {
            var e = CreateEntity();
            var thermal = e.GetPart<ThermalPart>();
            thermal.FreezeTemperature = 0f;
            thermal.Temperature = 20f;

            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)(-50f));
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            Assert.IsTrue(e.HasEffect<FrozenEffect>(),
                "Crossing FreezeTemperature downward should apply FrozenEffect.");
        }

        [Test]
        public void ThermalPart_VaporCrossing_RemovesWetEffect()
        {
            var e = CreateEntity(heatCapacity: 1.0f);
            var thermal = e.GetPart<ThermalPart>();
            thermal.VaporTemperature = 500f;
            thermal.Temperature = 400f;
            e.ApplyEffect(new WetEffect(moisture: 0.5f));

            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)200f); // pushes temp to 600, past 500 vapor
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            Assert.IsFalse(e.HasEffect<WetEffect>(),
                "Crossing VaporTemperature should boil off WetEffect.");
        }

        [Test]
        public void ThermalPart_ThermalShock_FiresTryShatterOnBrittle()
        {
            var e = CreateEntity(brittleness: 0.9f, hp: 100);
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 25f;
            int hpBefore = e.GetStatValue("Hitpoints");

            // Direct hit of 500 joules with heat capacity 1.0 → delta = 500 > 200 shock threshold.
            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)500f);
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            Assert.Less(e.GetStatValue("Hitpoints"), hpBefore,
                "Brittle material should take damage from thermal shock.");
        }

        [Test]
        public void ThermalPart_ThermalShock_IgnoresNonBrittle()
        {
            var e = CreateEntity(brittleness: 0f, hp: 100);
            var thermal = e.GetPart<ThermalPart>();
            thermal.Temperature = 25f;
            int hpBefore = e.GetStatValue("Hitpoints");

            var heat = GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules", (object)500f);
            heat.SetParameter("Radiant", (object)false);
            e.FireEvent(heat);
            heat.Release();

            Assert.AreEqual(hpBefore, e.GetStatValue("Hitpoints"),
                "Non-brittle material should ignore thermal shock.");
        }

        // ========================
        // MaterialPart.TryShatter
        // ========================

        [Test]
        public void TryShatter_HighBrittleness_DestroysEntity()
        {
            var e = CreateEntity(brittleness: 1.0f, hp: 50);

            var shatter = GameEvent.New("TryShatter");
            e.FireEvent(shatter);
            shatter.Release();

            Assert.LessOrEqual(e.GetStatValue("Hitpoints"), 0,
                "Brittleness 1.0 should reduce the entity's HP to zero.");
        }

        [Test]
        public void TryShatter_LowBrittleness_Cancelled()
        {
            var e = CreateEntity(brittleness: 0.2f, hp: 50);

            var shatter = GameEvent.New("TryShatter");
            e.FireEvent(shatter);
            bool cancelled = shatter.GetParameter<bool>("Cancelled");
            shatter.Release();

            Assert.IsTrue(cancelled,
                "Low brittleness should cancel the shatter attempt.");
            Assert.AreEqual(50, e.GetStatValue("Hitpoints"),
                "HP should be unchanged when shatter is cancelled.");
        }

        // ========================
        // MaterialPart.TryChainElectricity → Conductivity consumer
        // ========================

        [Test]
        public void TryChainElectricity_ConductorPropagatesToNeighbor()
        {
            var zone = new Zone("TestZone");

            var source = CreateEntity(tags: "Metal", conductivity: 90f);
            var neighbor = CreateEntity(tags: "Metal", conductivity: 90f);
            zone.AddEntity(source, 40, 12);
            zone.AddEntity(neighbor, 41, 12);

            source.ApplyEffect(new ElectrifiedEffect(charge: 1.0f), null, zone);

            var chain = GameEvent.New("TryChainElectricity");
            chain.SetParameter("Zone", (object)zone);
            chain.SetParameter("Source", (object)source);
            chain.SetParameter("Charge", (object)1.0f);
            source.FireEvent(chain);
            chain.Release();

            Assert.IsTrue(neighbor.HasEffect<ElectrifiedEffect>(),
                "Conductive neighbor should receive ElectrifiedEffect via chain propagation.");
        }

        [Test]
        public void TryChainElectricity_NonConductorDoesNotChain()
        {
            var zone = new Zone("TestZone");

            // Source is metal, neighbor is plain wood — no chain.
            var source = CreateEntity(tags: "Metal", conductivity: 90f);
            var neighbor = CreateEntity(tags: "Organic", conductivity: 0f);
            zone.AddEntity(source, 40, 12);
            zone.AddEntity(neighbor, 41, 12);

            var chain = GameEvent.New("TryChainElectricity");
            chain.SetParameter("Zone", (object)zone);
            chain.SetParameter("Source", (object)source);
            chain.SetParameter("Charge", (object)1.0f);
            source.FireEvent(chain);
            chain.Release();

            Assert.IsFalse(neighbor.HasEffect<ElectrifiedEffect>(),
                "Non-conductive neighbor should not pick up electricity.");
        }
    }
}
