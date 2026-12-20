using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    [TestFixture]
    public sealed class MeleeWeaponSwingAnimationTests
    {
        const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // Keep the expected speed independent of production constants so applying
        // the multiplier a second time in the animation clock cannot go unnoticed.
        static float PlaybackSeconds(float authoredSeconds) => authoredSeconds / .70f;
        const float ExpectedHatchetWindupRate = 3f;
        const float ExpectedHatchetHoldWindups = 1.2f;
        static float SecondsAt(ToolFieldGuide.MeleeWeaponVisual v, float pose)
        {
            if (v.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet)
                pose = Mathf.Min(pose, v.Contact) / ExpectedHatchetWindupRate + Mathf.Max(0f, pose - v.Contact);
            return pose * v.Duration;
        }

        static float ExtraLodgedSeconds(ToolFieldGuide.MeleeWeaponVisual v)
            => v.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet
                ? ExpectedHatchetHoldWindups * SecondsAt(v, v.Contact) - .085f * v.Duration : 0;

        static float AuthoredSeconds(ToolFieldGuide.MeleeWeaponVisual visual) => visual.Motion switch
        {
            ToolFieldGuide.MeleeMotion.QuickJab when visual.Geometry == ToolFieldGuide.MeleeGeometry.Dagger => .350f,
            ToolFieldGuide.MeleeMotion.QuickJab => .300f,
            ToolFieldGuide.MeleeMotion.BladeArc => .370f,
            ToolFieldGuide.MeleeMotion.HeavyCleave => .610f,
            ToolFieldGuide.MeleeMotion.AxeChop => .600f,
            ToolFieldGuide.MeleeMotion.SpearThrust => .380f,
            ToolFieldGuide.MeleeMotion.PolearmSweep => .440f,
            ToolFieldGuide.MeleeMotion.BluntSwing => .390f,
            ToolFieldGuide.MeleeMotion.HammerSmash => .610f,
            ToolFieldGuide.MeleeMotion.UnarmedStrike => .320f,
            _ => throw new ArgumentOutOfRangeException(nameof(visual))
        };

        static float ThrustDepth(object art) => ReadField<float>(art, "thrustDepth");
        static float LodgeDepth(object art) => ReadField<float>(art, "lodgeDepth");

        static readonly string[] AllConcreteMeleeWeapons =
        {
            "AcidicDagger", "Battleaxe", "BreacherCleaver", "ChoirSpine", "Claymore",
            "CounterweightMaul", "CryoLance", "Cudgel", "CurationSaltRake", "Dagger",
            "DissolutionMaul", "EchoKnife", "EmberSpear", "FirstRootGlaive", "FlamingSword",
            "ForgedWeapon", "FrozenCutlassPerch", "GlassblownStiletto", "Greatsword", "Hatchet",
            "IceSword", "LoanerDagger", "LoanerLongsword", "LoanerSpear", "LongSword",
            "Mace", "OldWorldPipe", "PalimpsestBlade", "SeveranceEdge", "ShortSword",
            "Spear", "Sporeblade", "TemperedLongSword", "TemporalShard", "ThunderHammer",
            "VenomDagger", "Warhammer",
        };

        [Test]
        public void EveryBlueprintMeleeWeaponResolvesToDistinctValidAnimationAndRendersPixels()
        {
            using var scope = new DensityLootTestScope();
            var goBack = new GameObject("MeleeStudyBack", typeof(SpriteRenderer));
            var goFront = new GameObject("MeleeStudyFront", typeof(SpriteRenderer));
            ToolFieldGuide.MeleeStudyCanvas study = null;
            try
            {
                var srBack = goBack.GetComponent<SpriteRenderer>();
                var srFront = goFront.GetComponent<SpriteRenderer>();
                study = new ToolFieldGuide.MeleeStudyCanvas(srBack, srFront);

                // Check unarmed + every concrete equippable melee weapon in Objects.json
                var visuals = new List<ToolFieldGuide.MeleeWeaponVisual>
                {
                    ToolFieldGuide.ResolveMeleeWeapon(null)
                };

                foreach (string bp in AllConcreteMeleeWeapons)
                {
                    var weapon = scope.Factory.CreateEntity(bp);
                    Assert.NotNull(weapon, $"Blueprint failed to instantiate: {bp}");
                    var vis = ToolFieldGuide.ResolveMeleeWeapon(weapon);
                    Assert.AreEqual(bp, vis.Key);
                    Assert.Greater(vis.Length, 5f, $"Invalid length for {bp}");
                    Assert.That(vis.Duration, Is.InRange(PlaybackSeconds(.22f), PlaybackSeconds(.61f)),
                        $"Duration outside the authored combat range for {bp}");
                    visuals.Add(vis);
                }

                // Spot-check signature weapons keep their bespoke geometry/element/motion
                Assert.AreEqual(ToolFieldGuide.MeleeGeometry.FishCutlass, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("FrozenCutlassPerch")).Geometry);
                Assert.AreEqual(ToolFieldGuide.MeleeElement.Lightning, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("ThunderHammer")).Element);
                Assert.AreEqual(ToolFieldGuide.MeleeMotion.PolearmSweep, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("FirstRootGlaive")).Motion);
                Assert.AreEqual(ToolFieldGuide.MeleeGeometry.Lance, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("CryoLance")).Geometry);
                Assert.AreEqual(ToolFieldGuide.MeleeElement.Sonic, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("EchoKnife")).Element);
                Assert.AreEqual(ToolFieldGuide.MeleeGeometry.SaltRake, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("CurationSaltRake")).Geometry);
                Assert.AreEqual(ToolFieldGuide.MeleeGeometry.Pipe, ToolFieldGuide.ResolveMeleeWeapon(scope.Factory.CreateEntity("OldWorldPipe")).Geometry);

                // Compare both wrists in sheet pixels against the same target. A palette
                // or weapon swap alone should never count as a new movement.
                var art = ReadField<object>(study, "_art");
                Vector2Int Wrist(string name) => Vector2Int.RoundToInt(ReadField<Vector2>(art, name));
                var motions = new HashSet<ToolFieldGuide.MeleeMotion>();
                var paths = new HashSet<((Vector2Int, Vector2Int), (Vector2Int, Vector2Int))>();
                var frontTex = study.FrontTexture;
                foreach (var vis in visuals)
                {
                    Assert.That(vis.Duration, Is.EqualTo(PlaybackSeconds(AuthoredSeconds(vis))).Within(.0001f),
                        $"{vis.Key} must play at 70% of its authored speed");
                    // Axe chops have separate coverage, including the one-armed hatchet rig.
                    bool compare = vis.Motion != ToolFieldGuide.MeleeMotion.AxeChop && motions.Add(vis.Motion);
                    (Vector2Int, Vector2Int) Sample(float u)
                    {
                        study.RenderFrame(92, 54, vis, u);
                        if (vis.Geometry != ToolFieldGuide.MeleeGeometry.Dagger && vis.Motion != ToolFieldGuide.MeleeMotion.SpearThrust)
                            Assert.That(ThrustDepth(art), Is.Zero, $"{vis.Key} inherited a previous thrust");
                        if (vis.Motion is not (ToolFieldGuide.MeleeMotion.AxeChop or ToolFieldGuide.MeleeMotion.HeavyCleave
                                or ToolFieldGuide.MeleeMotion.HammerSmash))
                            Assert.That(LodgeDepth(art), Is.Zero, $"{vis.Key} inherited a previous overhead impact");
                        var px = frontTex.GetPixels32();
                        int opaque = 0;
                        for (int i = 0; i < px.Length; i++)
                            if (px[i].a > 0) opaque++;
                        Assert.Greater(opaque, 12, $"Weapon {vis.Key} drew too few pixels at u={u:F2}");
                        return compare ? (Wrist("meleeHand"), Wrist("farHand")) : default;
                    }

                    var load = Sample(.16f);
                    Sample(vis.Contact);
                    var follow = Sample(.72f);
                    if (compare)
                        Assert.IsTrue(paths.Add((load, follow)), $"{vis.Motion} duplicates another style's wind-up and follow-through");
                }
                Assert.AreEqual(8, motions.Count);
            }
            finally
            {
                study?.Dispose();
                Object.DestroyImmediate(goBack);
                Object.DestroyImmediate(goFront);
            }
        }

        [TestCase("Dagger", 1, 0)]
        [TestCase("FlamingSword", -1, 0)]
        [TestCase("FrozenCutlassPerch", 0, -1)]
        [TestCase("Greatsword", 1, 1)]
        [TestCase("Mace", -1, -1)]
        [TestCase("ThunderHammer", 0, 1)]
        [TestCase("CryoLance", 1, -1)]
        [TestCase("FirstRootGlaive", -1, 1)]
        [TestCase("Battleaxe", 1, 0)]
        [TestCase("Hatchet", 1, 0)]
        [TestCase("Hatchet", -1, 0)]
        [TestCase(null, 1, 0)]
        public void LivePlayerMeleeAttackPlaysWeaponSwingInAllDirectionsAndRecoversCleanly(string weaponBlueprint, int dx, int dy)
        {
            using var f = new MeleeFixture();
            var weapon = weaponBlueprint != null ? f.EquipWeapon(weaponBlueprint) : null;
            var visual = ToolFieldGuide.ResolveMeleeWeapon(weapon);
            var foe = f.SpawnFoe(8 + dx, 9 + dy);
            var cell = f.Zone.GetEntityCell(foe);
            bool initialFlip = f.Body.flipX;
            // Exercise the callbacks used by the actual damage readout and miss marker.
            var fx = ReadField<AsciiFxRenderer>(f.Renderer, "_asciiFxRenderer");
            var waitForHit = ReadField<Func<Entity, Cell, bool>>(fx, "WaitingForContact");
            var waitForMiss = ReadField<Func<int, int, bool>>(fx, "WaitingForMiss");
            const float margin = .001f;

            // No damage receipt. Only the miss marker should wait for contact.
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            Assert.IsTrue(f.Actors.IsMeleeSwingActive, "Player attack at visible creature should activate melee swing");
            Assert.AreEqual(weaponBlueprint ?? "Unarmed", f.Actors.ActiveMeleeWeaponKey);
            float contactTime = SecondsAt(visual, visual.Contact);
            f.Tick(contactTime - margin * visual.Duration);
            Assert.IsFalse(waitForHit(foe, cell));
            Assert.IsTrue(waitForMiss(cell.X, cell.Y));
            Assert.IsFalse(waitForMiss(8, 9), "A miss must not delay feedback at the attacker's cell");
            f.Tick(2 * margin * visual.Duration);
            Assert.IsFalse(waitForMiss(cell.X, cell.Y));
            Assert.IsTrue(f.Actors.IsMeleeSwingActive);
            var frontPlane = f.Actors.transform.Find("Tool action")?.GetComponent<SpriteRenderer>();
            Assert.NotNull(frontPlane);
            Assert.IsTrue(frontPlane.enabled);
            var px = frontPlane.sprite.texture.GetPixels32();
            int painted = 0;
            for (int i = 0; i < px.Length; i++) if (px[i].a > 0) painted++;
            Assert.Greater(painted, 20, "Mid-swing front sheet should draw the weapon and arm");

            // Check either side of the actual end time, including slower two-handed attacks.
            f.Tick((1f - visual.Contact - margin) * visual.Duration - .001f);
            Assert.IsTrue(f.Actors.IsMeleeSwingActive, "A miss must complete its recovery");
            f.Tick(.002f);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            Assert.IsFalse(frontPlane.enabled);
            Assert.AreEqual(initialFlip, f.Body.flipX);

            // Reuse the player and weapon. A hit must take the other feedback path.
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
            Assert.IsTrue(waitForHit(foe, cell));
            Assert.IsFalse(waitForHit(f.Player, cell));
            Assert.IsFalse(waitForMiss(cell.X, cell.Y));
            var keys = new HashSet<Sprite>();
            var art = ReadField<object>(f.Actors, "_work");
            void Sample(float seconds)
            {
                f.Tick(seconds);
                Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                keys.Add(f.Body.sprite);
                Assert.That(Quaternion.Angle(Quaternion.identity, f.Body.transform.localRotation), Is.LessThan(.01f));
                if (visual.Geometry != ToolFieldGuide.MeleeGeometry.Hatchet)
                    AssertArticulatedArms(art);
            }

            // Sample both sides of the weapon-specific contact time without relying
            // on exact equality of two accumulated floating-point clocks.
            const int samples = 12;
            for (int i = 0; i < samples; i++) Sample((contactTime - margin * visual.Duration) / samples);
            Assert.IsTrue(waitForHit(foe, cell));
            Sample(2 * margin * visual.Duration);
            Assert.IsFalse(waitForHit(foe, cell));
            AssertMeleeFacing(f, dx == 0 && dy == -1);
            AssertContact(f, visual);
            for (int i = 1; i < samples; i++) Sample((1f - visual.Contact - margin) * visual.Duration / samples);
            Assert.GreaterOrEqual(keys.Count, 6, "The body must articulate through the stroke");
            f.Tick(.1f + ExtraLodgedSeconds(visual));
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            Assert.IsFalse(keys.Contains(f.Body.sprite), "A combat pose leaked into idle");
            Assert.IsFalse(frontPlane.enabled);
            Assert.AreEqual(initialFlip, f.Body.flipX);

            // Reuse each weapon's live actor, including fists, hatchet and two-handed grips.
            var north = dx == 0 && dy == -1 ? foe : f.SpawnFoe(8, 8);
            var side = dx == 1 && dy == 0 ? foe : f.SpawnFoe(9, 9);
            AssertNorthSwingAndInterruption(f, visual, north, side);
        }

        static void AssertContact(MeleeFixture f, ToolFieldGuide.MeleeWeaponVisual visual)
        {
            var art = ReadField<object>(f.Actors, "_work");
            var target = new Vector2(ReadField<int>(f.Actors, "_meleeX"), ReadField<int>(f.Actors, "_meleeY"));
            var edge = ReadField<Vector2>(art, visual.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet ? "chopEdge" : "meleeEdge");
            Assert.That(Vector2.Distance(target, edge), Is.LessThanOrEqualTo(1.5f), "Weapon missed its sheet target at contact");
        }

        static void AssertMeleeFacing(MeleeFixture f, bool north)
        {
            Assert.AreEqual(north, ReadField<bool>(f.Actors, "_meleeNorth"), "Target direction");
            Assert.AreEqual(north, ReadField<bool>(ReadField<object>(f.Actors, "_work"), "meleeNorth"), "Arm direction");
            Assert.AreEqual(north, f.Body.sprite.name.StartsWith("North ", StringComparison.Ordinal),
                $"Unexpected body pose: {f.Body.sprite.name}");
        }

        static void AssertNorthSwingAndInterruption(MeleeFixture f, ToolFieldGuide.MeleeWeaponVisual visual, Entity north, Entity side)
        {
            EntityVisualHooks.EmitAttack(f.Player, north, f.Zone);
            EntityVisualHooks.EmitDamage(north, f.Player, f.Zone, 2, false);
            // The back of the hood must stay visible from the wind-up through recovery.
            f.Tick(SecondsAt(visual, visual.Contact) * .5f);
            AssertMeleeFacing(f, true);
            f.Tick(SecondsAt(visual, visual.Contact) * .5f);
            AssertMeleeFacing(f, true);
            AssertContact(f, visual);
            AssertArticulatedArms(ReadField<object>(f.Actors, "_work"));
            f.Tick(visual.Duration * .2f);
            AssertMeleeFacing(f, true);

            EntityVisualHooks.EmitDamage(f.Player, north, f.Zone, 1, false);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            AssertMeleeFacing(f, false);

            EntityVisualHooks.EmitAttack(f.Player, side, f.Zone);
            EntityVisualHooks.EmitDamage(side, f.Player, f.Zone, 2, false);
            f.Tick(SecondsAt(visual, visual.Contact));
            Assert.IsTrue(f.Actors.IsMeleeSwingActive);
            AssertMeleeFacing(f, false);
            f.Tick(visual.Duration + ExtraLodgedSeconds(visual));
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
        }

        static T ReadField<T>(object owner, string field)
            => (T)owner.GetType().GetField(field, AnyMember).GetValue(owner);

        static void AssertArticulatedArms(object art)
        {
            void Segment(string joint, string end)
            {
                float length = Vector2.Distance(ReadField<Vector2>(art, joint), ReadField<Vector2>(art, end));
                Assert.That(length, Is.EqualTo(4.5f).Within(.02f), $"{joint} to {end}");
            }
            Segment("shoulder", "meleeElbow");
            Segment("meleeElbow", "meleeHand");
            Segment("farShoulder", "farElbow");
            Segment("farElbow", "farHand");
        }

        [TestCase("Spear")]
        [TestCase("Greatsword")]
        [TestCase("Hatchet")]
        public void LethalEffectsWaitForTheVictimEvenWhenLandingOnAnotherTile(string blueprint)
        {
            using var f = new MeleeFixture();
            var v = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon(blueprint));
            var foe = f.SpawnFoe(8, 8);
            var origin = f.Zone.GetEntityCell(foe);
            var fx = ReadField<AsciiFxRenderer>(f.Renderer, "_asciiFxRenderer");
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 20, true);
            AsciiFxBus.EmitParticle(f.Zone, 9, 7, '.', "&r", .8f, impactTarget: foe);
            AsciiFxBus.EmitParticle(f.Zone, 9, 7, '.', "&r", .8f);
            f.Zone.RemoveEntity(foe);
            var particles = ReadField<System.Collections.IList>(fx, "_particles");
            foreach (var request in AsciiFxBus.Drain())
            {
                try { fx.AcceptRequest(request); }
                finally { AsciiFxBus.Release(request); }
            }
            var spray = particles[particles.Count - 2];
            var unrelated = particles[particles.Count - 1];
            f.Tick(SecondsAt(v, v.Contact) - .001f * v.Duration);
            fx.Update(.05f);
            Assert.AreSame(foe, ReadField<Entity>(spray, "HitTarget"));
            Assert.AreSame(origin, ReadField<Cell>(spray, "HitOrigin"));
            Assert.AreEqual(.8f, ReadField<float>(spray, "Remaining"));
            Assert.Less(ReadField<float>(unrelated, "Remaining"), .8f);
            f.Tick(v.Duration * .002f);
            fx.Update(.01f);
            Assert.IsNull(ReadField<Entity>(spray, "HitTarget"));
            Assert.Less(ReadField<float>(spray, "Remaining"), .8f);
        }

        [TestCase("Hatchet", 1, .450f)]
        [TestCase("Battleaxe", -1, .500f)]
        [TestCase("BreacherCleaver", 1, .500f)]
        [TestCase("Greatsword", -1, .515f)]
        [TestCase("Warhammer", 1, .535f)]
        [TestCase("DissolutionMaul", -1, .535f)]
        public void OverheadHitPlantsThroughTheTugAndPullsFreeBeforeRecovery(string blueprint, int side, float contact)
        {
            using var f = new MeleeFixture();
            var visual = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon(blueprint));
            Assert.That(visual.Contact, Is.EqualTo(contact).Within(.0001f));
            bool hatchet = visual.Geometry == ToolFieldGuide.MeleeGeometry.Hatchet;
            bool hammer = visual.Motion == ToolFieldGuide.MeleeMotion.HammerSmash;
            Assert.That(visual.Duration, Is.EqualTo(PlaybackSeconds(AuthoredSeconds(visual))).Within(.0001f));

            foreach (bool north in new[] { false, true })
            {
                var foe = north ? f.SpawnFoe(8, 8) : f.SpawnFoe(8 + side, 9);
                foe.AddPart(new MaterialPart { MaterialID = "Flesh", MaterialTagsRaw = "Organic" });
                EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
                EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
                var art = ReadField<object>(f.Actors, "_work");
                var releasePoses = new HashSet<Sprite>();
                float elapsed = 0;

                // These offsets are relative to each weapon's own impact, in fractions of a swing.
                (float depth, Vector2 edge, Vector2Int feet) At(float offset)
                {
                    float u = contact + offset;
                    f.Tick(SecondsAt(visual, u) - SecondsAt(visual, elapsed));
                    elapsed = u;
                    Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                    AssertMeleeFacing(f, north);
                    if (!hatchet || north) AssertArticulatedArms(art);
                    int pose = ReadField<int>(art, hatchet ? "chopPose" : "meleePhase");
                    if (pose >= 10 && pose <= 16) releasePoses.Add(f.Body.sprite);
                    return (LodgeDepth(art), ReadField<Vector2>(art, hatchet ? "chopEdge" : "meleeEdge"),
                        new Vector2Int(ReadField<int>(art, "actorX"), ReadField<int>(art, "actorY")));
                }

                Assert.That(At(-.001f).depth, Is.Zero, "The head cannot enter before contact");
                var contactPose = At(.001f);
                AssertContact(f, visual);
                var bite = At(.070f);
                var held = At(.130f);
                Assert.Greater(bite.depth, hammer ? .5f : 1f, "Missing impact depth on flesh");
                Assert.That(held.depth, Is.EqualTo(bite.depth).Within(.2f), "The head slipped during the hold");
                Assert.Less(Vector2.Distance(held.edge, bite.edge), 1.5f, "The edge moved off the defender");
                Assert.AreEqual(contactPose.feet, bite.feet);
                Assert.AreEqual(contactPose.feet, held.feet);
                if (hatchet) f.Tick(ExtraLodgedSeconds(visual));
                foreach (float offset in new[] { .155f, .180f, .205f })
                {
                    var tug = At(offset);
                    Assert.Greater(tug.depth, .1f, $"Head freed before the tug finished at +{offset:F3}");
                    Assert.AreEqual(contactPose.feet, tug.feet, $"Foot slid during extraction at +{offset:F3}");
                }

                Assert.That(At(.227f).depth, Is.InRange(.05f, held.depth - .05f), "Extraction should be progressive");
                Assert.That(At(.255f).depth, Is.Zero, "Weapon still lodged after extraction");
                var guard = At(.95f - contact);
                Assert.That(guard.depth, Is.Zero);
                Assert.Greater(Vector2.Distance(guard.edge, held.edge), 2f, "The weapon never cleared the defender");
                Assert.GreaterOrEqual(releasePoses.Count, 2, "The torso must articulate through extraction");
                f.Tick(.051f * visual.Duration);
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
                AssertMeleeFacing(f, false);

                EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
                elapsed = 0;
                foreach (float offset in new[] { .001f, .070f, .130f, .180f, .255f })
                    Assert.That(At(offset).depth, Is.Zero, $"A missed swing lodged at +{offset:F3}");
                f.Tick((1.001f - elapsed) * visual.Duration);
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            }

            var steel = f.SpawnFoe(8 - side, 9);
            steel.AddPart(new MaterialPart { MaterialID = "Steel" });
            EntityVisualHooks.EmitAttack(f.Player, steel, f.Zone);
            EntityVisualHooks.EmitDamage(steel, f.Player, f.Zone, 3, false);
            f.Tick(SecondsAt(visual, contact + .10f));
            Assert.IsTrue(f.Actors.IsMeleeSwingActive);
            Assert.That(LodgeDepth(ReadField<object>(f.Actors, "_work")), Is.Zero, "A steel target must stop the head");
            f.Tick((1.001f - contact - .10f) * visual.Duration);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive, "Steel cannot trap a blade");
        }

        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        public void HatchetHoldsForTheSpecifiedWindupMultipleBetweenSeatingAndWrench(int dx, int dy)
        {
            using var f = new MeleeFixture();
            var v = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon("Hatchet"));
            var foe = f.SpawnFoe(8 + dx, 9 + dy);
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 2, false);
            var art = ReadField<object>(f.Actors, "_work");
            float Tug() => ReadField<float>(ReadField<object>(f.Actors, "_impactPose"), "Tug");
            float windup = PlaybackSeconds(.600f * .45f / ExpectedHatchetWindupRate);
            f.Tick(windup + .055f * v.Duration);
            var edge = ReadField<Vector2>(art, "chopEdge");
            float depth = LodgeDepth(art);
            Assert.That(depth, Is.GreaterThan(1f));
            // Check the midpoint and one millisecond before the wrench.
            float hold = ExpectedHatchetHoldWindups * windup;
            foreach (float step in new[] { hold / 2, hold / 2 - .001f })
            {
                f.Tick(step);
                Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                AssertMeleeFacing(f, dy == -1);
                Assert.That(Vector2.Distance(edge, ReadField<Vector2>(art, "chopEdge")), Is.LessThan(.01f));
                Assert.That(LodgeDepth(art), Is.EqualTo(depth).Within(.001f));
                Assert.That(Tug(), Is.Zero);
            }
            f.Tick(.002f);
            Assert.Greater(Tug(), 0f, "Wrench should start immediately after the lodged pause");
            f.Tick(.1f);
            Assert.That(LodgeDepth(art), Is.Zero);
        }

        [Test]
        public void ApprovedWeaponsMeetAndReleaseTheTargetInEveryDirection(
            [Values("Hatchet", "Dagger", "Spear")] string blueprint,
            [NUnit.Framework.Range(0,7)] int direction)
        {
            var (dx,dy) = new[] { (0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1) }[direction];
            using var f = new MeleeFixture();
            var v = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon(blueprint));
            var foe = f.SpawnFoe(8+dx,9+dy);
            foe.AddPart(new MaterialPart { MaterialID="Flesh", MaterialTagsRaw="Organic" });
            var flipped = f.Body.flipX;
            EntityVisualHooks.EmitAttack(f.Player,foe,f.Zone);
            EntityVisualHooks.EmitDamage(foe,f.Player,f.Zone,3,false);
            var art = ReadField<object>(f.Actors,"_work");
            Vector2 Point(string field) => ReadField<Vector2>(art,field);
            float Depth() => blueprint == "Hatchet" ? LodgeDepth(art) : ThrustDepth(art);
            var contact = SecondsAt(v,v.Contact);
            var total = SecondsAt(v,1) + ExtraLodgedSeconds(v);
            float maximum = 0, elapsed = 0;
            void Sample(float at)
            {
                f.Tick(at-elapsed);
                elapsed = at;
                Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                AssertMeleeFacing(f, dx == 0 && dy == -1);
                if (dx != 0) Assert.AreEqual(dx < 0,f.Body.flipX);
                if (blueprint == "Hatchet")
                {
                    Assert.That(Vector2.Distance(Point("shoulder"),Point("chopElbow")), Is.EqualTo(4.5f).Within(.02f));
                    Assert.That(Vector2.Distance(Point("chopElbow"),Point("chopHand")), Is.EqualTo(4.5f).Within(.02f));
                }
                else AssertArticulatedArms(art);
                if (blueprint == "Spear")
                {
                    var shaft = Point("meleeEdge") - Point("farHand");
                    var grip = Point("farHand") - Point("meleeHand");
                    Assert.Greater(grip.magnitude,1f);
                    Assert.Greater(Vector2.Dot(shaft.normalized,grip.normalized),.999f);
                }
                if (at < contact) Assert.AreEqual(0,Depth());
                maximum = Mathf.Max(maximum, Depth());
            }
            for (float at = 1f/60; at < contact; at += 1f/60) Sample(at);
            Sample(contact + .0001f);
            AssertContact(f,v);
            for (float at = contact+1f/60; at < total-.001f; at += 1f/60) Sample(at);
            Assert.Greater(maximum,blueprint == "Hatchet" ? 1f : 2f);
            Assert.AreEqual(0,Depth());
            f.Tick(total-elapsed+.002f);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(flipped,f.Body.flipX);
            Assert.AreEqual((8,9),f.Zone.GetEntityPosition(f.Player));
        }

        [Test]
        public void MovingDefenderReleasesTheHeldHatchet()
        {
            using var f = new MeleeFixture();
            var v = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon("Hatchet"));
            var foe = f.SpawnFoe(9, 9);
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 2, false);
            float windup = SecondsAt(v, v.Contact);
            f.Tick(windup + .055f * v.Duration + ExpectedHatchetHoldWindups * windup / 2);
            Assert.IsTrue(f.Actors.IsMeleeSwingActive);
            Assert.Greater(LodgeDepth(ReadField<object>(f.Actors, "_work")), 1f);
            EntityVisualHooks.EmitMoved(foe, f.Zone, 9, 9, 10, 9, false);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
        }

        [TestCase("Spear", 1)]
        [TestCase("LoanerSpear", -1)]
        [TestCase("EmberSpear", 1)]
        [TestCase("CryoLance", -1)]
        public void SpearKeepsBothGripsOnTheShaftThroughHitsAndMisses(string blueprint, int side)
        {
            using var f = new MeleeFixture();
            var visual = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon(blueprint));
            Assert.AreEqual(ToolFieldGuide.MeleeMotion.SpearThrust, visual.Motion);
            Assert.That(visual.Duration, Is.EqualTo(PlaybackSeconds(.380f)).Within(.0001f));
            Assert.That(visual.Contact, Is.EqualTo(.425f).Within(.0001f));
            var fx = ReadField<AsciiFxRenderer>(f.Renderer, "_asciiFxRenderer");
            var waitForHit = ReadField<Func<Entity, Cell, bool>>(fx, "WaitingForContact");
            var waitForMiss = ReadField<Func<int, int, bool>>(fx, "WaitingForMiss");

            foreach (bool north in new[] { false, true })
            {
                var foe = north ? f.SpawnFoe(8, 8) : f.SpawnFoe(8 + side, 9);
                foe.AddPart(new MaterialPart { MaterialID = "Flesh", MaterialTagsRaw = "Organic" });
                var cell = f.Zone.GetEntityCell(foe);
                EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
                EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
                var art = ReadField<object>(f.Actors, "_work");
                float elapsed = 0;
                (float depth, Vector2 tip, Vector2 lead, Vector2 rear) At(float u)
                {
                    f.Tick((u - elapsed) * visual.Duration);
                    elapsed = u;
                    Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                    AssertMeleeFacing(f, north);
                    AssertArticulatedArms(art);
                    var tip = ReadField<Vector2>(art, "meleeEdge");
                    var lead = ReadField<Vector2>(art, "farHand");
                    var rear = ReadField<Vector2>(art, "meleeHand");
                    // The rear glove stays fixed on the wood. The guide grip
                    // can slide, and crossing shoulder height cannot invert an elbow.
                    float reach = Vector2.Distance(rear, tip);
                    Assert.That(reach, Is.EqualTo(visual.Length + (north ? 2.75f : -1f)).Within(.01f));
                    float Bend(string socket, string joint, Vector2 wrist)
                    {
                        var origin = ReadField<Vector2>(art, socket);
                        var arm = ReadField<Vector2>(art, joint) - origin;
                        return Vector2.Dot(arm, Vector2.Perpendicular(wrist - origin));
                    }
                    Assert.LessOrEqual(Bend("shoulder", "meleeElbow", rear), .001f);
                    Assert.LessOrEqual(Bend("farShoulder", "farElbow", lead) * (north ? -1 : 1), .001f);
                    Assert.Greater(Vector2.Distance(lead, rear), 1f, "The two grips collapsed together");
                    Assert.Greater(Vector2.Dot((tip - lead).normalized, (lead - rear).normalized), .999f,
                        $"The hands left the shaft or crossed at {u:P0}");
                    return (ThrustDepth(art), tip, lead, rear);
                }

                At(.20f);
                Assert.That(At(.424f).depth, Is.Zero);
                Assert.IsTrue(waitForHit(foe, cell));
                Assert.IsFalse(waitForMiss(cell.X, cell.Y));
                var entry = At(.426f);
                Assert.IsFalse(waitForHit(foe, cell));
                AssertContact(f, visual);
                var stop = At(.54f);
                var held = At(.58f);
                Assert.Greater(stop.depth, 1f);
                Assert.That(held.depth, Is.EqualTo(stop.depth).Within(.2f), "Missing resistance at first contact");
                var push = At(.67f);
                Assert.Greater(push.depth, held.depth + .35f, "The second push should drive the point deeper");
                var axis = (entry.tip - entry.lead).normalized;
                Assert.Greater(Vector2.Dot(push.rear - held.rear, axis), .25f, "The rear hand should drive the shaft");
                Assert.That(At(.74f).depth, Is.InRange(.05f, push.depth - .05f));
                Assert.That(At(.81f).depth, Is.Zero);
                Assert.Greater(Vector2.Dot(push.tip - At(.95f).tip, axis), 2f, "The point never withdrew");
                f.Tick(.051f * visual.Duration);
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
                AssertMeleeFacing(f, false);

                EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
                elapsed = 0;
                Assert.That(At(.424f).depth, Is.Zero);
                Assert.IsTrue(waitForMiss(cell.X, cell.Y));
                Assert.IsFalse(waitForHit(foe, cell));
                Assert.That(At(.426f).depth, Is.Zero);
                Assert.IsFalse(waitForMiss(cell.X, cell.Y));
                foreach (float u in new[] { .54f, .58f, .67f, .74f, .81f, .95f })
                    Assert.That(At(u).depth, Is.Zero, $"A miss retained thrust depth at {u:P0}");
                f.Tick(.051f * visual.Duration);
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
                AssertMeleeFacing(f, false);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DaggerHoldsAtImpactThenPlungesAndPullsFreeOnlyOnAHit(bool north)
        {
            using var f = new MeleeFixture();
            var visual = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon("Dagger"));
            var foe = north ? f.SpawnFoe(8, 8) : f.SpawnFoe(9, 9);
            foe.AddPart(new MaterialPart { MaterialID = "Flesh", MaterialTagsRaw = "Organic" });
            Assert.That(visual.Duration, Is.EqualTo(PlaybackSeconds(.350f)).Within(.001f));
            Assert.That(visual.Contact * visual.Duration, Is.EqualTo(PlaybackSeconds(.115f)).Within(.001f));

            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
            var art = ReadField<object>(f.Actors, "_work");
            int elapsed = 0;
            (float depth, Vector2 edge, Vector2 hand) At(int milliseconds)
            {
                f.Tick(PlaybackSeconds((milliseconds - elapsed) / 1000f));
                elapsed = milliseconds;
                Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                AssertMeleeFacing(f, north);
                AssertArticulatedArms(art);
                return (ThrustDepth(art), ReadField<Vector2>(art, "meleeEdge"),
                    ReadField<Vector2>(art, "meleeHand"));
            }

            Assert.That(At(114).depth, Is.Zero, "The blade cannot enter before contact");
            var contact = At(116);
            AssertContact(f, visual);
            var impact = At(150);
            Assert.That(impact.depth, Is.EqualTo(2.5f).Within(.3f));
            var held = At(182);
            Assert.That(held.depth, Is.EqualTo(impact.depth).Within(.1f), "The first impact needs a distinct hold");
            Assert.Less(Vector2.Distance(held.hand, impact.hand), .25f, "The wrist drifted during the impact hold");
            var plunge = At(220);
            // The exact depth can vary a fraction of a pixel at the arm's reach limit.
            Assert.That(plunge.depth, Is.InRange(3.25f, 4.25f));
            var axis = (contact.edge - contact.hand).normalized;
            Assert.Greater(Vector2.Dot(plunge.hand - held.hand, axis), .5f, "The hand must drive the deeper push");
            Assert.That(At(242).depth, Is.InRange(.1f, plunge.depth - .1f), "The pull should release progressively");
            Assert.That(At(266).depth, Is.Zero);
            var guard = At(330);
            Assert.Greater(Vector2.Dot(plunge.hand - guard.hand, axis), 2f, "The grip must come back toward the body");
            Assert.Greater(Vector2.Dot(contact.edge - guard.edge, axis), 2f, "The point must clear the target");
            f.Tick(PlaybackSeconds(.03f));
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            AssertMeleeFacing(f, false);

            // Reuse the same work surface. A miss must never bury the blade.
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            elapsed = 0;
            foreach (int ms in new[] { 116, 150, 182, 220, 242, 266, 330 })
                Assert.That(At(ms).depth, Is.Zero, $"Miss retained blade depth at {ms} ms");
            f.Tick(PlaybackSeconds(.03f));
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
        }

        [Test]
        public void DaggerStopsAtSteelAndEntersBoneOnlyPartway()
            => AssertHardSurfaceDepth("Dagger", .220f);

        [Test]
        public void SpearStopsAtSteelAndEntersBoneOnlyPartway()
            => AssertHardSurfaceDepth("Spear", .380f * .67f);

        static void AssertHardSurfaceDepth(string blueprint, float pushSeconds)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon(blueprint);
            float DepthAtFullPush(int x, string material)
            {
                var foe = f.SpawnFoe(x, 9);
                foe.AddPart(new MaterialPart { MaterialID = material });
                EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
                EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 1, false);
                f.Tick(PlaybackSeconds(pushSeconds));
                Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                float depth = ThrustDepth(ReadField<object>(f.Actors, "_work"));
                f.Tick(PlaybackSeconds(.2f));
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
                return depth;
            }

            Assert.That(DepthAtFullPush(7, "Bone"), Is.InRange(.1f, 2.5f));
            Assert.That(DepthAtFullPush(9, "Steel"), Is.Zero);
        }

        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        [TestCase(1, 1)]
        [TestCase(-1, -1)]
        public void HatchetPlantsAndReachesTheDefenderWithoutStretchingTheArm(int dx, int dy)
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon("Hatchet");
            var foe = f.SpawnFoe(8 + dx, 9 + dy);
            var cell = f.Zone.GetEntityCell(foe);
            var visual = ToolFieldGuide.ResolveMeleeWeapon(weapon);
            var renderer = typeof(AnimatedEntityRenderer);
            bool Waiting() => (bool)renderer.GetMethod("WaitingForMeleeContact", AnyMember)
                .Invoke(f.Actors, new object[] { foe, cell });

            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            Assert.IsFalse(Waiting(), "An attempt alone cannot predict a hit");
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
            Assert.IsTrue(Waiting());
            var art = renderer.GetField("_work", AnyMember).GetValue(f.Actors);
            Vector2 Point(string name) => (Vector2)art.GetType().GetField(name, AnyMember).GetValue(art);
            var target = new Vector2((int)renderer.GetField("_meleeX", AnyMember).GetValue(f.Actors),
                (int)renderer.GetField("_meleeY", AnyMember).GetValue(f.Actors));
            var keys = new HashSet<Sprite>();
            for (int i = 1; i < 50; i++)
            {
                float step = SecondsAt(visual, i / 50f) - SecondsAt(visual, (i - 1) / 50f);
                f.Tick(step + (i == 29 ? ExtraLodgedSeconds(visual) : 0));
                Assert.IsTrue(f.Actors.IsMeleeSwingActive);
                keys.Add(f.Body.sprite);
                Assert.That(Quaternion.Angle(Quaternion.identity, f.Body.transform.localRotation), Is.LessThan(.01f));
                Assert.That(Vector2.Distance(Point("shoulder"), Point("chopElbow")), Is.EqualTo(4.5f).Within(.02f));
                Assert.That(Vector2.Distance(Point("chopElbow"), Point("chopHand")), Is.EqualTo(4.5f).Within(.02f));
                if (i == 13)
                {
                    if (dx == 0 && dy == -1)
                    {
                        AssertMeleeFacing(f, true);
                        Assert.Greater(Point("chopEdge").x, Point("shoulder").x + 8,
                            "The rear wind-up should carry the axe clear of the right shoulder");
                    }
                    else Assert.Greater(Point("chopEdge").y, Point("shoulder").y + 10);
                }
                if (i == 22) Assert.IsTrue(Waiting());
                if (i == 23)
                {
                    Assert.IsFalse(Waiting());
                    Assert.That(Vector2.Distance(target, Point("chopEdge")), Is.LessThan(1.1f));
                }
            }
            Assert.GreaterOrEqual(keys.Count, 8);
            f.Tick(.05f);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            Assert.IsFalse(keys.Contains(f.Body.sprite), "The custom stance must release on recovery");
        }

        [Test]
        public void MeleeSwingCompletesOnLethalKillAndInterruptsOnPlayerMoveOrIncomingDamage()
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Warhammer");
            var foe = f.SpawnFoe(9, 9);

            // 1. Lethal strike: defender removed immediately after EmitAttack -> swing still plays cleanly into target cell!
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            f.Zone.RemoveEntity(foe);
            f.Tick(PlaybackSeconds(.16f));
            Assert.IsTrue(f.Actors.IsMeleeSwingActive, "Swing should complete into captured cell even after lethal removal");

            // 2. Player moves -> immediately interrupts active swing
            EntityVisualHooks.EmitMoved(f.Player, f.Zone, 8, 9, 7, 9, false);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive, "Movement must interrupt active melee swing");

            // 3. Player takes incoming damage -> immediately interrupts active swing
            var foe2 = f.SpawnFoe(8, 8);
            f.Zone.MoveEntity(f.Player, 8, 9);
            f.Frame();
            EntityVisualHooks.EmitAttack(f.Player, foe2, f.Zone);
            Assert.IsTrue(f.Actors.IsMeleeSwingActive);
            EntityVisualHooks.EmitDamage(f.Player, foe2, f.Zone, 2, false);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive, "Incoming damage on player must interrupt active melee swing");
        }

        [Test]
        public void NonPlayerHiddenOrNullTargetNeverStartsPlayerMeleeSwing()
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("LongSword");
            var foe = f.SpawnFoe(9, 9);

            // Null target (existing reaction-only tests)
            EntityVisualHooks.EmitAttack(f.Player, null, f.Zone);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);

            // Enemy attacking player must NOT hijack player melee planes
            EntityVisualHooks.EmitAttack(foe, f.Player, f.Zone);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);

            // Hidden/unexplored target must NOT reveal a swing
            var darkCell = f.Zone.GetCell(9, 9);
            darkCell.IsVisible = false;
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
        }

        [Test]
        public void ExportMeleeSwingVisualStudySheet()
        {
            // Renders real Unity ToolFieldGuide.WorkArt.MeleeFrame output for 12 showcase weapons
            // across 5 key frames (wind-up -> early swing -> peak impact -> burst -> recovery)
            // into ArtSource/Live16x24/melee-animations/melee-swings-strip-3x.png for visual QA!
            using var scope = new DensityLootTestScope();
            var goBack = new GameObject("StudyBack", typeof(SpriteRenderer));
            var goFront = new GameObject("StudyFront", typeof(SpriteRenderer));
            ToolFieldGuide.MeleeStudyCanvas study = null;
            Texture2D outTex = null;
            try
            {
                var srBack = goBack.GetComponent<SpriteRenderer>();
                var srFront = goFront.GetComponent<SpriteRenderer>();
                study = new ToolFieldGuide.MeleeStudyCanvas(srBack, srFront);

                string[] showcase =
                {
                    "Dagger",
                    "EchoKnife",
                    "GlassblownStiletto",
                    "FlamingSword",
                    "IceSword",
                    "FrozenCutlassPerch",
                    "Greatsword",
                    "Battleaxe",
                    "BreacherCleaver",
                    "EmberSpear",
                    "CryoLance",
                    "FirstRootGlaive",
                    "OldWorldPipe",
                    "CurationSaltRake",
                    "ThunderHammer",
                    "DissolutionMaul",
                };

                float[] sampleU = { 0.14f, 0.32f, 0.44f, 0.56f, 0.78f };
                int cols = sampleU.Length;
                int rows = showcase.Length;
                int cropX = 62, cropY = 36, cellW = 48, cellH = 36;
                int pad = 2;
                int fullW = cols * cellW + (cols + 1) * pad;
                int fullH = rows * cellH + (rows + 1) * pad;
                var canvas = new Color32[fullW * fullH];
                Color32 border = new(0x16, 0x19, 0x20, 255);
                Color32 ground = new(0x3a, 0x52, 0x2a, 255);
                Color32 groundAlt = new(0x33, 0x49, 0x25, 255);
                for (int i = 0; i < canvas.Length; i++) canvas[i] = border;

                // Read real Traveler idle/attack sprite + Sand Scorpion frame via GPU RenderTexture readback
                var travelerTex = Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.ResourcePath);
                var foeTex = Resources.Load<Texture2D>("Sprites/Environment/scorpion_sand");
                Color32[] travPx = ReadSpriteFrame(travelerTex, 0, 0, 16, 24);
                Color32[] foePx = ReadSpriteFrame(foeTex, 0, 0, 16, 24);

                var backTex = study.BackTexture;
                var frontTex = study.FrontTexture;

                void Blend(int dx, int dy, Color32 s)
                {
                    if ((uint)dx >= (uint)fullW || (uint)dy >= (uint)fullH || s.a == 0) return;
                    int idx = dy * fullW + dx;
                    if (s.a == 255) { canvas[idx] = s; return; }
                    var d = canvas[idx];
                    int sa = s.a, inv = 255 - sa;
                    canvas[idx] = new Color32(
                        (byte)((s.r * sa + d.r * inv) / 255),
                        (byte)((s.g * sa + d.g * inv) / 255),
                        (byte)((s.b * sa + d.b * inv) / 255), 255);
                }

                for (int r = 0; r < rows; r++)
                {
                    var weapon = scope.Factory.CreateEntity(showcase[r]);
                    var vis = ToolFieldGuide.ResolveMeleeWeapon(weapon);
                    int dstRowBottom = fullH - pad - (r + 1) * cellH - r * pad;

                    for (int c = 0; c < cols; c++)
                    {
                        int dstLeft = pad + c * (cellW + pad);
                        // Fill panel background
                        for (int y = 0; y < cellH; y++)
                            for (int x = 0; x < cellW; x++)
                                canvas[(dstRowBottom + y) * fullW + (dstLeft + x)] = (((x / 4 + y / 4) & 1) == 0) ? ground : groundAlt;

                        study.RenderFrame(92, 54, vis, sampleU[c]);
                        var bPx = backTex.GetPixels32();
                        var fPx = frontTex.GetPixels32();

                        // 1. Back weapon/arm plane
                        for (int y = 0; y < cellH; y++)
                            for (int x = 0; x < cellW; x++)
                                Blend(dstLeft + x, dstRowBottom + y, bPx[(cropY + y) * 192 + (cropX + x)]);

                        // 2. Target enemy standing at (92, 44) -> local (92-8=84, 44)
                        if (foePx != null)
                        {
                            for (int y = 0; y < 24; y++)
                                for (int x = 0; x < 16; x++)
                                    Blend(dstLeft + (84 - cropX) + x, dstRowBottom + (44 - cropY) + y, foePx[y * 16 + x]);
                        }

                        // 3. Player body anchored at (study.ActorX, study.ActorY)
                        if (travPx != null)
                        {
                            for (int y = 0; y < 24; y++)
                                for (int x = 0; x < 16; x++)
                                    Blend(dstLeft + (study.ActorX - 8 - cropX) + x, dstRowBottom + (study.ActorY - cropY) + y, travPx[y * 16 + x]);
                        }

                        // 4. Front weapon, arm, slash arc & impact sparks plane
                        for (int y = 0; y < cellH; y++)
                            for (int x = 0; x < cellW; x++)
                                Blend(dstLeft + x, dstRowBottom + y, fPx[(cropY + y) * 192 + (cropX + x)]);
                    }
                }

                // Upscale 3x nearest-neighbor for crisp inspection
                int scale = 3;
                outTex = new Texture2D(fullW * scale, fullH * scale, TextureFormat.RGBA32, false);
                var scaled = new Color32[fullW * scale * fullH * scale];
                for (int y = 0; y < fullH; y++)
                    for (int x = 0; x < fullW; x++)
                    {
                        var col = canvas[y * fullW + x];
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                scaled[(y * scale + sy) * (fullW * scale) + (x * scale + sx)] = col;
                    }
                outTex.SetPixels32(scaled);
                outTex.Apply(false, false);

                string outDir = Path.Combine(Application.dataPath, "..", "ArtSource", "Live16x24", "melee-animations");
                Directory.CreateDirectory(outDir);
                string outFile = Path.Combine(outDir, "melee-swings-strip-3x.png");
                File.WriteAllBytes(outFile, outTex.EncodeToPNG());
                Assert.IsTrue(File.Exists(outFile));
            }
            finally
            {
                if (outTex != null) Object.DestroyImmediate(outTex);
                study?.Dispose();
                Object.DestroyImmediate(goBack);
                Object.DestroyImmediate(goFront);
            }
        }

        static Color32[] ReadSpriteFrame(Texture2D source, int x, int y, int width, int height)
        {
            if (source == null) return null;
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            var prev = RenderTexture.active;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(x, y, width, height), 0, 0, false);
                copy.Apply(false, false);
                return copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(copy);
            }
        }

        sealed class NativeGraph : CameraCleanupFixture
        {
            public ZoneRenderer ZoneRenderer => Renderer;
            public AnimatedEntityRenderer Actors => Read<AnimatedEntityRenderer>(Renderer, "_entityVisualRenderer");
        }

        sealed class MeleeFixture : IDisposable
        {
            readonly NativeGraph graph;
            readonly HotbarSaveFixture globals;
            readonly DensityLootTestScope content;
            readonly Action restore;
            public readonly Zone Zone;
            public readonly Entity Player;
            public readonly AnimatedEntityRenderer Actors;
            public readonly ZoneRenderer Renderer;
            public Transform View => Actors.transform.Find("Visual_Player");
            public SpriteRenderer Body => View.Find("Body").GetComponent<SpriteRenderer>();

            public MeleeFixture()
            {
                var pump = EntityVisualHooks.PumpCallback;
                var tool = EntityVisualHooks.ToolCallback;
                var moved = EntityVisualHooks.MovedCallback;
                var attack = EntityVisualHooks.AttackCallback;
                var damage = EntityVisualHooks.DamageCallback;
                var cast = EntityVisualHooks.CastCallback;
                var death = EntityVisualHooks.DeathCallback;
                var interaction = EntityVisualHooks.InteractionCallback;
                var selfUse = EntityVisualHooks.SelfUseCallback;
                var cell = ZoneRenderHooks.CellDirtyCallback;
                var full = ZoneRenderHooks.FullDirtyCallback;
                restore = () =>
                {
                    EntityVisualHooks.PumpCallback = pump;
                    EntityVisualHooks.ToolCallback = tool;
                    EntityVisualHooks.MovedCallback = moved;
                    EntityVisualHooks.AttackCallback = attack;
                    EntityVisualHooks.DamageCallback = damage;
                    EntityVisualHooks.CastCallback = cast;
                    EntityVisualHooks.DeathCallback = death;
                    EntityVisualHooks.InteractionCallback = interaction;
                    EntityVisualHooks.SelfUseCallback = selfUse;
                    ZoneRenderHooks.CellDirtyCallback = cell;
                    ZoneRenderHooks.FullDirtyCallback = full;
                };

                try
                {
                    content = new DensityLootTestScope();
                    globals = new HotbarSaveFixture(true, false);
                    EntityVisualHooks.Reset();
                    Zone = new Zone(ReferenceGladePlan.ZoneID);
                    for (int y = 6; y <= 12; y++)
                        for (int x = 5; x <= 13; x++)
                            Zone.GetCell(x, y).Explored = Zone.GetCell(x, y).IsVisible = true;

                    Player = content.Factory.CreateEntity("Player");
                    Assert.NotNull(Player);
                    Zone.AddEntity(Player, 8, 9);

                    graph = new NativeGraph();
                    graph.SetupCameraCleanup();
                    Renderer = graph.ZoneRenderer;
                    Actors = graph.Actors;
                    typeof(ZoneRenderer).GetField("_flatPixelModeEnabled", AnyMember).SetValue(Renderer, true);
                    Renderer.SetZone(Zone);
                    ZoneRenderHooks.CellDirtyCallback = Renderer.MarkCellDirty;
                    ZoneRenderHooks.FullDirtyCallback = Renderer.MarkDirty;
                    Frame();
                    Assert.IsTrue(Renderer.FlatPixelModeActive);
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public Entity EquipWeapon(string blueprint)
            {
                var item = content.Factory.CreateEntity(blueprint);
                Assert.NotNull(item, $"Missing blueprint: {blueprint}");
                var inv = Player.GetPart<InventoryPart>();
                Assert.IsTrue(inv.AddObject(item), $"Failed adding {blueprint} to inventory");
                Assert.IsTrue(InventorySystem.Equip(Player, item), $"Failed equipping {blueprint}");
                return item;
            }

            public Entity SpawnFoe(int x, int y)
            {
                var foe = new Entity { ID = $"foe-{x}-{y}", BlueprintName = "Snapjaw" };
                foe.Tags["Creature"] = "true";
                foe.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Min = 0, Max = 20 };
                foe.AddPart(new PhysicsPart { Solid = true });
                foe.AddPart(new RenderPart { RenderString = "s", RenderLayer = 10 });
                Assert.IsTrue(Zone.AddEntity(foe, x, y));
                Frame();
                return foe;
            }

            public void Frame() => typeof(ZoneRenderer).GetMethod("LateUpdate", AnyMember).Invoke(Renderer, null);
            public void Tick(float dt) => typeof(AnimatedEntityRenderer).GetMethod("AdvancePresentation", AnyMember).Invoke(Actors, new object[] { dt });

            public void Dispose()
            {
                try { graph?.CleanupCameraFixture(); }
                finally
                {
                    try { globals?.Dispose(); }
                    finally
                    {
                        try { content?.Dispose(); }
                        finally { restore?.Invoke(); }
                    }
                }
            }
        }
    }
}
