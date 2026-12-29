using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [Test]
        public void HumanFireChecksActualAnatomyAndRejectsDefaultAnimalBodies()
        {
            using var f = new MeleeFixture();
            foreach (var name in new[] { "Villager", "Warden", "Innkeeper", "Scribe", "Arcanist",
                "CatacombWarden", "DesertBandit", "RuneCultist" })
                Assert.True(DeathArt.CanActOutFire(f.Factory.CreateEntity(name)),name);
            foreach (var name in new[] { "CaveBear", "GiantSpider", "BloomedHound", "StoneGolem", "SporeShambler" })
                Assert.False(DeathArt.CanActOutFire(f.Factory.CreateEntity(name)),name);
            Assert.True(DeathArt.CanActOutFire(f.Player));
            var actor = f.SpawnResident();
            actor.Properties["Anatomy"] = "Quadruped";
            Assert.False(DeathArt.CanActOutFire(actor));
            actor.Properties["Anatomy"] = "Humanoid";
            Assert.True(DeathArt.CanActOutFire(actor));
            var anatomy = actor.GetPart<Body>();
            Assert.True(anatomy.Dismember(anatomy.GetPartByType("Hand"),f.Zone));
            Assert.False(DeathArt.CanActOutFire(actor));
        }

        [Test]
        public void HumanFireShufflesFivePerformancesAndTheOriginalWithoutAffectingOrdinaryDeaths()
        {
            var choices = new DeathVariants(201);
            var replay = new DeathVariants(201);
            var ordinary = new DeathVariants(201);
            PyreTake? last = null;
            for (int i=0; i<12; ++i)
            {
                var seen = new HashSet<PyreTake>();
                for (int j=0; j<6; ++j)
                {
                    var take = choices.NextHumanFire();
                    Assert.AreNotEqual(last,take);
                    Assert.True(seen.Add(take));
                    last = take;
                    Assert.AreEqual(ordinary.Next(DeathStyle.Burn),choices.Next(DeathStyle.Burn));
                    Assert.AreEqual(replay.NextHumanFire(),take);
                }
                CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(PyreTake)),seen);
            }
        }

        [TestCase("Burning")]
        [TestCase("Heat")]
        [TestCase("Fire")]
        public void UnscriptedFireDeathsUseAllFivePosesAndTheirSourceInGame(string cause)
        {
            using var f = new MeleeFixture();
            var seen = new List<string>();
            for (int i = 0; i < 6; ++i)
            {
                var target = f.SpawnResident();
                target.SetTag("NoXP");
                target.GetPart<CorpsePart>().CorpseChance = 0;
                if (cause == "Burning")
                {
                    target.GetStat("Hitpoints").BaseValue = 1;
                    if (!target.HasPart<StatusEffectsPart>()) target.AddPart(new StatusEffectsPart());
                    var burn = new BurningEffect(3f, rng: new System.Random(5));
                    Assert.True(target.ApplyEffect(burn));
                    var turn = GameEvent.New("BeginTakeAction");
                    turn.SetParameter("Zone", (object)f.Zone);
                    try { burn.OnTurnStart(target, turn); }
                    finally { turn.Release(); }
                }
                else CombatSystem.ApplyDamage(target, 90, cause, null, f.Zone);
                f.Tick(.03f);
                Assert.NotNull(FallingBody(f));
                string pose = FallingBody(f).sprite.texture.name;
                seen.Add(pose.StartsWith("Falling body Burn ") ? "Falling body Burn" : pose);
                f.Tick(2.6f);
                Assert.Null(FallingBody(f));
            }
            CollectionAssert.AreEquivalent(new[] {
                "Falling body BlindReach", "Falling body HoldFast", "Falling body Smother",
                "Falling body AshCrawl", "Falling body AshSweep",
                cause == "Burning" ? "Falling body SlowWick" : "Falling body Burn"
            }, seen);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void FatalFireOnAResidentLeavesARealCorpseAndFinishesWithoutTurns(int take)
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.SetIntProperty("DeathAnimationTake",take);
            var sword = f.EquipWeapon("FlamingSword");
            var damage = new Damage(90);
            damage.AddAttributes(sword.GetPart<MeleeWeaponPart>().Attributes);
            var previous = CorpsePart.Factory;
            var spawner = target.GetPart<CorpsePart>();
            spawner.CorpseChance = 100;
            int tick = WorldClock.CurrentTick;
            try
            {
                CorpsePart.Factory = f.Factory;
                CombatSystem.ApplyDamageAndGetAmount(target,damage,f.Player,f.Zone,strikingWeapon:sword);
            }
            finally { CorpsePart.Factory = previous; }
            var corpse = spawner.CreatedCorpse;
            Assert.True(AnimatedEntityRenderer.HasGroundPose(corpse));
            string pose = corpse.GetProperty(DeathArt.RestKey);
            Assert.NotNull(DeathArt.RestingFrame(pose));
            f.Tick(.03f);
            Assert.AreEqual("Falling body "+(PyreTake)take,FallingBody(f).sprite.texture.name);
            float duration = take == (int)PyreTake.AshSweep ? .925f : 2.5f;
            f.Tick(duration - .01f);
            Assert.NotNull(FallingBody(f));
            f.Tick(.02f);
            Assert.Null(FallingBody(f));
            Assert.AreEqual(1, GroundCount(f, "Fallen body"));
            Assert.AreEqual(tick,WorldClock.CurrentTick);
            Assert.AreEqual(pose,corpse.GetProperty(DeathArt.RestKey));
        }

        static bool HasIgnition(SpriteRenderer plane) => plane &&
            System.Array.Exists(plane.sprite.texture.GetPixels32(), p => p.a == 255 && p.r == 255 &&
                (p.g == 187 && p.b == 57 || p.g == 239 && p.b == 179));

        [TestCase("FlamingSword")]
        [TestCase("EmberSpear")]
        public void AshSweepIgnitesWhileTheWeaponIsStillInContact(string blueprint)
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.SetIntProperty("DeathAnimationTake", (int)PyreTake.AshSweep);
            var weapon = f.EquipWeapon(blueprint);
            var visual = ToolFieldGuide.ResolveMeleeWeapon(weapon);
            var damage = new Damage(90);
            damage.AddAttributes(weapon.GetPart<MeleeWeaponPart>().Attributes);
            damage.AddAttribute("Melee");
            EntityVisualHooks.EmitAttack(f.Player, target, f.Zone);
            CombatSystem.ApplyDamageAndGetAmount(target, damage, f.Player, f.Zone, strikingWeapon: weapon);
            f.Frame();
            f.Tick(SecondsAt(visual, visual.Contact) - .001f);
            Assert.Null(FallingBody(f), "Ignited during windup");
            f.Tick(.002f);
            Assert.True(f.Actors.IsMeleeSwingActive);
            Assert.True(HasIgnition(FallingBody(f)), "No heat on the first frame of contact");
        }

        // Measure the opaque silhouette on the world pixel grid. Wisps,
        // palette changes or a single brief flash cannot carry the pose.
        [TestCase(-1)]
        [TestCase(1)]
        public void HumanFireGesturesReadInBothDirections(int side)
        {
            var plane = new GameObject("Gesture", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(10, 20, TextureFormat.RGBA32, false);
            var pixels = new Color32[200];
            System.Array.Fill(pixels, new Color32(145, 182, 81, 255));
            // A blue patch follows the head through charring. Unlike the
            // highest opaque row, it can't be a flame or a rotated corner.
            for (int y = 16; y < 20; ++y)
                for (int x = 3; x <= 6; ++x)
                    pixels[10 * y + x] = new Color32(22, 78, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 10, 20), new Vector2(.5f, 0), 16);
            try
            {
                using var art = new DeathArt(plane);
                Assert.True(art.Prepare(sprite, side < 0, DeathStyle.Burn, side, 0x981521,
                    loreTake: (int)PyreTake.BlindReach, fire: FireFinish.SlowWick, humanFire: true));

                // Track how much of the blue forehead is covered, plus
                // the warm fingertips on either side of the brow.
                (int blue, int tips, int span, int front) Pose(float t)
                {
                    art.Paint(t * art.Duration);
                    var frame = plane.sprite.texture;
                    var data = frame.GetPixels32();
                    int front = 0, count = 0, tips = 0, left = frame.width, right = 0;
                    for (int i = 0; i < data.Length; i++)
                    {
                        var p = data[i];
                        if (p.a != 255) continue;
                        int x = i % frame.width;
                        front = Mathf.Max(front, side * (x - frame.width / 2));
                        if (p.r > 235 && p.g > 165 && p.b > 110 && p.b < 155)
                        {
                            left = Mathf.Min(left, x);
                            right = Mathf.Max(right, x);
                            tips++;
                        }
                        if (p.b <= p.r + 20 || p.b <= p.g + 20) continue;
                        count++;
                    }
                    return (count, tips, right - left, front);
                }

                var idle = Pose(0);
                Assert.Positive(idle.blue);
                foreach (float t in new[] { .23f, .33f, .54f, .64f })
                {
                    var cover = Pose(t);
                    Assert.Less(cover.blue, idle.blue * .7f, "Face still visible at " + t);
                    Assert.GreaterOrEqual(cover.tips, 4, "Missing fingers at " + t);
                    Assert.GreaterOrEqual(cover.span, 3, "Palms merged at " + t);
                    if (t < .5f)
                        Assert.Less(cover.front - idle.front, 7, "Arm still reaching at " + t);
                }
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(plane.gameObject);
            }
        }

        [TestCase(-1, false)]
        [TestCase(-1, true)]
        [TestCase(1, false)]
        [TestCase(1, true)]
        public void AshSweepTravelsScreenLeftToRightAndDropsAshIntoAPile(int side, bool flip)
        {
            var plane = new GameObject("Ash", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(12, 20, TextureFormat.RGBA32, false);
            var pixels = new Color32[240];
            // A wide green torso on narrow legs leaves empty space below
            // each arm. Falling ash should cross that space before landing.
            for (int i = 0; i < pixels.Length; i++)
                if (i / 12 >= 10 || i % 12 >= 4 && i % 12 < 8)
                    pixels[i] = new Color32(30, 240, 70, 255);
            // One blue eye on the last side to burn, even when flipped.
            pixels[16 * 12 + (flip ? 2 : 9)] = new Color32(30, 70, 240, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 12, 20), new Vector2(.5f, 0), 16);
            try
            {
                using var art = new DeathArt(plane);
                Assert.True(art.Prepare(sprite, flip, DeathStyle.Burn, side, 0x981521,
                    loreTake: (int)PyreTake.AshSweep, fire: FireFinish.SlowWick, humanFire: true));
                var view = plane.sprite;
                var pivot = Vector2Int.RoundToInt(view.pivot);
                int width = view.texture.width;
                // The right edge is still intact through both contractions.
                // Follow its original green pixels, excluding sparks and ash.
                (int foot, int hip, int head, int top) Posture(float seconds, bool beforeContact = false)
                {
                    art.Paint(seconds, beforeContact);
                    var data = view.texture.GetPixels32();
                    Assert.IsTrue(System.Array.Exists(data, p => p.b == 240 && p.a == 255),
                        "The eye vanished before the fire reached it at " + seconds);
                    int foot = -width, hip = -width, head = -width, top = 0;
                    for (int i = 0; i < data.Length; ++i)
                    {
                        var p = data[i];
                        if (p.a < 128 || p.g <= p.r + 60 || p.g <= p.b + 60) continue;
                        int x = i % width - pivot.x;
                        int y = i / width - pivot.y;
                        if (y == 0) foot = Mathf.Max(foot, x);
                        if (y == 7) hip = Mathf.Max(hip, x);
                        if (y >= 16) head = Mathf.Max(head, x);
                        top = Mathf.Max(top, y);
                    }
                    return (foot, hip, head, top);
                }

                Assert.AreEqual(.925f, art.Duration);
                var idle = Posture(0, beforeContact: true);
                Assert.False(HasIgnition(plane), "Scorch during projectile flight");
                var kick = Posture(0);
                Assert.True(HasIgnition(plane), "First pose must already be burning");
                var brace = Posture(.07f);
                var dip = Posture(.26f);
                Assert.AreEqual(2, kick.head - idle.head, "Short lateral jolt");
                Assert.AreEqual(1, brace.head - idle.head, "Half release");
                Assert.AreEqual(brace, Posture(.22f), "Hold still between jolts");
                Assert.AreEqual(brace.head, dip.head, "Second jolt is vertical");
                Assert.AreEqual(2, brace.top - dip.top);
                Assert.AreEqual(dip.top + 1, Posture(.295f).top, "Release into a hunch");
                for (int frame = 0; frame <= 7; ++frame)
                {
                    var pose = Posture(frame / 30f);
                    Assert.AreEqual(idle.foot, pose.foot, "Foot slid at frame " + frame);
                    Assert.AreEqual(idle.hip, pose.hip, "Hip swayed at frame " + frame);
                }

                (int left, int right, int falling, int ground, int high) Measure(float t, bool beforeContact = false)
                {
                    art.Paint(t * art.Duration, beforeContact);
                    var data = view.texture.GetPixels32();
                    int left = 0, right = 0, falling = 0, ground = 0, high = 0;
                    for (int i = 0; i < data.Length; ++i)
                    {
                        var p = data[i];
                        if (p.a < 128) continue;
                        int x = i % width - pivot.x;
                        int y = i / width - pivot.y;
                        if (p.g > p.r + 60 && p.g > p.b + 60)
                        {
                            if (x < 0) ++left;
                            else ++right;
                        }
                        else if (x < -2 && y >= 5 && y < 10) ++falling;
                        if (y >= 6) ++high;
                        else if (y >= -2) ++ground;
                    }
                    return (left, right, falling, ground, high);
                }

                var start = Measure(0, beforeContact: true);
                var early = Measure(.14f);
                Assert.Less(early.left, start.left * .85f);
                Assert.Greater(early.right, start.right * .75f);
                var middle = Measure(.36f);
                Assert.Less(middle.left, early.left * .5f);
                Assert.Greater(middle.right, start.right * .25f);
                var halfway = view.texture.GetPixels32();
                var burnt = Measure(.51f / art.Duration);
                Assert.Zero(burnt.left + burnt.right, "Scorch should have crossed the body by half a second");
                Assert.Positive(burnt.high, "Ash should still be falling");

                int crossing = 0;
                for (int i = 4; i <= 12; ++i)
                    crossing += Measure(i * .05f).falling;
                Assert.Greater(crossing, 2, "Ash did not fall through the gap under the left arm");
                var pile = Measure(.96f);
                Assert.Zero(pile.left + pile.right, "The original sprite survived the burn");
                Assert.Zero(pile.high, "Debris still suspended above the pile");
                Assert.Greater(pile.ground, 8, "No ash at the feet");
                var rest = view.texture.GetPixels32();
                art.Paint(art.Duration);
                CollectionAssert.AreEqual(rest, view.texture.GetPixels32());
                art.Paint(.36f * art.Duration);
                CollectionAssert.AreEqual(halfway, view.texture.GetPixels32(), "Ash depends on playback order");
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(plane.gameObject);
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void HumanFireReusesTheSpriteAtBothDensitiesAndResetsOnTheNextVictim(int direction)
        {
            var view = new GameObject("Pyre",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var regular = DeathTestAnimal(1);
            var twice = DeathTestAnimal(2);
            try
            {
                using var art = new DeathArt(view);
                var silhouettes = new List<HashSet<int>>();
                var poses = new HashSet<string>();
                foreach (var take in new[] { 1,2,3,4,5 })
                {
                    bool Prepare(Sprite sprite,bool human) =>
                        art.Prepare(sprite,direction < 0,DeathStyle.Burn,direction,0xa91916,loreTake:take,
                            fire:FireFinish.SlowWick,humanFire:human);
                    Assert.True(Prepare(regular,true));
                    var pose = art.RestingPixels();
                    Assert.True(poses.Add(pose));
                    var shape = DeathSilhouettes(art,view);
                    foreach (var other in silhouettes) Assert.False(other.SetEquals(shape));
                    silhouettes.Add(shape);
                    Assert.True(Prepare(twice,true));
                    Assert.True(shape.SetEquals(DeathSilhouettes(art,view)));
                    Assert.AreEqual(pose,art.RestingPixels());
                    art.Paint(art.Duration*.98f);
                    var last = view.sprite.texture.GetPixels32();
                    art.Paint(art.Duration);
                    CollectionAssert.AreEqual(last,view.sprite.texture.GetPixels32(),"Unsettled take "+take);
                    var decoded = DeathArt.RestingFrame(pose);
                    Assert.AreEqual(System.Array.FindAll(last, p => p.a >= 128).Length,
                        System.Array.FindAll(decoded, p => p.a >= 128).Length, "Clipped corpse for take "+take);
                    Assert.True(Prepare(regular,false));
                    Assert.AreEqual("Falling body SlowWick",view.sprite.texture.name);
                    Assert.AreEqual(2.1f,art.Duration);
                }
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(regular.texture);
                Object.DestroyImmediate(regular);
                Object.DestroyImmediate(twice.texture);
                Object.DestroyImmediate(twice);
            }
        }
    }
}
