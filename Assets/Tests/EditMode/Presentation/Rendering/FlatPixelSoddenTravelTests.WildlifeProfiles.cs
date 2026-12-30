using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Face = CavesOfOoo.Core.EntityVisualFacing;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        // Measure the actual submitted drawing. A lean or attack offset may
        // change the magnitude of the x column, but must preserve its sign.
        static Matrix4x4 ProfileMatrix(Paint paint, int x = X, int y = Y)
        {
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var map = (Tilemap)Read(env, "_overlayTilemap");
            var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
            Assert.True(map.HasTile(pos), $"Missing body at ({x}, {y})");
            return map.GetTransformMatrix(pos);
        }

        static void CheckProfile(Matrix4x4 matrix, bool authoredWest, bool west, string moment)
        {
            Assert.Greater(matrix.m11, 0, moment + " turned upside down");
            Assert.Greater(matrix.m00 * (west == authoredWest ? 1 : -1), 0, moment);
        }

        [TestCase("ReedbackGrazer", "12.11", "", true)]
        [TestCase("ReedbackGrazer", "11.3", "-Field", false)]
        [TestCase("ReedbackGrazer", "11.3", "-Field-Night", false)]
        [TestCase("Furrowstalker", "11.3", "", false)]
        [TestCase("Riverwarden", "16.8", "", true)]
        [TestCase("PrickleBrowGecko", "2.3", "", false)]
        public void WildlifeProfileKeepsTheLastSideOnVerticalRepaints(
            string id, string address, string variant, bool authoredWest)
        {
            if (address == "12.11") manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            if (id == "Riverwarden") Add("WaterPuddle");
            var actor = Add(id);
            var render = actor.GetPart<RenderPart>();
            using var paint = new Paint(world, zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                int tick = WorldClock.BandLengthTicks * (variant.EndsWith("-Night") ? 3 : 1);
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock, tick);
                render.VisualFacing = Face.West;
                paint.Step();
                var original = paint.At(X, Y);
                Assert.AreEqual(id + variant, FieldBehaviorArt.Sheet(actor, original.sprite));
                Assert.Greater(original.transform.m00, 0, "Do not mirror the shared asset");
                var lids = paint.Renderer.transform.parent.Find("Stationary eyelids")?.GetComponent<Tilemap>();
                var pos = new Vector3Int(X, Zone.Height - 1 - Y, 0);
                int version = zone.EntityVersion;
                void Check(Face facing, bool west, bool full)
                {
                    render.VisualFacing = facing;
                    var before = SavedAnimal(actor);
                    if (full) paint.Renderer.MarkDirty();
                    else paint.Dirty(X, Y);
                    paint.Step();
                    Assert.AreSame(original, paint.At(X, Y));
                    var matrix = ProfileMatrix(paint);
                    CheckProfile(matrix, authoredWest, west, id + " " + facing);
                    Assert.Greater(original.transform.m00, 0, "The atlas tile must remain reusable");
                    if (variant == "")
                    {
                        Assert.True(lids && lids.HasTile(pos), "Expected the original eye overlay");
                        Assert.AreEqual(matrix, lids.GetTransformMatrix(pos));
                    }
                    Assert.AreEqual(facing, render.VisualFacing);
                    CollectionAssert.AreEqual(before, SavedAnimal(actor));
                }
                Check(Face.West, true, false);
                Check(Face.North, true, true);
                Check(Face.East, false, false);
                Check(Face.South, false, true);
                Check(Face.West, true, true);
                Check(Face.South, true, false);
                Assert.AreEqual(tick, WorldClock.CurrentTick);
                Assert.AreEqual(version, zone.EntityVersion);
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [TestCase("Furrowstalker", "11.3", false)]
        [TestCase("Riverwarden", "16.8", true)]
        [TestCase("PrickleBrowGecko", "2.3", false)]
        public void WildlifeProfileTurnsOnTravelWithoutReversingTheStep(
            string id, string address, bool authoredWest)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            Add("Grass", X - 1, Y);
            Add("Grass", X - 1, Y - 1);
            var animal = Add(id);
            animal.GetPart<RenderPart>().VisualFacing = Face.East;
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var sample = WildlifeSampler(paint);
            var rest = paint.At(X, Y);
            int step = 100000;
            float time = 0;
            void Move(int dx, int dy, bool west)
            {
                Assert.True(MovementSystem.TryMove(animal, zone, dx, dy));
                var at = zone.GetEntityCell(animal);
                paint.Step();
                var saved = SavedAnimal(animal);
                Write(env, "_walkClock", time + .06f);
                sample(++step);
                var midway = ProfileMatrix(paint, at.X, at.Y);
                Assert.AreSame(rest, paint.At(at.X, at.Y));
                CheckProfile(midway, authoredWest, west, "Mid-stride");
                if (dx != 0) Assert.Less(midway.m03 * dx, -.02f, "Travel starts behind its destination");
                time += .35f;
                Write(env, "_walkClock", time);
                sample(++step);
                var planted = ProfileMatrix(paint, at.X, at.Y);
                CheckProfile(planted, authoredWest, west, "After planting");
                Assert.AreEqual(0f, planted.m03, .001f);
                CollectionAssert.AreEqual(saved, SavedAnimal(animal));
            }
            EntityVisualHooks.MovedCallback += env.MoveTileActor;
            try
            {
                Move(-1, 0, true);
                Move(0, -1, true);
                Move(1, 1, false);
            }
            finally { EntityVisualHooks.MovedCallback -= env.MoveTileActor; }
        }

        [TestCase("Furrowstalker", "11.3", false, -1, -1)]
        [TestCase("Furrowstalker", "11.3", false, 1, 1)]
        [TestCase("Riverwarden", "16.8", true, -1, 1)]
        [TestCase("Riverwarden", "16.8", true, 1, -1)]
        [TestCase("PrickleBrowGecko", "2.3", false, 0, -1)]
        [TestCase("PrickleBrowGecko", "2.3", false, 0, 1)]
        public void WildlifeProfileReadsTheDisclosedAttackDeltaWithoutChangingTheSave(
            string id, string address, bool authoredWest, int dx, int dy)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            if (id == "Riverwarden") Add("WaterPuddle");
            var animal = Add(id);
            var target = Add("Player", X + dx, Y + dy);
            var render = animal.GetPart<RenderPart>();
            bool priorWest = dx == 0 ? dy < 0 : dx > 0;
            render.VisualFacing = priorWest ? Face.West : Face.East;
            using var paint = new Paint(world, zone);
            paint.Step();
            CheckProfile(ProfileMatrix(paint), authoredWest, priorWest, "Before attack");
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var sample = WildlifeSampler(paint);
            var previous = EntityVisualHooks.AttackCallback;
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable", I).Invoke(env, null);
            try
            {
                // Exercise the presentation hook in isolation. Leave the saved
                // heading vertical so a diagonal must read the actual cells.
                render.VisualFacing = dy < 0 ? Face.North : Face.South;
                var before = SavedAnimal(animal);
                var defender = SavedAnimal(target);
                int tick = WorldClock.CurrentTick, version = zone.EntityVersion;
                var other = zone.GetEntityCell(target);
                other.IsVisible = false;
                EntityVisualHooks.EmitAttack(animal, target, zone);
                sample(99999);
                CheckProfile(ProfileMatrix(paint), authoredWest, priorWest, "Concealed target");
                other.IsVisible = true;
                EntityVisualHooks.EmitAttack(animal, target, zone);
                var advance = typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceWildlife", I);
                advance.Invoke(env, new object[] { .08f });
                sample(100000);
                bool west = dx == 0 ? priorWest : dx < 0;
                CheckProfile(ProfileMatrix(paint), authoredWest, west, "Attack");
                advance.Invoke(env, new object[] { 1f });
                sample(100001);
                paint.Renderer.MarkDirty();
                paint.Step();
                CheckProfile(ProfileMatrix(paint), authoredWest, west, "Recovery after repaint");
                CollectionAssert.AreEqual(before, SavedAnimal(animal));
                CollectionAssert.AreEqual(defender, SavedAnimal(target));
                Assert.AreEqual(tick, WorldClock.CurrentTick);
                Assert.AreEqual(version, zone.EntityVersion);
            }
            finally { typeof(EnvironmentSpriteRenderer).GetMethod("OnDisable", I).Invoke(env, null); }
            Assert.AreEqual(previous, EntityVisualHooks.AttackCallback, "Disable must detach only this renderer");
        }

        [TestCase("Furrowstalker", "11.3", false)]
        [TestCase("Riverwarden", "16.8", true)]
        public void WildlifeProfileUsesTheMirroredSilhouetteAtMeleeContact(
            string id, string address, bool authoredWest)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            if (id == "Riverwarden") Add("WaterPuddle");
            var actor = Add(id);
            actor.GetPart<RenderPart>().VisualFacing = authoredWest ? Face.East : Face.West;
            var cell = zone.GetEntityCell(actor);
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var rest = paint.At(X, Y);
            using var body = new BodySample();
            Assert.True(body.Read(rest.sprite));
            var dagger = ToolFieldGuide.ResolveMeleeWeapon(content.Factory.CreateEntity("Dagger"));
            var hit = new MeleeImpact(dagger.Contact, Vector2.right, false, ThrustMaterial.Flesh, 0, dagger);
            env.HoldMeleeHit(actor, cell, false);
            paint.Renderer.MarkDirty();
            paint.Step();
            CheckProfile(ProfileMatrix(paint), authoredWest, !authoredWest, "Held drawing");
            Assert.True(env.TryMeleeEntry(actor, cell, Vector2.right, false, out var entry));
            env.AdvanceMeleeHit(hit.Shift, hit.Progress, hit.Contact, hit);
            Assert.NotNull(env.MeleeSurface);
            Assert.AreSame(env.MeleeSurface.Tile, paint.At(X, Y));
            CheckProfile(ProfileMatrix(paint), authoredWest, !authoredWest, "Dagger contact");
            // The point of entry can lie on opaque pixels of both profiles.
            // Compare the entire 16×24 mask to catch reversed blade burial.
            for (int y = 0; y < 24; ++y)
            for (int x = -8; x < 8; ++x)
            {
                bool covered = body.Pixel(7 - x, y - (24 - body.Height) / 2).a >= 128;
                Assert.AreEqual(covered, env.MeleeSurface.Covers(x - (int)entry.x, y - (int)entry.y),
                    $"Contact mask at ({x}, {y})");
            }
            env.ReleaseMeleeHit();
            paint.Step();
            Assert.AreSame(rest, paint.At(X, Y));
            CheckProfile(ProfileMatrix(paint), authoredWest, !authoredWest, "Release");
        }

        [Test]
        public void WildlifeProfileRimAndLidsFollowOnlyTheVisibleOwner()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            var first = Add("Furrowstalker");
            var player = Add("Player", X + 1, Y);
            var cell = zone.GetCell(X, Y);
            using var paint = new Paint(world, zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var pos = new Vector3Int(X, Zone.Height - 1 - Y, 0);
            var root = new GameObject("Profile rim");
            try
            {
                using var cues = new NearbyInteractionCues(root.transform, null, 0, env);
                void Repaint()
                {
                    paint.Dirty(X, Y);
                    paint.Step();
                    cues.Refresh(player, zone);
                }
                void CheckRim(bool west)
                {
                    Assert.AreEqual(1, cues.Count);
                    var cue = root.GetComponentInChildren<SpriteRenderer>();
                    Assert.AreSame(paint.At(X, Y).sprite, cue.sprite);
                    var props = new MaterialPropertyBlock();
                    cue.GetPropertyBlock(props);
                    float sign = props.GetVector("_NearbyFacing").x * cue.transform.localScale.x;
                    Assert.Greater(sign * (west ? -1 : 1), 0, "The rim must follow the actual body");
                    CheckProfile(ProfileMatrix(paint), false, west, "Body next to the traveler");
                }

                first.GetPart<RenderPart>().VisualFacing = Face.East;
                Repaint();
                CheckRim(false);
                first.GetPart<RenderPart>().VisualFacing = Face.West;
                Repaint();
                CheckRim(true);
                var lids = paint.Renderer.transform.parent.Find("Stationary eyelids").GetComponent<Tilemap>();
                Assert.AreEqual(ProfileMatrix(paint), lids.GetTransformMatrix(pos));
                cell.IsVisible = false;
                Repaint();
                Assert.IsNull(env.DisclosedBody(first, cell));
                Assert.False(lids.HasTile(pos));
                Assert.Zero(cues.Count);
                cell.IsVisible = true;
                Repaint();
                CheckRim(true);
                Assert.True(zone.RemoveEntity(first));
                var next = Add("Furrowstalker");
                next.GetPart<RenderPart>().VisualFacing = Face.South;
                Repaint();
                Assert.IsNull(env.DisclosedBody(first, cell));
                Assert.NotNull(env.DisclosedBody(next, cell));
                CheckRim(false);
                Assert.AreEqual(ProfileMatrix(paint), lids.GetTransformMatrix(pos));
                Assert.True(zone.RemoveEntity(next));
                Repaint();
                Assert.IsNull(env.DisclosedBody(next, cell));
                Assert.False(lids.HasTile(pos));
                Assert.Zero(cues.Count);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
