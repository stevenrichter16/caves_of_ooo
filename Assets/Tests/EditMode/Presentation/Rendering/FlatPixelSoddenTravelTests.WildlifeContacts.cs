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
        static void CheckContactTile(Tile tile, int row, int cel)
        {
            Assert.True(tile && tile.sprite);
            Assert.AreEqual("wildlife_contacts", tile.sprite.texture.name);
            Assert.AreEqual(new Rect(32 * cel, 32 * (WildlifeStrikeArt.Grove - row), 32, 32), tile.sprite.rect);
            Assert.AreEqual(new Vector2(16, 16), tile.sprite.pivot);
            Assert.AreEqual(16, tile.sprite.pixelsPerUnit);
            Assert.AreEqual(TileFlags.None, tile.flags);
            Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
            Assert.AreEqual(Matrix4x4.identity, tile.transform);
        }

        [TestCase("BrittleHound", "16.13", WildlifeStrikeArt.Hound)]
        [TestCase("SimaSteward", "2.3", WildlifeStrikeArt.Steward)]
        [TestCase("GroveLanternMoth", "2.3", WildlifeStrikeArt.Lantern)]
        [TestCase("GroveLanternMoth", "6.5", WildlifeStrikeArt.Grove)]
        [TestCase("CaveBat", "2.3", WildlifeStrikeArt.Bat)]
        [TestCase("GiantSpider", "6.5", WildlifeStrikeArt.Spider)]
        public void WildlifeContactTurnsOnlyTheAttackingBody(string id, string region, int row)
        {
            zone = Attach("Overworld." + region + ".0");
            Add("Grass");
            var actor = Add(id);
            var target = Add("Player", X + 2, Y);
            var part = actor.GetPart<RenderPart>();
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var at = zone.GetEntityCell(actor);
            var sheet = FieldBehaviorArt.Sheet(actor, rest.sprite);
            Assert.AreEqual(row, WildlifeStrikeArt.AttackRow(sheet, rest.sprite));
            Assert.AreEqual(-1, WildlifeStrikeArt.Row(sheet), "An attack must not opt the body into profile mirroring");
            var initial = StrikeMatrix(paint);
            var ground = paint.GroundAt(X, Y);
            var advance = StrikeClock(env);
            var sample = WildlifeSampler(paint);
            var pos = new Vector3Int(X, Zone.Height - 1 - Y, 0);
            int step = 100000, tick = WorldClock.CurrentTick;
            for (int dy = -1; dy <= 1; ++dy)
            for (int dx = -1; dx <= 1; ++dx)
            {
                if (dx == 0 && dy == 0) continue;
                var old = zone.GetEntityCell(target);
                Assert.True(zone.MoveEntity(target, X + dx, Y + dy));
                paint.Dirty(old.X, old.Y);
                paint.Dirty(X + dx, Y + dy);
                paint.Step();
                part.VisualFacing = dx < 0 ? Face.East : Face.West;
                sample(++step);
                Assert.AreEqual(initial, StrikeMatrix(paint));
                Assert.False(env.NearbyMirrored(at, actor, pos));
                var saved = SavedAnimal(actor);
                var defender = SavedAnimal(target);
                int version = zone.EntityVersion;
                foreach (bool hit in new[] { true, false })
                {
                    using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                    {
                        EntityVisualHooks.EmitAttack(actor, target, zone);
                        if (hit)
                        {
                            using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.ExtraAttack))
                                EntityVisualHooks.EmitDamage(target, actor, zone, 2, false);
                        }
                    }
                    // A bleed or poison tick from an earlier turn can be
                    // resolved in this very frame, even following a miss.
                    if (!hit) EntityVisualHooks.EmitDamage(target, actor, zone, 1, false);
                    double start = Time.unscaledTimeAsDouble;
                    var times = new[] { 0, .075, .120, .180, .250, .310 };
                    for (int i = 0; i < times.Length; ++i)
                    {
                        if (i != 0) advance(start + times[i]);
                        sample(++step);
                        if (i == 5)
                        {
                            Assert.AreSame(rest, paint.At(X, Y));
                            Assert.AreEqual(initial, StrikeMatrix(paint));
                            Assert.False(env.NearbyMirrored(at, actor, pos));
                            continue;
                        }
                        bool mirror = dx > 0 || dx == 0 && row == WildlifeStrikeArt.Hound;
                        int cel = EnvironmentSpriteRenderer.StrikeCel(row, i, hit, dx, dy, !mirror, out var offset);
                        if (i == 0) Assert.AreEqual(!hit ? 5 : dy < 0 ? 7 : dy > 0 ? 8 : 0, cel);
                        CheckContactTile(paint.At(X, Y), row, cel);
                        var expected = initial;
                        if (mirror) expected.SetColumn(0, -expected.GetColumn(0));
                        Assert.AreEqual(Matrix4x4.Translate(offset) * expected, StrikeMatrix(paint));
                        Assert.AreEqual(mirror, env.NearbyMirrored(at, actor, pos));
                        Assert.AreSame(rest.sprite, env.DisclosedBody(actor, at));
                        Assert.AreSame(ground, paint.GroundAt(X, Y));
                    }
                }
                Assert.AreEqual(version, zone.EntityVersion);
                CollectionAssert.AreEqual(saved, SavedAnimal(actor));
                CollectionAssert.AreEqual(defender, SavedAnimal(target));
                Assert.AreEqual(tick, WorldClock.CurrentTick);
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void WildlifeContactCannotFreezeOnACounterhit(int side)
        {
            zone = Attach("Overworld.16.13.0");
            var actor = Add("BrittleHound");
            var target = Add("Player", X + side, Y);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var initial = StrikeMatrix(paint);
            var at = zone.GetEntityCell(actor);
            var sample = WildlifeSampler(paint);
            EntityVisualHooks.EmitAttack(actor, target, zone);
            EntityVisualHooks.EmitDamage(target, actor, zone, 3, false);
            sample(10000);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Hound, 0);
            env.HoldMeleeHit(actor, at, false);
            env.AdvanceMeleeHit(Vector2.zero, 0, .2f);
            Assert.AreSame(rest, paint.At(X, Y));
            Assert.AreEqual(initial, StrikeMatrix(paint));
            env.ReleaseMeleeHit();
            sample(10001);
            Assert.AreSame(rest, paint.At(X, Y));
            Assert.AreEqual(initial, StrikeMatrix(paint));
        }
    }
}
