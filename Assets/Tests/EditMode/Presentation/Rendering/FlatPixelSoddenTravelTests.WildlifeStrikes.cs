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
        // Paint owns the real environment renderer and invokes OnDestroy on disposal.
        // This inactive EditMode fixture needs its event bindings installed explicitly.
        static EnvironmentSpriteRenderer BindStrikes(Paint paint)
        {
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable", I).Invoke(env, null);
            return env;
        }

        static System.Func<double, bool> StrikeClock(EnvironmentSpriteRenderer env) =>
            (System.Func<double, bool>)typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStrikes", I)
                .CreateDelegate(typeof(System.Func<double, bool>), env);

        static Matrix4x4 StrikeMatrix(Paint paint, int x = X, int y = Y)
        {
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var map = (Tilemap)Read(env, "_overlayTilemap");
            var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
            Assert.True(map.HasTile(pos), $"Missing actor at ({x}, {y})");
            return map.GetTransformMatrix(pos);
        }

        static void CheckStrikeSide(Matrix4x4 matrix, bool west, string moment)
        {
            Assert.Greater(matrix.m11, 0, moment);
            Assert.Greater(matrix.m00 * (west ? -1 : 1), 0, moment);
        }

        static void CheckStrikeTile(Tile tile, int row, int cel)
        {
            Assert.True(tile && tile.sprite);
            Assert.AreEqual("wildlife_strikes", tile.sprite.texture.name);
            Assert.AreEqual(new Rect(32 * cel, 32 * (6 - row), 32, 32), tile.sprite.rect);
            Assert.AreEqual(new Vector2(16, 16), tile.sprite.pivot);
            Assert.AreEqual(16, tile.sprite.pixelsPerUnit);
            Assert.AreEqual(TileFlags.None, tile.flags);
            Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
            Assert.AreEqual(Matrix4x4.identity, tile.transform, "A shared cel must not inherit an actor's aim");
        }

        [TestCase("SkySari", "2.3", 0)]
        [TestCase("BrocchiniaSentinel", "2.3", 1)]
        [TestCase("SummitSinger", "2.3", 2)]
        [TestCase("MawToad", "2.2", 3)]
        [TestCase("MawToad", "17.7", 4)]
        [TestCase("GlasspaneFrog", "2.1", 5)]
        public void WildlifeStrikeKeepsBothProfilesThroughEveryAdjacentTarget(string id, string region, int row)
        {
            if (id == "GlasspaneFrog") manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            zone = Attach("Overworld." + region + ".0");
            Add("Grass");
            var animal = Add(id);
            var target = Add("Player", X + 2, Y);
            var render = animal.GetPart<RenderPart>();
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var from = zone.GetEntityCell(animal);
            Assert.AreEqual(row, WildlifeStrikeArt.Row(WildlifeStrikeArt.Profile(animal, rest.sprite)));
            var ground = paint.GroundAt(X, Y);
            var footing = paint.DecorationAt(X, Y);
            var sample = WildlifeSampler(paint);
            var advance = StrikeClock(env);
            int step = 100000, tick = WorldClock.CurrentTick;
            var times = new[] { .075, .120, .180, .250, .310 };
            // Place the defender first. Give vertical attacks both previous sides.
            // For diagonals leave the saved heading vertical to exercise the cell delta.
            foreach (int side in new[] { -1, 1 })
            foreach (int dx in new[] { side, 0 })
            for (int dy = -1; dy <= 1; ++dy)
            {
                if (dx == 0 && dy == 0) continue;
                var old = zone.GetEntityCell(target);
                Assert.True(zone.MoveEntity(target, X + dx, Y + dy));
                paint.Dirty(old.X, old.Y);
                paint.Dirty(X + dx, Y + dy);
                paint.Step();
                bool west = side < 0;
                render.VisualFacing = (dx == 0 ? west : !west) ? Face.West : Face.East;
                sample(++step);
                render.VisualFacing = dy < 0 ? Face.North : dy > 0 ? Face.South : west ? Face.West : Face.East;
                var before = SavedAnimal(animal);
                var defender = SavedAnimal(target);
                int version = zone.EntityVersion;
                bool high = dy < 0;
                bool straight = dx == 0;
                if (dx != 0 && dy != 0)
                {
                    foreach (var c in new[] { zone.GetCell(X + dx,Y), zone.GetCell(X,Y + dy) })
                        c.Explored = c.IsVisible = true;
                }
                foreach (bool hit in new[] { true, false })
                {
                    EntityVisualHooks.EmitAttack(animal, target, zone);
                    if (hit) EntityVisualHooks.EmitDamage(target, animal, zone, 3, false);
                    double start = Time.unscaledTimeAsDouble;
                    sample(++step);
                    int[] cells = (hit, dy, straight) switch
                    {
                        (false, 0, _) => new[] { 5, 6, 13 },
                        (false, -1, _) => new[] { 14, 15, 13 },
                        (false, _, _) => new[] { 16, 17, 13 },
                        (true, 0, _) => new[] { 0, 1, 2 },
                        (true, -1, true) => new[] { 7, 9, 25 },
                        (true, 1, true) => new[] { 8, 18, 26 },
                        (true, -1, false) => new[] { 21, 23, 27 },
                        _ => new[] { 22, 24, 28 }
                    };
                    CheckStrikeTile(paint.At(X, Y), row, cells[0]);
                    var matrix = StrikeMatrix(paint);
                    CheckStrikeSide(matrix, west, $"Contact {id} ({dx},{dy}) hit={hit}");
                    Assert.AreSame(rest.sprite, env.DisclosedBody(animal, from), "Blade entry needs the unpadded body");
                    Assert.AreSame(ground, paint.GroundAt(X, Y));
                    Assert.AreSame(footing, paint.DecorationAt(X, Y));
                    int x = hit && dy > 0 && row == WildlifeStrikeArt.Sentinel ? 2 * dx : 0;
                    int y = !hit || dy == 0 || row == WildlifeStrikeArt.Sentinel ? 0 :
                        !high ? -2 : row is WildlifeStrikeArt.Singer or WildlifeStrikeArt.Glass ? 2 : 0;
                    Assert.AreEqual(x, matrix.m03 * 16);
                    Assert.AreEqual(y, matrix.m13 * 16);
                    for (int i = 0; i < times.Length; ++i)
                    {
                        Assert.True(advance(start + times[i]), $"Missing transition at {times[i]} s");
                        sample(++step);
                        CheckStrikeSide(StrikeMatrix(paint), west, "Withdrawal");
                        if (i == 4) Assert.AreSame(rest, paint.At(X, Y));
                        else CheckStrikeTile(paint.At(X, Y), row, i < 2 ? cells[i + 1] : i + 1);
                        var pose = StrikeMatrix(paint);
                        Assert.AreEqual(i == 0 ? x : 0, pose.m03 * 16, "Hold the working end for one beat");
                        Assert.AreEqual(i == 0 ? y : 0, pose.m13 * 16, "No extra travel in recovery");
                    }
                    Assert.AreEqual(Vector3.zero, env.TileActorOffset(animal, from, out _, out _));
                    Assert.AreEqual(0f, StrikeMatrix(paint).m03);
                    Assert.AreEqual(0f, StrikeMatrix(paint).m13);
                }
                Assert.AreEqual(version, zone.EntityVersion);
                CollectionAssert.AreEqual(before, SavedAnimal(animal));
                CollectionAssert.AreEqual(defender, SavedAnimal(target));
            }
            Assert.AreEqual(tick, WorldClock.CurrentTick);
        }

        [TestCase(-1, -1)]
        [TestCase(1, 1)]
        public void WildlifeStrikeRimTracksTheFirstSubmittedDrawingAndRelease(int dx, int dy)
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("SummitSinger");
            var player = Add("Player", X + dx, Y + dy);
            foreach (var c in new[] { zone.GetCell(X + dx,Y), zone.GetCell(X,Y + dy) })
                c.IsVisible = c.Explored = true;
            var render = animal.GetPart<RenderPart>();
            render.VisualFacing = dx < 0 ? Face.East : Face.West;
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var pos = new Vector3Int(X, Zone.Height - 1 - Y, 0);
            var lids = paint.Renderer.transform.parent.Find("Stationary eyelids").GetComponent<Tilemap>();
            var cycle = lids.GetTile(pos);
            Assert.True(cycle);
            var root = new GameObject("Strike rim");
            try
            {
                using var cues = new NearbyInteractionCues(root.transform, null, 0, env);
                cues.Refresh(player, zone);
                var rim = root.GetComponentInChildren<SpriteRenderer>();
                Assert.AreSame(rest.sprite, rim.sprite);
                var origin = rim.transform.position;
                var props = new MaterialPropertyBlock();
                void CheckRim()
                {
                    cues.Refresh(player, zone);
                    Assert.AreEqual(1, cues.Count);
                    Assert.AreSame(paint.At(X, Y).sprite, rim.sprite);
                    var matrix = StrikeMatrix(paint);
                    var rect = rim.sprite.rect;
                    rim.GetPropertyBlock(props);
                    Assert.AreEqual(new Vector4(rect.x, rect.y, rect.width, rect.height), props.GetVector("_Box"));
                    Assert.AreEqual(dx, props.GetVector("_NearbyFacing").x * rim.transform.localScale.x);
                    Assert.AreEqual(origin + new Vector3(matrix.m03, matrix.m13, 0), rim.transform.position);
                    CheckStrikeSide(matrix, dx < 0, "Rim side");
                }
                render.VisualFacing = dy < 0 ? Face.North : Face.South;
                EntityVisualHooks.EmitAttack(animal, player, zone);
                EntityVisualHooks.EmitDamage(player, animal, zone, 1, false);
                CheckRim(); // Refresh runs before the environment's LateUpdate.
                var contact = paint.At(X, Y);
                CheckStrikeTile(contact, 2, dy < 0 ? 21 : 22);
                Assert.AreNotEqual(origin, rim.transform.position);
                Assert.False(lids.HasTile(pos));
                paint.Renderer.MarkDirty();
                paint.Step();
                CheckRim();
                Assert.AreSame(contact, paint.At(X, Y));
                Assert.False(lids.HasTile(pos));
                Assert.True(StrikeClock(env)(Time.unscaledTimeAsDouble + .32));
                WildlifeSampler(paint)(100001);
                CheckRim();
                Assert.AreSame(rest, paint.At(X, Y));
                Assert.AreEqual(origin, rim.transform.position);
                Assert.AreSame(cycle, lids.GetTile(pos));
                Assert.AreEqual(StrikeMatrix(paint), lids.GetTransformMatrix(pos));
                zone.GetEntityCell(animal).IsVisible = false;
                cues.Refresh(player, zone);
                Assert.Zero(cues.Count);
                Assert.False(rim.enabled);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("actor")]
        [TestCase("target")]
        [TestCase("occlusion")]
        [TestCase("variant")]
        [TestCase("swap")]
        [TestCase("pause")]
        [TestCase("zone")]
        public void WildlifeStrikeCannotResumeAfterOneInterruptedPaint(string cause)
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("SummitSinger");
            var target = Add("Player", X + 1, Y);
            var from = zone.GetEntityCell(animal);
            var to = zone.GetEntityCell(target);
            var render = animal.GetPart<RenderPart>();
            render.VisualFacing = Face.East;
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var sample = WildlifeSampler(paint);
            EntityVisualHooks.EmitAttack(animal, target, zone);
            EntityVisualHooks.EmitDamage(target, animal, zone, 2, false);
            sample(100000);
            CheckStrikeTile(paint.At(X, Y), 2, 0);
            void Repaint()
            {
                paint.Dirty(X, Y);
                paint.Dirty(X + 1, Y);
                paint.Step();
            }

            // Do not advance the animation clock between these two paints.
            // The interruption itself must retire the take, even at > 12 Hz.
            switch (cause)
            {
                case "actor":
                    from.IsVisible = false;
                    Repaint();
                    Assert.IsNull(env.DisclosedBody(animal, from));
                    from.IsVisible = true;
                    break;
                case "target":
                    to.Explored = false;
                    Repaint();
                    to.Explored = true;
                    break;
                case "occlusion":
                    var cover = Add("BrocchiniaSentinel", X + 1, Y);
                    cover.GetPart<RenderPart>().RenderLayer = 100;
                    Assert.AreSame(cover, to.GetTopVisibleObject());
                    Repaint();
                    EntityVisualHooks.EmitAttack(animal, target, zone);
                    Assert.True(zone.RemoveEntity(cover));
                    break;
                case "variant":
                    var original = render.VisualVariant;
                    render.VisualVariant = "replacement";
                    Repaint();
                    Assert.AreNotSame(rest, paint.At(X, Y));
                    render.VisualVariant = original;
                    break;
                case "swap":
                    Assert.True(zone.RemoveEntity(animal));
                    var other = Add("SummitSinger");
                    other.GetPart<RenderPart>().VisualFacing = Face.West;
                    Repaint();
                    Assert.AreSame(rest, paint.At(X, Y));
                    Assert.IsNull(env.DisclosedBody(animal, from));
                    Assert.AreSame(rest.sprite, env.DisclosedBody(other, from));
                    CheckStrikeSide(StrikeMatrix(paint), true, "New occupant");
                    Assert.True(zone.RemoveEntity(other));
                    Assert.True(zone.AddEntity(animal, X, Y));
                    break;
                case "pause":
                    paint.Renderer.Paused = true;
                    paint.Step();
                    Assert.IsNull(paint.At(X, Y));
                    paint.Renderer.Paused = false;
                    break;
                case "zone":
                    var home = zone;
                    zone = Attach("Overworld.2.2.0");
                    Add("Grass");
                    Add("BrocchiniaSentinel");
                    paint.Renderer.SetZone(zone);
                    paint.Step();
                    manager.SetActiveZone(home);
                    zone = home;
                    paint.Renderer.SetZone(home);
                    break;
                default: Assert.Fail(cause); break;
            }
            Repaint();
            Assert.AreSame(rest, paint.At(X, Y), cause);
            CheckStrikeSide(StrikeMatrix(paint), false, "Returning actor");
            Assert.False(StrikeClock(env)(Time.unscaledTimeAsDouble + .08), "Stale recovery survived " + cause);
            sample(100001);
            Assert.AreSame(rest, paint.At(X, Y));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WildlifeStrikeResolvesAtThePaidDestinationBeforeOrDuringAStride(bool paintBetween)
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            Add("Grass", X + 1, Y);
            var animal = Add("BrocchiniaSentinel");
            var player = Add("Player", X + 2, Y);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var sample = WildlifeSampler(paint);
            var rest = paint.At(X, Y);
            EntityVisualHooks.MovedCallback += env.MoveTileActor;
            try
            {
                Assert.True(MovementSystem.TryMove(animal, zone, 1, 0));
                Assert.AreSame(zone.GetCell(X + 1, Y), zone.GetEntityCell(animal));
                if (paintBetween)
                {
                    paint.Step();
                    Write(env, "_walkClock", .05f);
                    sample(100000);
                    Assert.Less(StrikeMatrix(paint, X + 1).m03, -.02f, "Expected a moving body");
                }
                var saved = SavedAnimal(animal);
                EntityVisualHooks.EmitAttack(animal, player, zone);
                EntityVisualHooks.EmitDamage(player, animal, zone, 2, false);
                if (!paintBetween) paint.Step();
                env.PrepareNearbyBodies(zone);
                CheckStrikeTile(paint.At(X + 1, Y), 1, 0);
                Assert.AreEqual(Matrix4x4.identity, StrikeMatrix(paint, X + 1), "A walk offset would shorten contact");
                Assert.IsNull(env.DisclosedBody(animal, zone.GetCell(X, Y)));
                CollectionAssert.AreEqual(saved, SavedAnimal(animal));
                Assert.True(MovementSystem.TryMove(animal, zone, -1, 0));
                paint.Step();
                sample(100001);
                Assert.AreSame(rest, paint.At(X, Y));
                Assert.IsNull(env.DisclosedBody(animal, zone.GetCell(X + 1, Y)));
                Assert.False(StrikeClock(env)(Time.unscaledTimeAsDouble + .08), "Do not carry a strike to another cell");
            }
            finally { EntityVisualHooks.MovedCallback -= env.MoveTileActor; }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WildlifeStrikeHandsTheUnderlyingBodyToAnIncomingDagger(bool full)
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("SummitSinger");
            var target = Add("Player", X - 1, Y);
            animal.GetPart<RenderPart>().VisualFacing = Face.West;
            var cell = zone.GetEntityCell(animal);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var rest = paint.At(X, Y);
            var dagger = ToolFieldGuide.ResolveMeleeWeapon(content.Factory.CreateEntity("Dagger"));
            var impact = new MeleeImpact(dagger.Contact, Vector2.right, false, ThrustMaterial.Flesh, 0, dagger);
            env.HoldMeleeHit(animal, cell, false);
            Assert.True(env.TryMeleeEntry(animal, cell, Vector2.right, false, out var expected));
            env.ReleaseMeleeHit();
            paint.Step();
            EntityVisualHooks.EmitAttack(animal, target, zone);
            EntityVisualHooks.EmitDamage(target, animal, zone, 1, false);
            WildlifeSampler(paint)(100000);
            var held = paint.At(X, Y);
            CheckStrikeTile(held, 2, 0);
            env.HoldMeleeHit(animal, cell, false);
            if (full) paint.Renderer.MarkDirty();
            else paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(held, paint.At(X, Y));
            Assert.AreSame(rest.sprite, env.DisclosedBody(animal, cell));
            Assert.True(env.TryMeleeEntry(animal, cell, Vector2.right, false, out var actual));
            Assert.AreEqual(expected, actual, "Padding must not change the dagger's entry point");
            env.AdvanceMeleeHit(impact.Shift, impact.Progress, impact.Contact, impact);
            Assert.AreSame(env.MeleeSurface.Tile, paint.At(X, Y));
            env.ReleaseMeleeHit();
            paint.Step();
            Assert.AreSame(rest, paint.At(X, Y));
            CheckStrikeSide(StrikeMatrix(paint), true, "Release after counter");
            Assert.False(StrikeClock(env)(Time.unscaledTimeAsDouble + .08));
        }

        [Test]
        public void WildlifeStrikeOnlyUsesDamageForTheCurrentPairAndNeverClaimsAReplacement()
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("BrocchiniaSentinel");
            var first = Add("SummitSinger", X - 1, Y);
            var next = Add("Player", X + 1, Y);
            var render = animal.GetPart<RenderPart>();
            render.VisualFacing = Face.South;
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var sample = WildlifeSampler(paint);
            var rest = paint.At(X, Y);
            EntityVisualHooks.EmitAttack(animal, first, zone);
            EntityVisualHooks.EmitDamage(first, animal, zone, 3, false);
            sample(100000);
            CheckStrikeTile(paint.At(X, Y), 1, 0);
            CheckStrikeSide(StrikeMatrix(paint), true, "First target");

            EntityVisualHooks.EmitAttack(animal, next, zone);
            EntityVisualHooks.EmitDamage(first, animal, zone, 1, false);
            EntityVisualHooks.EmitDamage(next, first, zone, 4, false);
            EntityVisualHooks.EmitDamage(next, animal, zone, 0, false);
            EntityVisualHooks.EmitDamage(next, animal, new Zone(zone.ZoneID), 3, false);
            sample(100001);
            CheckStrikeTile(paint.At(X, Y), 1, 5);
            CheckStrikeSide(StrikeMatrix(paint), false, "Second target");
            Assert.True(zone.MoveEntity(next, X + 2, Y));
            sample(100002);
            Assert.AreSame(rest, paint.At(X, Y), "An interrupted second action must not uncover the first");
            EntityVisualHooks.EmitAttack(animal, next, zone);
            sample(100003);
            Assert.AreSame(rest, paint.At(X, Y), "No two-cell reach");

            EntityVisualHooks.EmitAttack(animal, first, zone);
            EntityVisualHooks.EmitDamage(first, animal, zone, 6, true);
            Assert.True(zone.RemoveEntity(first));
            sample(100004);
            CheckStrikeTile(paint.At(X, Y), 1, 0);
            var replacement = Add("SummitSinger", X - 1, Y);
            var before = SavedAnimal(replacement);
            sample(100005);
            Assert.AreSame(rest, paint.At(X, Y));
            CollectionAssert.AreEqual(before, SavedAnimal(replacement));
            Assert.False(StrikeClock(env)(Time.unscaledTimeAsDouble + .08));
        }

        [TestCase("BrocchiniaSentinel", "2.3", .32f)]
        [TestCase("SummitSinger", "2.3", .32f)]
        [TestCase("MawToad", "17.0", .32f)]
        [TestCase("SariSnake", "2.3", .62f)]
        public void WildlifeStrikeBankCutawayRequiresTheDisclosedGroundOwner(string species, string region, float opacity)
        {
            zone = Attach("Overworld." + region + ".0");
            var bank = new UpperLevelLayout();
            Assert.True(bank.TryAddSurface(X, Y + 1, UpperSupport.Solid));
            Assert.True(zone.TryInstallUpperLevel(bank));
            var deck = zone.GetCell(X, Y + 1, WalkLevel.Upper);
            deck.IsVisible = deck.Explored = true;
            var lower = zone.GetCell(X, Y);
            var lip = zone.GetCell(X, Y + 1);
            lower.IsVisible = lower.Explored = lip.IsVisible = lip.Explored = true;
            Add("Grass");
            var walker = Add(species);
            var render = walker.GetPart<RenderPart>();
            using var paint = new Paint(world, zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var masonry = (Tilemap)Read(env, "masonry");
            var front = new Vector3Int(X, Zone.Height - 2 - Y, 0);
            var tile = masonry.GetTile(front);
            Assert.True(tile);
            void Check(float alpha)
            {
                paint.Dirty(X, Y);
                paint.Step();
                Assert.AreSame(tile, masonry.GetTile(front));
                Assert.AreEqual(alpha, masonry.GetColor(front).a, .005f);
            }
            Check(opacity);
            render.Visible = false;
            Check(1);
            render.Visible = true;
            Check(opacity);
            lower.IsVisible = false;
            Check(1);
            lower.IsVisible = true;
            lower.Explored = false;
            Check(1);
            lower.Explored = true;
            Check(opacity);
            lip.IsVisible = false;
            paint.Dirty(X, Y + 1);
            Check(1);
            lip.IsVisible = true;
            paint.Dirty(X, Y + 1);
            Check(opacity);
            Assert.True(zone.MoveEntity(walker, X + 1, Y));
            Check(1);
            Assert.AreSame(walker, zone.GetCell(X + 1,Y).GetTopVisibleObject());
        }

        [Test]
        public void WildlifeStrikeSeparatesTheRaisedBodyAndTheGroundOwner()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            var span = new UpperLevelLayout();
            Assert.True(span.TryAddSurface(X, Y, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(span));
            var deck = zone.GetCell(X, Y, WalkLevel.Upper);
            deck.IsVisible = deck.Explored = true;
            Add("Grass");
            var below = Add("SummitSinger");
            below.GetPart<RenderPart>().VisualFacing = Face.East;
            var above = content.Factory.CreateEntity("MawToad");
            above.GetPart<RenderPart>().VisualFacing = Face.West;
            Assert.True(zone.AddEntity(above, X, Y, WalkLevel.Upper));
            var neighbor = Add("BrocchiniaSentinel", X + 1, Y);
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var sample = WildlifeSampler(paint);
            var pos = new Vector3Int(X, Zone.Height - 1 - Y, 0);
            var upper = (Tilemap)Read(env, "upperObjects");
            var raised = upper.GetTile<Tile>(pos);
            var lower = paint.At(X, Y);
            var adjacent = paint.At(X + 1, Y);
            Assert.True(raised);
            Assert.AreEqual("MawToad-Marsh", WildlifeStrikeArt.Profile(above, raised.sprite));
            CheckStrikeSide(upper.GetTransformMatrix(pos), true, "Raised profile");
            CheckStrikeSide(StrikeMatrix(paint), false, "Ground profile");
            EntityVisualHooks.EmitAttack(above, neighbor, zone);
            EntityVisualHooks.EmitAttack(neighbor, above, zone);
            sample(100000);
            Assert.AreSame(lower, paint.At(X, Y));
            Assert.AreSame(adjacent, paint.At(X + 1, Y));
            EntityVisualHooks.EmitAttack(below, neighbor, zone);
            EntityVisualHooks.EmitDamage(neighbor, below, zone, 3, false);
            sample(100001);
            CheckStrikeTile(paint.At(X, Y), 2, 0);
            Assert.AreSame(raised, upper.GetTile<Tile>(pos));
            CheckStrikeSide(upper.GetTransformMatrix(pos), true, "Unrelated raised occupant");
            Assert.AreEqual(Vector3.zero, env.TileActorOffset(above, deck, out _, out _));
        }

        [Test]
        public void WildlifeStrikeKeepsWrongBodiesAndLegacyOwnersOffTheSheet()
        {
            using var catalog = new FlatPixelStumpFaunaCatalog();
            var eagle = content.Factory.CreateEntity("SkySari");
            Assert.True(catalog.TryResolve(eagle, out var tile));
            Assert.AreEqual("SkySari", WildlifeStrikeArt.Profile(eagle, tile.sprite));
            Assert.IsNull(WildlifeStrikeArt.Profile(content.Factory.CreateEntity("OldSkySari"), tile.sprite));
            Assert.IsNull(WildlifeStrikeArt.Profile(content.Factory.CreateEntity("SummitSinger"), tile.sprite));
            Assert.IsNull(WildlifeStrikeArt.Profile(eagle, null));
            void Reject(Texture2D texture, Rect rect, float density, Vector2 pivot)
            {
                var other = Sprite.Create(texture, rect, pivot, density, 0, SpriteMeshType.FullRect);
                try
                {
                    Assert.True(other);
                    Assert.IsNull(WildlifeStrikeArt.Profile(eagle, other));
                }
                finally { Object.DestroyImmediate(other); }
            }
            var centre = new Vector2(.5f, .5f);
            var sprite = tile.sprite;
            Reject(Resources.Load<Texture2D>(FlatPixelStumpFaunaCatalog.SkySariResourcePath), sprite.rect, 16, centre);
            Reject(sprite.texture, new Rect(0, 0, 15, 16), 16, centre);
            Reject(sprite.texture, sprite.rect, 32, centre);
            Reject(sprite.texture, sprite.rect, 16, Vector2.zero);
            foreach (string tag in new[] { "Player", "Item", "Corpse" })
            {
                eagle.SetTag(tag);
                Assert.IsNull(WildlifeStrikeArt.Profile(eagle, sprite), tag);
                eagle.Tags.Remove(tag);
            }
        }

        // Compare the imported pixels to the actual standing and Hurt drawings.
        // The traveler uses a bottom pivot. The attacker is centered. Work in
        // right-facing attack space and check both reflections of the defender.
        [Test]
        public void WildlifeStrikeReachesTheHoodAndLeavesRoomForTheMissCue()
        {
            using var figures = new PeatWorksFigures();
            using var art = new WildlifeStrikeArt();
            using var tip = new BodySample();
            using var still = new BodySample();
            using var hurt = new BodySample();
            Assert.True(still.Read(figures.Traveler.GetFrame(EntityVisualState.Idle, Face.South, 0)));
            Assert.True(hurt.Read(figures.Traveler.GetFrame(EntityVisualState.Hurt, Face.South, 0)));

            for (int row = 0; row < WildlifeStrikeArt.Flight; row++)
            {
                art.Prepare(row);
                for (int dx = 0; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    foreach (bool open in new[] { false, true })
                    foreach (bool hit in new[] { true, false })
                    for (int phase = 0; phase < (hit ? 2 : 3); phase++)
                    {
                        if (open && (!hit || dx == 0 || dy == 0)) continue;
                        int cel = EnvironmentSpriteRenderer.StrikeCel(row, phase, hit, dx, dy,
                            false, out var offset, open);
                        Assert.True(tip.Read(art.Frame(row, cel).sprite));
                        int x0 = Mathf.RoundToInt(16*offset.x) - 8 - 16*dx;
                        int y0 = Mathf.RoundToInt(16*offset.y) - 4 + 24*dy;
                        int forward = 0, reflected = 0, tooClose = 0;
                        for (int x = tip.Left; x <= tip.Right; ++x)
                        for (int y = tip.Foot; y <= tip.Crown; ++y)
                        {
                            if (tip.Pixel(x, y).a == 0) continue;
                            if (hit)
                            {
                                // Test the reaching end on the relevant axis. A wing
                                // or the trailing foot cannot substitute for the tip.
                                if (dx != 0 && x < tip.Right - 3) continue;
                                if (dy < 0 && y < tip.Crown - 3 || dy > 0 && y > tip.Foot + 3) continue;
                                if (hurt.Pixel(x+x0, y+y0).a > 0) ++forward;
                                if (hurt.Pixel(15-x-x0, y+y0).a > 0) ++reflected;
                                continue;
                            }
                            // One cardinal step for the interaction shader and
                            // one clear pixel before the hood or the miss cue.
                            for (int i = -2; i <= 2; ++i)
                            for (int j = Mathf.Abs(i)-2; j <= 2-Mathf.Abs(i); ++j)
                            {
                                int u = x+x0+i, v = y+y0+j;
                                if (still.Pixel(u,v).a > 0 || still.Pixel(15-u,v).a > 0 ||
                                    (uint)u < 16 && v >= 10 && v < 14) ++tooClose;
                            }
                        }
                        string label = $"row {row}, cel {cel}, target ({dx},{dy})";
                        if (hit) Assert.Greater(Mathf.Min(forward,reflected), 0, label);
                        else Assert.Zero(tooClose, label);
                    }
                }
            }
        }

        [TestCase(-1, -1, 10, 20, 27)]
        [TestCase(1, 1, 11, 19, 28)]
        public void WildlifeStrikeFoldsBesideHiddenFlankAndReleasesOnArmor(
            int dx, int dy, int reach, int press, int release)
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("SummitSinger");
            var player = Add("Player", X + dx, Y + dy);
            var side = zone.GetCell(X + dx, Y);
            var corner = zone.GetCell(X, Y + dy);
            side.Explored = side.IsVisible = corner.Explored = corner.IsVisible = true;
            using var paint = new Paint(world, zone);
            var env = BindStrikes(paint);
            var sample = WildlifeSampler(paint);
            var advance = StrikeClock(env);
            int step = 300000;
            foreach (bool hurt in new[] { false, true })
            {
                side.IsVisible = false;
                EntityVisualHooks.EmitAttack(animal, player, zone);
                EntityVisualHooks.EmitMeleeContact(animal, player, zone);
                if (hurt) EntityVisualHooks.EmitDamage(player, animal, zone, 2, false);
                double now = Time.unscaledTimeAsDouble;
                sample(++step);
                CheckStrikeTile(paint.At(X,Y), WildlifeStrikeArt.Singer, reach);
                Assert.True(advance(now + .073));
                sample(++step);
                CheckStrikeTile(paint.At(X,Y), WildlifeStrikeArt.Singer, hurt ? press : release);
                Assert.True(advance(now + .312));
                sample(++step);
            }
            side.IsVisible = true;
            EntityVisualHooks.EmitAttack(animal, player, zone);
            EntityVisualHooks.EmitDamage(player, animal, zone, 2, false);
            sample(++step);
            CheckStrikeTile(paint.At(X,Y), WildlifeStrikeArt.Singer, dy < 0 ? 21 : 22);
            corner.Explored = false;
            Assert.True(advance(Time.unscaledTimeAsDouble + .073));
            sample(++step);
            CheckStrikeTile(paint.At(X,Y), WildlifeStrikeArt.Singer, press);
        }

        [Test]
        public void WildlifeStrikeReusesPreparedCellsAndReleasesOnlyItsOwnObjects()
        {
            var texture = Resources.Load<Texture2D>("Sprites/Live16x24/WildlifeProfiles/wildlife_strikes");
            Assert.NotNull(texture);
            Assert.AreEqual(928, texture.width);
            Assert.AreEqual(224, texture.height);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Assert.AreEqual(1, texture.mipmapCount);
            Tile retained;
            Sprite drawing;
            using (var art = new WildlifeStrikeArt())
            using (var body = new BodySample())
            {
                art.Prepare(0);
                Assert.IsNull(art.Frame(1, 0), "Loading the eagle must not bake the lizard");
                for (int row = 0; row <= WildlifeStrikeArt.Flight; ++row)
                {
                    if (row < WildlifeStrikeArt.Flight) art.Prepare(row);
                    int count = row == WildlifeStrikeArt.Flight ? 10 : 29;
                    for (int cel = 0; cel < count; ++cel)
                    {
                        var tile = art.Frame(row, cel);
                        CheckStrikeTile(tile, row, cel);
                        Assert.AreSame(texture, tile.sprite.texture);
                        Assert.True(body.Read(tile.sprite), $"Empty cel {row}/{cel}");
                        art.Prepare(row);
                        Assert.AreSame(tile, art.Frame(row, cel));
                    }
                    Assert.IsNull(art.Frame(row, count));
                }
                Assert.IsNull(art.Frame(-1, 0));
                Assert.IsNull(art.Frame(0, -1));
                Assert.IsNull(art.Frame(7, 0));
                retained = art.Frame(1, 0);
                drawing = retained.sprite;
            }
            Assert.False(retained);
            Assert.False(drawing);
            Assert.True(texture, "The Resources texture is borrowed");
        }

        [Test]
        public void WildlifeStrikeWarmedEventAndTimingPathDoesNotAllocateOrRetainObservers()
        {
            zone = Attach("Overworld.2.3.0");
            Add("Grass");
            var animal = Add("BrocchiniaSentinel");
            var target = Add("Player", X - 1, Y);
            var attack = EntityVisualHooks.AttackCallback;
            var damage = EntityVisualHooks.DamageCallback;
            using (var paint = new Paint(world, zone))
            {
                var env = BindStrikes(paint);
                var advance = StrikeClock(env);
                bool Cycle()
                {
                    EntityVisualHooks.EmitAttack(animal, target, zone);
                    EntityVisualHooks.EmitDamage(target, animal, zone, 2, false);
                    double now = Time.unscaledTimeAsDouble;
                    return advance(now + .075) && advance(now + .180) && advance(now + .320);
                }
                for (int i = 0; i < 10; ++i) Assert.True(Cycle());
                bool complete = true;
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 100; ++i) complete &= Cycle();
                long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.True(complete);
                Assert.Zero(allocated, "Warm hooks and phase advancement only");
            }
            Assert.AreEqual(attack, EntityVisualHooks.AttackCallback);
            Assert.AreEqual(damage, EntityVisualHooks.DamageCallback);
        }
    }
}
