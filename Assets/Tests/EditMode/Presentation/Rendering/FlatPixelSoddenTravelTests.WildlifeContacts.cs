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
            var (last, sheet) = row switch
            {
                <= WildlifeStrikeArt.Grove => (WildlifeStrikeArt.Grove, "wildlife_contacts"),
                <= WildlifeStrikeArt.NightReed => (WildlifeStrikeArt.NightReed, "wildlife_riposte"),
                _ => (WildlifeStrikeArt.Gecko, "wildlife_followthrough")
            };
            Assert.AreEqual(sheet, tile.sprite.texture.name);
            Assert.AreEqual(new Rect(32 * cel, 32 * (last - row), 32, 32), tile.sprite.rect);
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
            => CheckStrikeOwner(id, region, row);

        [TestCase("Viper", "16.13", WildlifeStrikeArt.Viper)]
        [TestCase("Viper", "11.3", WildlifeStrikeArt.FieldViper)]
        [TestCase("Viper", "11.3", WildlifeStrikeArt.NightViper)]
        [TestCase("SariSnake", "2.3", WildlifeStrikeArt.SariSnake)]
        [TestCase("SariSnake", "11.3", WildlifeStrikeArt.FieldSnake)]
        [TestCase("Scorpion", "16.13", WildlifeStrikeArt.Scorpion)]
        [TestCase("Magpie", "11.3", WildlifeStrikeArt.Magpie)]
        [TestCase("Reedfrog", "2.3", WildlifeStrikeArt.Reedfrog)]
        [TestCase("Reedfrog", "16.8", WildlifeStrikeArt.MarshReed)]
        [TestCase("Reedfrog", "16.8", WildlifeStrikeArt.NightReed)]
        [TestCase("ReedbackGrazer", "12.11", WildlifeStrikeArt.Grazer)]
        [TestCase("ReedbackGrazer", "11.3", WildlifeStrikeArt.FieldGrazer)]
        [TestCase("ReedbackGrazer", "11.3", WildlifeStrikeArt.NightGrazer)]
        [TestCase("Furrowstalker", "11.3", WildlifeStrikeArt.Stalker)]
        [TestCase("GinFrog", "2.3", WildlifeStrikeArt.Gin)]
        [TestCase("GinFrog", "16.8", WildlifeStrikeArt.MarshGin)]
        [TestCase("GinFrog", "16.8", WildlifeStrikeArt.NightGin)]
        [TestCase("Riverwarden", "16.8", WildlifeStrikeArt.Warden)]
        [TestCase("PrickleBrowGecko", "2.3", WildlifeStrikeArt.Gecko)]
        public void WildlifeContactKeepsTheOriginalFieldStance(string id, string region, int row)
        {
            var prior = TurnManager.Active;
            try { CheckStrikeOwner(id, region, row); }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        void CheckStrikeOwner(string id, string region, int row)
        {
            zone = Attach("Overworld." + region + ".0");
            Add("Grass");
            var actor = Add(id);
            var target = Add("Player", X + 2, Y);
            var part = actor.GetPart<RenderPart>();
            using var paint = new Paint(world, zone);
            // Paint creates its own fixture clock. Set the observation time
            // after construction and before the first flush of the tilemap.
            bool tall = row >= WildlifeStrikeArt.Viper;
            bool native = row >= WildlifeStrikeArt.Grazer;
            bool frog = row is >= WildlifeStrikeArt.Gin and <= WildlifeStrikeArt.NightGin;
            if (tall)
            {
                var clock = new TurnManager();
                int atTick = row is WildlifeStrikeArt.NightViper or WildlifeStrikeArt.NightReed
                    or WildlifeStrikeArt.NightGrazer or WildlifeStrikeArt.NightGin ? 9010 : 3610;
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock, atTick);
                Assert.AreEqual(atTick, WorldClock.CurrentTick);
            }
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
            bool east = row is WildlifeStrikeArt.Hound or WildlifeStrikeArt.Viper or
                WildlifeStrikeArt.FieldSnake or WildlifeStrikeArt.Magpie or WildlifeStrikeArt.FieldGrazer or
                WildlifeStrikeArt.NightGrazer or WildlifeStrikeArt.Stalker or WildlifeStrikeArt.Gecko;
            bool turn = native && !frog || row is WildlifeStrikeArt.Hound or WildlifeStrikeArt.Steward or WildlifeStrikeArt.Magpie
                or (>= WildlifeStrikeArt.Viper and <= WildlifeStrikeArt.FieldSnake);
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
                        if (i == 2 && hit)
                        {
                            advance(start + .108);
                            sample(++step);
                            int hold = row == WildlifeStrikeArt.Hound ? 1 : 2;
                            CheckContactTile(paint.At(X, Y), row,
                                EnvironmentSpriteRenderer.StrikeCel(row, hold, true, dx, dy,
                                    dx < 0 || dx == 0 && !east, out _));
                        }
                        if (i != 0) advance(start + times[i]);
                        sample(++step);
                        if (i == 5)
                        {
                            Assert.AreSame(rest, paint.At(X, Y));
                            Assert.AreEqual(initial, StrikeMatrix(paint));
                            Assert.False(env.NearbyMirrored(at, actor, pos));
                            continue;
                        }
                        bool mirror = (dx > 0 || dx == 0 && east && !native) && !(frog && i == 4);
                        int cel = EnvironmentSpriteRenderer.StrikeCel(row, i, hit, dx, dy, !mirror, out var offset,
                            openCorner: true);
                        bool arc = dx != 0 && (tall || row is WildlifeStrikeArt.Hound or WildlifeStrikeArt.Steward);
                        bool spread = native && dx != 0 && dy != 0;
                        int shortReach = tall && dy != 0 ? dy < 0 ? 14 : 16 : 5;
                        if (i == 0) Assert.AreEqual(!hit ? shortReach : dy == 0 ? 0 : spread ? dy < 0 ? 21 : 22 :
                            (dy < 0 ? 7 : 8) + (arc ? 3 : 0), cel);
                        if (tall && i == 1)
                            Assert.AreEqual(!hit ? shortReach + 1 : dy == 0 ? 1 : spread ? dy < 0 ? 23 : 24 :
                                dy < 0 ? 9 : dx == 0 ? 18 : 19, cel);
                        if (i == 2 && !hit) Assert.AreEqual(tall || row <= WildlifeStrikeArt.Steward ? 13 : 2, cel);
                        if (i == 2 && hit && native && dy != 0)
                        {
                            Assert.AreEqual((dx == 0 ? 25 : 27) + (dy > 0 ? 1 : 0), cel);
                            Assert.AreEqual(Vector3.zero, offset);
                        }
                        if (i == 4) Assert.AreEqual(turn && mirror != east ? 12 : 4, cel);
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

        [TestCase(0, 0, 1, 0, 0)]
        [TestCase(3, 0, 1, 1, -3)]
        [TestCase(4, 0, 1, 1, -4)]
        [TestCase(6, 0, 1, 2, -7)]
        [TestCase(6, 0, -1, 0, 4)]
        [TestCase(6, -1, 0, 0, 0)]
        [TestCase(6, 1, 0, 0, 0)]
        [TestCase(6, -1, 1, 0, -5)]
        [TestCase(6, 1, 1, 3, -4)]
        [TestCase(6, -1, -1, 0, 2)]
        [TestCase(6, 1, -1, 0, 4)]
        public void WildlifeContactTracksABentHoodInWholePixels(int step, int dx, int dy, int x, int y)
        {
            zone = Attach("Overworld.2.3.0");
            var from = zone.GetCell(X, Y);
            var to = zone.GetCell(X + dx, Y + dy);
            var bent = AfflictionPose.Sample(BodyAffliction.Poison, step);
            Assert.AreEqual(new Vector3(x, y, 0) / 16f, EnvironmentSpriteRenderer.BentReach(bent, from, to));
            var tall = AfflictionPose.Sample(BodyAffliction.Shock, 3);
            Assert.AreEqual(Vector3.zero, EnvironmentSpriteRenderer.BentReach(tall, from, to));
            if (dy == 0) return;
            if (x > 0)
            {
                Add("Magpie", X + 1, Y);
                Assert.AreEqual(new Vector3(0, y, 0) / 16f, EnvironmentSpriteRenderer.BentReach(bent, from, to));
            }
            if (dx == 0) return;
            var corner = zone.GetCell(X, Y + dy);
            corner.IsVisible = false;
            Assert.AreEqual(Vector3.zero, EnvironmentSpriteRenderer.BentReach(bent, from, to));
            corner.IsVisible = true;
            Add("Reedfrog", X, Y + dy);
            Assert.AreEqual(Vector3.zero, EnvironmentSpriteRenderer.BentReach(bent, from, to));
        }

        [TestCase(0, -11)]
        [TestCase(1, 11)]
        [TestCase(-1, -11)]
        public void WildlifeContactKeepsTheMissOffACounteringFace(int dy, int lane)
        {
            zone = Attach("Overworld.2.3.0");
            var actor = Add("SimaSteward");
            var target = Add("Player", X + 1, Y + dy);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var grid = new GameObject("Counters", typeof(Grid));
            var go = new GameObject("FX", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform);
            var map = go.GetComponent<Tilemap>();
            var fx = new AsciiFxRenderer(map) { CompactReadouts = true, WildlifeMissLane = env.WildlifeMissLane };
            var here = new Vector3Int(X, Zone.Height - 1 - Y, 0);
            var there = here + new Vector3Int(1, -dy, 0);
            try
            {
                AsciiFxBus.Clear();
                fx.SetZone(zone);
                using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                    AsciiFxBus.EmitParticle(zone, X, Y, '-', "&y", .15f);
                using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                {
                    EntityVisualHooks.EmitAttack(actor, target, zone);
                    EntityVisualHooks.EmitDamage(target, actor, zone, 2, false);
                    AsciiFxBus.EmitParticle(zone, X + 1, Y + dy, '-', "&y", .15f);
                }
                fx.Update(0);
                Assert.True(map.HasTile(here));
                Assert.True(map.HasTile(there));
                Assert.AreSame(map.GetTile(here), map.GetTile(there));
                Assert.AreEqual(map.GetColor(there), map.GetColor(here));
                var m = map.GetTransformMatrix(here);
                Assert.AreEqual(.5f, m.m00);
                Assert.AreEqual(.5f, m.m11);
                Assert.AreEqual(lane / 16f, m.m13);
                Assert.AreEqual(Matrix4x4.identity, map.GetTransformMatrix(there));
                fx.Update(.125f);
                Assert.AreEqual(m, map.GetTransformMatrix(here));
                fx.Update(.035f);
                Assert.False(map.HasTile(here));
                StrikeClock(env)(Time.unscaledTimeAsDouble + .31);
                AsciiFxBus.EmitParticle(zone, X, Y, '-', "&y", .15f);
                fx.Update(0);
                Assert.True(map.HasTile(here));
                Assert.AreEqual(Matrix4x4.identity, map.GetTransformMatrix(here));
                fx.Update(.16f);
                using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                {
                    EntityVisualHooks.EmitAttack(actor, target, zone);
                    AsciiFxBus.EmitParticle(zone, X + 1, Y + dy, '-', "&y", .15f);
                }
                fx.Update(0);
                Assert.True(map.HasTile(there));
                m.m13 = (dy < 0 ? 11 : -11) / 16f;
                Assert.AreEqual(m, map.GetTransformMatrix(there));
                fx.CompactReadouts = false;
                fx.Update(0);
                Assert.AreEqual(Matrix4x4.identity, map.GetTransformMatrix(there));
                fx.Update(.16f);
                Assert.False(map.HasTile(there));
            }
            finally
            {
                fx.CompactReadouts = false;
                AsciiFxBus.Clear();
                Object.DestroyImmediate(grid);
            }
        }

        [TestCase("Scorpion", "16.13", false, 0)]
        [TestCase("Scorpion", "16.13", true, 1)]
        [TestCase("Viper", "11.3", false, -1)]
        [TestCase("Viper", "16.13", true, 0)]
        [TestCase("Magpie", "11.3", false, 0)]
        [TestCase("Magpie", "11.3", true, -1)]
        [TestCase("Reedfrog", "16.8", false, 1)]
        [TestCase("Reedfrog", "11.3", true, 0)]
        [TestCase("GinFrog", "2.3", true, 0)]
        [TestCase("GinFrog", "16.8", false, -1)]
        public void WildlifeContactKeepsASecondWeaponMissClearOfTheHit(
            string id, string region, bool missFirst, int dy)
        {
            zone = Attach("Overworld." + region + ".0");
            var actor = Add(id);
            var target = Add("Player", X - 1, Y + dy);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var grid = new GameObject("Paired weapons", typeof(Grid));
            var go = new GameObject("FX", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform);
            var map = go.GetComponent<Tilemap>();
            var fx = new AsciiFxRenderer(map) { CompactReadouts = true, WildlifeMissLane = env.WildlifeMissLane };
            var there = new Vector3Int(X - 1, Zone.Height - 1 - Y - dy, 0);
            try
            {
                AsciiFxBus.Clear();
                fx.SetZone(zone);
                using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                {
                    EntityVisualHooks.EmitAttack(actor, target, zone);
                    if (missFirst) AsciiFxBus.EmitParticle(zone, X - 1, Y + dy, '-', "&y", .15f);
                    EntityVisualHooks.EmitDamage(target, actor, zone, 1, false);
                    if (!missFirst) AsciiFxBus.EmitParticle(zone, X - 1, Y + dy, '-', "&y", .15f);
                }
                fx.Update(0);
                Assert.True(map.HasTile(there));
                var m = map.GetTransformMatrix(there);
                Assert.AreEqual(.5f, m.m00);
                Assert.AreEqual(.5f, m.m11);
                Assert.AreEqual((dy < 0 ? 11 : -11) / 16f, m.m13);
                fx.Update(.125f);
                Assert.AreEqual(m, map.GetTransformMatrix(there));
                fx.Update(.035f);
                Assert.False(map.HasTile(there));
                StrikeClock(env)(Time.unscaledTimeAsDouble + .31);
                Assert.Zero(env.WildlifeMissLane(zone, X - 1, Y + dy));
            }
            finally
            {
                fx.CompactReadouts = false;
                AsciiFxBus.Clear();
                Object.DestroyImmediate(grid);
            }
        }

        sealed class CyanDecoy : Effect
        {
            public override string DisplayName => "Cyan";
            public override string GetRenderColorOverride() => "&C";
        }

        [TestCase("Magpie", "11.3", WildlifeStrikeArt.Magpie)]
        [TestCase("Reedfrog", "2.3", WildlifeStrikeArt.Reedfrog)]
        [TestCase("Reedfrog", "16.8", WildlifeStrikeArt.MarshReed)]
        [TestCase("Reedfrog", "16.8", WildlifeStrikeArt.NightReed)]
        [TestCase("ReedbackGrazer", "12.11", WildlifeStrikeArt.Grazer)]
        [TestCase("ReedbackGrazer", "11.3", WildlifeStrikeArt.FieldGrazer)]
        [TestCase("ReedbackGrazer", "11.3", WildlifeStrikeArt.NightGrazer)]
        [TestCase("Furrowstalker", "11.3", WildlifeStrikeArt.Stalker)]
        [TestCase("GinFrog", "2.3", WildlifeStrikeArt.Gin)]
        [TestCase("GinFrog", "16.8", WildlifeStrikeArt.MarshGin)]
        [TestCase("GinFrog", "16.8", WildlifeStrikeArt.NightGin)]
        [TestCase("Riverwarden", "16.8", WildlifeStrikeArt.Warden)]
        [TestCase("PrickleBrowGecko", "2.3", WildlifeStrikeArt.Gecko)]
        public void WildlifeContactStunKeepsTheBodyAndReleasesItsTintBeforeTheCounter(
            string id, string region, int row)
        {
            var prior = TurnManager.Active;
            try { CheckStunRelease(id, region, row); }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        void CheckStunRelease(string id, string region, int row)
        {
            zone = Attach("Overworld." + region + ".0");
            Add("Grass");
            var actor = Add(id);
            var target = Add("Player", X - 1, Y);
            using var paint = new Paint(world, zone);
            var clock = new TurnManager();
            int tick = row is WildlifeStrikeArt.NightReed or WildlifeStrikeArt.NightGin
                or WildlifeStrikeArt.NightGrazer ? 9010 : 3610;
            typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock, tick);
            BindStrikes(paint);
            var sample = WildlifeSampler(paint);
            var overlay = (Tilemap)Read(paint, "overlay");
            var at = new Vector3Int(X, Zone.Height - 1 - Y, 0);
            var body = paint.At(X, Y).sprite;
            var usual = overlay.GetColor(at);
            Assert.AreEqual(row, WildlifeStrikeArt.AttackRow(FieldBehaviorArt.Sheet(actor, body), body));
            int step = AfflictionPose.ClockStep + 1;
            var stun = new StunnedEffect();
            Assert.True(actor.ApplyEffect(stun, null, zone));
            var effects = actor.GetPart<StatusEffectsPart>();
            Assert.AreEqual("&C", effects.GetRenderColorOverride());
            sample(step++);
            paint.Step();
            Assert.AreSame(body, paint.At(X, Y).sprite);
            Assert.AreEqual((Color32)QudColorParser.Parse("&C"), (Color32)overlay.GetColor(at));
            Assert.True(effects.RemoveEffect(stun));
            sample(step++);
            paint.Step();
            Assert.AreSame(body, paint.At(X, Y).sprite);
            Assert.AreEqual(usual, overlay.GetColor(at));
            using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
            {
                EntityVisualHooks.EmitAttack(actor, target, zone);
                EntityVisualHooks.EmitDamage(target, actor, zone, 2, false);
            }
            sample(step++);
            CheckContactTile(paint.At(X, Y), row, 0);
            // Losing a strike to stun must not resume the same attack on
            // recovery, even if no time elapsed on the strike clock.
            stun = new StunnedEffect();
            Assert.True(actor.ApplyEffect(stun, null, zone));
            sample(step++);
            paint.Step();
            Assert.AreSame(body, paint.At(X, Y).sprite);
            Assert.AreEqual((Color32)QudColorParser.Parse("&C"), (Color32)overlay.GetColor(at));
            Assert.True(effects.RemoveEffect(stun));
            sample(step++);
            paint.Step();
            sample(step);
            Assert.AreSame(body, paint.At(X, Y).sprite);
            Assert.AreEqual(usual, overlay.GetColor(at));
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            if (row == WildlifeStrikeArt.Grazer)
            {
                Assert.True(actor.ApplyEffect(new CyanDecoy { Duration = 2 }, null, zone));
                paint.Dirty(X, Y);
                paint.Step();
                Assert.AreSame(body, paint.At(X, Y).sprite);
                Assert.AreEqual(usual, overlay.GetColor(at));
            }
            if (row is not (WildlifeStrikeArt.Magpie or WildlifeStrikeArt.Stalker or
                WildlifeStrikeArt.Warden or WildlifeStrikeArt.Gecko)) return;
            Assert.True(actor.ApplyEffect(new CyanDecoy { Duration = 2 }, null, zone));
            Assert.AreEqual("&C", effects.GetRenderColorOverride());
            Assert.False(View().NativeForeground);
        }

        sealed class WardenBlueDecoy : Effect
        {
            public override string DisplayName => "Blue";
            public override string GetRenderColorOverride() => "&B";
        }

        [Test]
        public void WildlifeContactWardenKeepsTheJawOnASecondWetStep()
        {
            zone = Attach("Overworld.3.1.0");
            for (int x = X - 1; x <= X + 1; ++x)
            {
                Add("TepuiStone", x, Y);
                Add("SprayPool", x, Y);
            }
            var animal = Add("Riverwarden", X + 1, Y);
            using var paint = new Paint(world, zone);
            BindStrikes(paint);
            var baseSprite = paint.At(X + 1, Y).sprite;
            Assert.AreEqual("wild_riverwarden", baseSprite.texture.name);
            var sample = WildlifeSampler(paint);
            var overlay = (Tilemap)Read(paint, "overlay");
            var origin = new Vector3Int(X + 1, Zone.Height - 1 - Y, 0);
            var usual = overlay.GetColor(origin);
            var coat = new LiquidCoveredEffect("water", 1);
            Assert.True(animal.ApplyEffect(coat, null, zone));
            var fx = animal.GetPart<StatusEffectsPart>();
            var wet = animal.GetEffect<WetEffect>();
            Assert.NotNull(wet);
            Assert.AreEqual("&B", fx.GetRenderColorOverride(out var source));
            Assert.AreSame(wet, source);
            for (int x = X; x >= X - 1; --x)
            {
                if (x == X - 1) Assert.True(fx.RemoveEffect(coat));
                Assert.True(zone.MoveEntity(animal, x, Y));
                paint.Dirty(x + 1, Y);
                paint.Dirty(x, Y);
                paint.Step();
                Assert.AreSame(animal, View(x, Y).Owner);
                Assert.True(View(x, Y).NativeForeground);
                Assert.AreSame(baseSprite, paint.At(x, Y).sprite);
                Assert.AreEqual(WildlifeStrikeArt.Warden,
                    WildlifeStrikeArt.AttackRow(FieldBehaviorArt.Sheet(animal, baseSprite), baseSprite));
                Assert.True(world.TryGetPresentationSubjectSprite(zone, animal, x, Y, out var portrait, out _));
                Assert.AreSame(baseSprite, portrait);
            }
            var end = new Vector3Int(X - 1, origin.y, 0);
            Assert.AreEqual((Color32)QudColorParser.Parse("&B"), (Color32)overlay.GetColor(end));
            Assert.True(fx.RemoveEffect(wet));
            sample(AfflictionPose.ClockStep + 1);
            paint.Step();
            Assert.AreSame(baseSprite, paint.At(X - 1, Y).sprite);
            Assert.AreEqual(usual, overlay.GetColor(end));
            Assert.True(animal.ApplyEffect(new WardenBlueDecoy { Duration = 2 }, null, zone));
            Assert.AreEqual("&B", fx.GetRenderColorOverride());
            Assert.False(View(X - 1, Y).NativeForeground);
        }

        sealed class StopOnArmor : System.Random
        {
            public override int Next(int minValue, int maxValue) =>
                maxValue == 21 ? 18 : minValue;
            public override int Next(int maxValue) => maxValue == 20 ? 17 : 0;
        }

        [Test]
        public void WildlifeContactSpringsBackOnRealArmorStopWithoutDamage()
        {
            zone = Attach("Overworld.6.5.0");
            Add("Grass");
            var actor = Add("GroveLanternMoth");
            var target = Add("Player", X - 1, Y);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var sample = WildlifeSampler(paint);
            var advance = StrikeClock(env);
            int hp = target.GetStatValue("Hitpoints");
            var prior = EntityVisualHooks.MeleeContactCallback;
            int contacts = 0;
            try
            {
                // Even a throwing optional observer cannot redirect the strike.
                EntityVisualHooks.MeleeContactCallback += (_, _, _) =>
                {
                    ++contacts;
                    throw new System.InvalidOperationException("Test observer");
                };
                var outcome = CombatSystem.PerformSingleAttack(actor, target, null, true, zone,
                    new StopOnArmor(), emitAttackVisual: true);
                Assert.AreEqual(MeleeStrikeOutcome.ArmorStopped, outcome.Outcome);
                Assert.Zero(outcome.ActualDamage);
                Assert.AreEqual(1, contacts);
                Assert.AreEqual(hp, target.GetStatValue("Hitpoints"));
            }
            finally { EntityVisualHooks.MeleeContactCallback = prior; }
            double start = Time.unscaledTimeAsDouble;
            sample(10000);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Grove, 0);
            advance(start + .075);
            sample(10001);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Grove, 2);
            advance(start + .31);
            sample(10002);
            Assert.AreSame(rest, paint.At(X, Y));

            // Coalesced hands. One penetrating hit is enough for a full clamp.
            using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
            {
                EntityVisualHooks.EmitAttack(actor, target, zone);
                EntityVisualHooks.EmitMeleeContact(actor, target, zone);
                EntityVisualHooks.EmitDamage(target, actor, zone, 1, false);
                EntityVisualHooks.EmitMeleeContact(actor, target, zone);
            }
            advance(start + .075);
            sample(10003);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Grove, 1);

            // A new action owns its own result even on the same screen frame.
            using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                EntityVisualHooks.EmitAttack(actor, target, zone);
            using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                EntityVisualHooks.EmitMeleeContact(actor, target, zone);
            sample(10004);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Grove, 5);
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

        [Test]
        public void WildlifeContactKeepsTheExtraTurnsOutOfOtherRows()
        {
            var texture = Resources.Load<Texture2D>("Sprites/Live16x24/WildlifeProfiles/wildlife_contacts");
            Assert.NotNull(texture);
            Assert.AreEqual(448, texture.width);
            Assert.AreEqual(192, texture.height);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.AreEqual(1, texture.mipmapCount);
            int count = 0;
            using (var art = new WildlifeStrikeArt())
            using (var mask = new BodySample())
            {
                for (int row = WildlifeStrikeArt.Hound; row <= WildlifeStrikeArt.Grove; ++row)
                {
                    Assert.IsNull(art.Frame(row, 0));
                    art.Prepare(row);
                    int length = row <= WildlifeStrikeArt.Steward ? 14 : 10;
                    for (int i = 0; i < length; ++i)
                    {
                        var tile = art.Frame(row, i);
                        CheckContactTile(tile, row, i);
                        Assert.True(art.IsContact(tile));
                        Assert.True(mask.Read(tile.sprite));
                        art.Prepare(row);
                        Assert.AreSame(tile, art.Frame(row, i));
                        ++count;
                    }
                    Assert.IsNull(art.Frame(row, length));
                    Assert.IsNull(art.Frame(row, -1));
                }
                Assert.IsNull(art.Frame(0, 0));
                Assert.IsNull(art.Frame(WildlifeStrikeArt.Flight, 0));
                Assert.AreEqual(68, count);
            }
            Assert.True(texture);
        }

        [Test]
        public void WildlifeContactBakesEachFieldRowOnceWithoutActivatingOlderSheets()
        {
            var texture = Resources.Load<Texture2D>("Sprites/Live16x24/WildlifeProfiles/wildlife_riposte");
            Assert.NotNull(texture);
            Assert.AreEqual(640, texture.width);
            Assert.AreEqual(320, texture.height);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.AreEqual(1, texture.mipmapCount);
            using (var art = new WildlifeStrikeArt())
            using (var sample = new BodySample())
            {
                for (int row = WildlifeStrikeArt.Viper; row <= WildlifeStrikeArt.NightReed; ++row)
                {
                    Assert.IsNull(art.Frame(row, 0));
                    art.Prepare(row);
                    for (int i = 0; i < 20; ++i)
                    {
                        var tile = art.Frame(row, i);
                        CheckContactTile(tile, row, i);
                        Assert.True(art.IsContact(tile));
                        Assert.True(sample.Read(tile.sprite));
                        art.Prepare(row);
                        Assert.AreSame(tile, art.Frame(row, i));
                    }
                    Assert.IsNull(art.Frame(row, 20));
                }
                Assert.IsNull(art.Frame(WildlifeStrikeArt.Grove, 0));
                Assert.IsNull(art.Frame(WildlifeStrikeArt.Flight, 0));
            }
            Assert.True(texture);
        }

        [Test]
        public void WildlifeContactLeavesOffRegionAndOlderAnimalsOnTheirOwnTiles()
        {
            zone = Attach("Overworld.16.13.0");
            var grazer = Add("ReedbackGrazer");
            var elder = Add("OldRiverwarden", X + 1, Y);
            using var paint = new Paint(world, zone);
            BindStrikes(paint);
            var symbol = paint.At(X, Y).sprite;
            Assert.AreEqual("Live16x24 World Glyph Fallback", symbol.texture.name);
            Assert.IsNull(FieldBehaviorArt.Sheet(grazer, symbol));
            Assert.IsNull(FieldBehaviorArt.Sheet(elder, paint.At(X + 1, Y).sprite));
            Assert.AreEqual(-1, WildlifeStrikeArt.AttackRow("ReedbackGrazer", symbol));
            Assert.AreEqual(-1, WildlifeStrikeArt.AttackRow("OldRiverwarden", paint.At(X + 1, Y).sprite));
        }

        [Test]
        public void WildlifeContactSeizeOwnsTheJawUntilRelease()
        {
            zone = Attach("Overworld.16.8.0");
            var animal = Add("Riverwarden");
            var hero = Add("Player", X - 1, Y);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            int step = 100000;
            var sample = WildlifeSampler(paint);
            void Hit()
            {
                using var scope = MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary);
                EntityVisualHooks.EmitAttack(animal, hero, zone);
                EntityVisualHooks.EmitDamage(hero, animal, zone, 1, false);
            }
            Hit();
            sample(step++);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Warden, 0);
            var grip = new GrappledEffect(animal, 0);
            Assert.True(hero.ApplyEffect(grip, animal, zone));
            sample(step++);
            Assert.AreSame(rest, paint.At(X, Y));
            Hit();
            sample(step++);
            Assert.AreSame(rest, paint.At(X, Y));
            Assert.True(hero.GetPart<StatusEffectsPart>().RemoveEffect(grip));
            sample(step++);
            Assert.AreSame(rest, paint.At(X, Y), "The canceled jaw must stay canceled");
            Hit();
            sample(step);
            CheckContactTile(paint.At(X, Y), WildlifeStrikeArt.Warden, 0);
            Assert.True(StrikeClock(env)(Time.unscaledTimeAsDouble + .31));
        }

        [TestCase("ReedbackGrazer", "11.3", WildlifeStrikeArt.FieldGrazer)]
        [TestCase("Furrowstalker", "11.3", WildlifeStrikeArt.Stalker)]
        [TestCase("GinFrog", "16.8", WildlifeStrikeArt.MarshGin)]
        [TestCase("Riverwarden", "16.8", WildlifeStrikeArt.Warden)]
        [TestCase("PrickleBrowGecko", "2.3", WildlifeStrikeArt.Gecko)]
        public void WildlifeContactTucksAgainstEitherNeighborOrFog(string id, string region, int row)
        {
            var prior = TurnManager.Active;
            try { CheckCornerOccupancy(id, region, row); }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        void CheckCornerOccupancy(string id, string region, int row)
        {
            zone = Attach("Overworld." + region + ".0");
            Add("Grass");
            var actor = Add(id);
            var target = Add("Player", X - 1, Y - 1);
            using var paint = new Paint(world, zone);
            // Match the day rows under test. Paint constructs its own clock.
            var clock = new TurnManager();
            typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock, 3610);
            Assert.AreEqual(3610, WorldClock.CurrentTick);
            var env = BindStrikes(paint);
            var advance = StrikeClock(env);
            var sample = WildlifeSampler(paint);
            int step = 5000;
            var rest = paint.At(X, Y);
            var at = zone.GetCell(X, Y);
            var side = zone.GetCell(X - 1, Y);
            var above = zone.GetCell(X, Y - 1);
            void Check(int first, int press, bool close = false)
            {
                using (MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary))
                {
                    EntityVisualHooks.EmitAttack(actor, target, zone);
                    EntityVisualHooks.EmitDamage(target, actor, zone, 1, false);
                }
                double start = Time.unscaledTimeAsDouble;
                sample(++step);
                CheckContactTile(paint.At(X, Y), row, first);
                if (close) above.IsVisible = false;
                advance(start + .075);
                sample(++step);
                CheckContactTile(paint.At(X, Y), row, press);
                advance(start + .31);
                sample(++step);
                Assert.AreSame(rest, paint.At(X, Y));
                Assert.AreSame(actor, at.GetTopVisibleObject());
            }

            Check(21, 23);
            Check(21, 20, close: true);
            Check(10, 20);
            above.IsVisible = true;
            var other = Add("Scorpion", side.X, side.Y);
            Check(10, 20);
            Assert.True(zone.MoveEntity(other, above.X, above.Y));
            Check(10, 20);
            zone.RemoveEntity(other);
            side.Explored = false;
            Check(10, 20);
            side.Explored = true;
            Check(21, 23);
        }

        [TestCase(WildlifeStrikeArt.FieldGrazer)]
        [TestCase(WildlifeStrikeArt.MarshGin)]
        public void WildlifeContactPassesThroughDuskWithItsOwner(int day)
        {
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                var tick = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                const int end = PeatWorksRelief.DuskSteps;
                int length = WorldClock.BandLengthTicks;
                using var art = new WildlifeStrikeArt();
                for (int step = 0; step <= end; ++step)
                {
                    int t = 2 * length + (step - end / 2) * (2 * length / 3) / end;
                    tick.SetValue(clock, t);
                    Assert.AreEqual(step, PeatWorksRelief.LightStep(t));
                    int row = step < end / 2 ? day : day + 1;
                    art.Prepare(row);
                    var tile = art.PaintedFrame(row, 0);
                    Assert.True(art.IsContact(tile));
                    var sheet = tile.sprite.texture;
                    Assert.AreEqual(FilterMode.Point, sheet.filterMode);
                    Assert.AreEqual(1, sheet.mipmapCount);
                    uint version = sheet.updateCount;
                    for (int i = 0; i < 29; i++)
                    {
                        var source = art.Frame(row, i);
                        CheckContactTile(source, row, i);
                        Assert.AreSame(sheet, art.PaintedFrame(row, i).sprite.texture);
                        if (step is 0 or end) Assert.AreSame(source, art.PaintedFrame(row, i));
                    }
                    Assert.AreEqual(version, sheet.updateCount);
                    Assert.IsNull(art.Frame(row, 29));
                    if (step is 0 or end) continue;
                    var original = art.Frame(row, 0).sprite.texture;
                    Assert.AreNotSame(original, sheet);
                    var src = original.GetPixelData<Color32>(0);
                    var dst = sheet.GetPixelData<Color32>(0);
                    int start = (WildlifeStrikeArt.Gecko - day) * dst.Length;
                    byte Mix(byte a, byte b) => (byte)((a * (end - step) + b * step) / end);
                    for (int i = 0; i < dst.Length; ++i)
                    {
                        var d = src[start + i];
                        var n = src[start + i - dst.Length];
                        var p = dst[i];
                        if (p.a == d.a && d.a == n.a && (p.a == 0 || p.r == Mix(d.r, n.r) &&
                            p.g == Mix(d.g, n.g) && p.b == Mix(d.b, n.b))) continue;
                        Assert.Fail($"Field strike {row}, light {step}, texel {i}");
                    }
                }
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [Test]
        public void WildlifeContactSkipsOtherCellsOfTheGroveSheet()
        {
            zone = Attach("Overworld.6.5.0");
            var actor = Add("GroveLanternMoth");
            using var paint = new Paint(world, zone);
            BindStrikes(paint);
            var hover = paint.At(X, Y).sprite;
            var id = FieldBehaviorArt.Sheet(actor, hover);
            Assert.AreEqual("GroveLanternMoth-Grove", id);
            Assert.AreEqual(WildlifeStrikeArt.Grove, WildlifeStrikeArt.AttackRow(id, hover));
            foreach (var y in new[] { 0, 24, 48, 72, 120, 144, 168, 192 })
            {
                var visit = Sprite.Create(hover.texture, new Rect(176, y, 16, 24), Vector2.one * .5f, 16);
                try
                {
                    Assert.AreEqual(-1, WildlifeStrikeArt.AttackRow(id, visit));
                    Assert.IsNull(FieldBehaviorArt.Sheet(actor, visit));
                }
                finally { Object.DestroyImmediate(visit); }
            }
            Assert.AreEqual(-1, WildlifeStrikeArt.AttackRow(id, null));
        }

        [Test]
        public void WildlifeContactTouchesBothTravelerViewsAndKeepsTheMissBarFree()
        {
            using var figures = new PeatWorksFigures();
            using var art = new WildlifeStrikeArt();
            using var tip = new BodySample();
            using var still = new BodySample();
            using var hurt = new BodySample();
            Assert.True(still.Read(figures.Traveler.GetFrame(EntityVisualState.Idle, Face.South, 0)));
            Assert.True(hurt.Read(figures.Traveler.GetFrame(EntityVisualState.Hurt, Face.South, 0)));
            CheckBounds();
            var rest = Resources.Load<Texture2D>("Sprites/Live16x24/opening-base");
            var moves = Resources.Load<Texture2D>("Sprites/Live16x24/opening-motion");
            var opening = Sprite.Create(rest, new Rect(0, rest.height - 24, 16, 24), Vector2.one * .5f, 16);
            var reaction = Sprite.Create(moves, new Rect(48, moves.height - 24, 16, 24), Vector2.one * .5f, 16);
            try
            {
                Assert.True(still.Read(opening));
                Assert.True(hurt.Read(reaction));
                CheckBounds();
            }
            finally
            {
                Object.DestroyImmediate(opening);
                Object.DestroyImmediate(reaction);
            }

            void CheckBounds()
            {
                for (int row = WildlifeStrikeArt.Hound; row <= WildlifeStrikeArt.Gecko; ++row)
                {
                    art.Prepare(row);
                    for (int dx = -1; dx <= 1; ++dx)
                    for (int dy = -1; dy <= 1; ++dy)
                    {
                        if (dx == 0 && dy == 0) continue;
                        bool west = dx < 0 || dx == 0 && row is not (WildlifeStrikeArt.Hound or
                            WildlifeStrikeArt.Viper or WildlifeStrikeArt.FieldSnake or WildlifeStrikeArt.Magpie);
                        // Opening contact, the sustained press on the new rows
                        // and all three short miss poses.
                        for (int i = row >= WildlifeStrikeArt.Grazer ? -2 : -1; i <= 2; ++i)
                        for (int corner = 0; corner <= (i < 0 && dx != 0 && dy != 0 &&
                            row >= WildlifeStrikeArt.Grazer ? 1 : 0); ++corner)
                        {
                            bool hit = i < 0;
                            int cel = EnvironmentSpriteRenderer.StrikeCel(row, hit ? -i - 1 : i, hit,
                                dx, dy, west, out var offset, corner != 0);
                            Assert.True(tip.Read(art.Frame(row, cel).sprite));
                            int x0 = Mathf.RoundToInt(16 * offset.x) - 8 - 16 * dx;
                            int y0 = Mathf.RoundToInt(16 * offset.y) - 4 + 24 * dy;
                            int left = 0, right = 0, stillLeft = 0, stillRight = 0, obscured = 0;
                            for (int x = tip.Left; x <= tip.Right; ++x)
                            for (int y = tip.Foot; y <= tip.Crown; ++y)
                            {
                                if (tip.Pixel(x, y).a == 0) continue;
                                int u = (west ? x : 31 - x) + x0;
                                int v = y + y0;
                                if (hit)
                                {
                                    if (hurt.Pixel(u, v).a > 0) ++left;
                                    if (hurt.Pixel(15 - u, v).a > 0) ++right;
                                    if (still.Pixel(u, v).a > 0) ++stillLeft;
                                    if (still.Pixel(15 - u, v).a > 0) ++stillRight;
                                    continue;
                                }
                                // A one-pixel interaction rim and one open
                                // pixel must fit before the hood or miss cue.
                                for (int j = -2; j <= 2; ++j)
                                for (int k = Mathf.Abs(j) - 2; k <= 2 - Mathf.Abs(j); ++k)
                                    if (still.Pixel(u+j, v+k).a > 0 || still.Pixel(15-u-j, v+k).a > 0 ||
                                        (uint)(u+j) < 16 && v+k >= 10 && v+k < 14) ++obscured;
                            }
                            string note = $"row {row}, cel {cel}, target ({dx},{dy})";
                            if (hit)
                            {
                                Assert.Greater(Mathf.Min(left, right), 0, note);
                                Assert.Greater(Mathf.Min(stillLeft, stillRight), 0, "Armor stop " + note);
                            }
                            else Assert.Zero(obscured, note);
                        }
                    }
                }
            }
        }
    }
}
