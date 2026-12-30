// Next-three static reuse contract. Public submitted world/reader routes lead;
// reflection permits genuine RED before the optional eight-input overload exists.
using System;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed class FlatPixelStumpSummitFaunaTests
    {
        const int X = 10, Y = 10;
        const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly string[] Species = { "SummitSinger", "BrocchiniaSentinel", "SkySari" };
        static readonly string[] FirstFive = { "CascadeFather", "GlasspaneFrog", "YellowfootWayfarer", "Wardline", "SariSnake" };
        static readonly string[] Sheets = { "summit_singer", "brocchinia_sentinel", "sky_sari" };
        DensityLootTestScope content;
        OverworldZoneManager manager;
        Zone zone;
        FlatPixelGreyboxCatalog world;
        IDisposable adapter;
        readonly List<Texture2D> borrowed = new List<Texture2D>();
        EntityDamageVisualHandler oldDamage;
        EntityMovedVisualHandler oldMoved;
        Action<string> oldMessage;

        [SetUp] public void Setup()
        {
            oldDamage = EntityVisualHooks.DamageCallback; oldMoved = EntityVisualHooks.MovedCallback; oldMessage = MessageLog.OnMessage;
            EntityVisualHooks.DamageCallback = null; EntityVisualHooks.MovedCallback = null; MessageLog.OnMessage = null;
            content = new DensityLootTestScope(); manager = OverworldZoneManager.CreateDetached(content.Factory, 65, true);
            zone = Attach("Overworld.2.5.0"); world = new FlatPixelGreyboxCatalog();
        }
        [TearDown] public void Cleanup()
        {
            try { world?.Dispose(); adapter?.Dispose(); foreach (var texture in borrowed) if (texture != null) Object.DestroyImmediate(texture); borrowed.Clear(); content?.Dispose(); }
            finally { EntityVisualHooks.DamageCallback = oldDamage; EntityVisualHooks.MovedCallback = oldMoved; MessageLog.OnMessage = oldMessage; }
        }
        Zone Attach(string id)
        { var graph = new Zone(id); manager.SetActiveZone(graph); foreach (var cell in graph.Cells) cell.Explored = cell.IsVisible = true; return graph; }
        Entity Owner(string name) { var value = content.Factory.CreateEntity(name); Assert.NotNull(value, name); return value; }
        Entity Add(string name, int x = X, int y = Y)
        { var value = Owner(name); Assert.True(zone.AddEntity(value, x, y)); return value; }
        FlatPixelGreyboxCell View(int x = X, int y = Y)
        { Assert.True(world.TryResolvePresentation(zone, x, y, out var value)); return value; }
        static Texture2D Resource(string species)
        { int index = Array.IndexOf(Species, species); Assert.GreaterOrEqual(index, 0); var texture = Resources.Load<Texture2D>("Sprites/Live16x24/WildlifeProfiles/profile_" + Sheets[index]); Assert.NotNull(texture); return texture; }
        static void Native(Tile tile, Texture2D texture)
        {
            Assert.NotNull(tile); Assert.NotNull(tile.sprite); Assert.AreSame(texture, tile.sprite.texture);
            Assert.AreEqual(new Rect(0, 0, 16, 16), tile.sprite.rect);
            Assert.AreEqual(new Vector2(8, 8), tile.sprite.pivot); Assert.AreEqual(16, tile.sprite.pixelsPerUnit);
            Assert.AreEqual(Vector2.one, (Vector2)tile.sprite.bounds.size, "Square source must not stretch to fill the taller grid cell.");
            Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
        }
        static void White(Color value) => Assert.AreEqual(Color.white, value);
        static Type AdapterType()
        { var type = typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.FlatPixelStumpFaunaCatalog"); Assert.NotNull(type, "Shared fauna catalog must retain its existing API."); return type; }
        delegate bool Query(Entity owner, out Tile tile);
        static IDisposable Construct(params Texture2D[] textures) => (IDisposable)Activator.CreateInstance(AdapterType(), Array.ConvertAll(textures, value => (object)value));
        static Query Resolver(IDisposable art) => (Query)Delegate.CreateDelegate(typeof(Query), art, AdapterType().GetMethod("TryResolve", new[] { typeof(Entity), typeof(Tile).MakeByRefType() }));
        Texture2D[] Textures()
        { var result = new Texture2D[8]; for (int i = 0; i < result.Length; i++) { result[i] = i < 5 ? new Texture2D(64, 384) : new Texture2D(16, 16); borrowed.Add(result[i]); } return result; }
        static object Read(object target, string name) => target.GetType().GetField(name, I).GetValue(target);
        static void Write(object target, string name, object value)
        { var field = target.GetType().GetField(name, I); Assert.NotNull(field, name); field.SetValue(target, value); }
        static ExaminePortraitRenderer Portraits() => (ExaminePortraitRenderer)Activator.CreateInstance(typeof(ExaminePortraitRenderer), I, null,
            new object[] { (Action<Camera, RenderTexture>)((camera, target) => { }) }, null);
        AnnouncementDocument Document(Entity owner, Entity viewer)
        { var result = ExamineDocumentBuilder.BuildWorld(owner, zone, zone.GetEntityCell(owner), viewer); Assert.NotNull(result); Assert.True(ExamineDocumentBuilder.IsCurrentSubject(result)); return result; }

        [TestCase("SummitSinger")] [TestCase("BrocchiniaSentinel")] [TestCase("SkySari")]
        public void ActualSquareSourceRemainsUnstretchedInWorldAndAuthorizedReader(string species)
        {
            var owner = Add(species); var viewer = Add("Player", X - 1, Y); var probe = new RenderProbe(); owner.AddPart(probe);
            var texture = Resource(species); Assert.AreEqual(16, texture.width); Assert.AreEqual(16, texture.height);
            var view = View(); Assert.AreSame(owner, view.Owner); Assert.True(view.NativeForeground, "The new species still falls back to its glyph."); Native(view.ForegroundTile, texture); White(view.ForegroundColor);
            using (var paint = new Paint(world, zone)) using (var portraits = Portraits())
            {
                paint.Step(); Native(paint.At(X, Y), texture); White(paint.Tint(X, Y)); Assert.AreEqual(Matrix4x4.identity, paint.Transform(X, Y));
                int renders = probe.Renders; var document = Document(owner, viewer);
                var image = portraits.GetPortrait(document, paint.Renderer);
                Assert.AreSame(texture, image.Texture); Assert.AreEqual(new Rect(0, 0, 1, 1), image.Uv); Assert.False(image.IsModel);
                var portraitRect = AnnouncementUI.MeasurePortraitRect(new Rect(3, 5, 79, 95), image);
                Assert.AreEqual(portraitRect.width, portraitRect.height); Assert.AreEqual(0, portraitRect.width % 16);
                Assert.Greater(portraitRect.width, 0);
                Assert.AreEqual(renders, probe.Renders, "Reader selection must not consume Render effects.");
                zone.GetCell(X, Y).IsVisible = false; paint.Dirty(X, Y); paint.Step();
                Assert.IsNull(paint.At(X, Y)); Assert.IsNull(portraits.GetPortrait(document, paint.Renderer).Texture);
            }
        }

        [TestCase("SummitSinger")] [TestCase("BrocchiniaSentinel")] [TestCase("SkySari")]
        public void RealNonlethalDamageKeepsOneEventThreeHurtPaintsAndNeutralRecovery(string species)
        {
            var owner = Add(species); var probe = new RenderProbe(); owner.AddPart(probe); var hp = owner.GetStat("Hitpoints"); int initialHP = hp.BaseValue;
            Assert.NotNull(owner.GetPart<DamageFlashPart>());
            using (var paint = new Paint(world, zone)) using (var portraits = Portraits())
            {
                paint.Step(); int initial = probe.Renders;
                CombatSystem.ApplyDamage(owner, 1, null, zone); Assert.AreEqual(initialHP - 1, hp.BaseValue); Assert.Greater(hp.BaseValue, 0);
                Assert.AreEqual(1, probe.Damages); Assert.AreEqual(initial, probe.Renders);
                paint.Step(); Assert.AreEqual(initial + 1, probe.Renders); Native(paint.At(X, Y), Resource(species)); Assert.AreEqual(QudColorParser.Parse("&R"), paint.Tint(X, Y));
                var document = Document(owner, null); Assert.AreSame(Resource(species), portraits.GetPortrait(document, paint.Renderer).Texture);
                View(); paint.Dirty(X + 1, Y); paint.Step(); paint.Step(); Assert.AreEqual(initial + 1, probe.Renders);
                for (int frame = 2; frame <= 4; frame++)
                {
                    paint.Dirty(X, Y); paint.Step(); Assert.AreEqual(initial + frame, probe.Renders);
                    Native(paint.At(X, Y), Resource(species)); Assert.AreEqual(frame < 4 ? QudColorParser.Parse("&R") : Color.white, paint.Tint(X, Y));
                }
                Assert.AreEqual(initialHP - 1, hp.BaseValue); Assert.AreEqual(1, probe.Damages);
            }
        }

        [Test] public void ActualWetSentinelKeepsItsNativeBodyAndClearsTheCueOnRemoval()
        {
            var owner = Add("BrocchiniaSentinel"); var probe = new RenderProbe(); owner.AddPart(probe);
            var effects = owner.GetPart<StatusEffectsPart>(); if (effects == null) { effects = new StatusEffectsPart(); owner.AddPart(effects); }
            var wet = new WetEffect();
            using (var paint = new Paint(world, zone))
            {
                paint.Step(); int before = probe.Renders;
                Assert.True(effects.ForceApplyEffect(wet, null, zone)); Assert.AreEqual("&B", effects.GetRenderColorOverride()); paint.Dirty(X, Y); paint.Step();
                Assert.AreEqual(before + 1, probe.Renders); Native(paint.At(X, Y), Resource(owner.BlueprintName)); Assert.AreEqual(QudColorParser.Parse("&B"), paint.Tint(X, Y));
                Assert.True(effects.RemoveEffect(wet)); paint.Dirty(X, Y); paint.Step();
                Assert.AreEqual(before + 2, probe.Renders); Native(paint.At(X, Y), Resource(owner.BlueprintName)); White(paint.Tint(X, Y));
            }
        }

        [TestCase("SummitSinger", "variant")] [TestCase("BrocchiniaSentinel", "wrong-glyph")]
        [TestCase("SkySari", "foreign-body")] [TestCase("SkySari", "dead")]
        public void NewRoleCannotBypassSharedSemanticRefusal(string species, string fault)
        {
            var owner = Add(species); Native(View().ForegroundTile, Resource(species));
            switch (fault)
            {
                case "variant": owner.GetPart<RenderPart>().VisualVariant = "different body"; break;
                case "wrong-glyph": owner.GetPart<RenderPart>().RenderString = "u"; break;
                case "foreign-body": owner.GetPart<Body>().ParentEntity = new Entity(); break;
                case "dead": owner.GetStat("Hitpoints").BaseValue = 0; break;
                default: Assert.Fail(fault); break;
            }
            Assert.False(View().NativeForeground); Assert.AreNotSame(Resource(species), View().ForegroundTile.sprite.texture);
        }

        [Test] public void CurrentOwnershipFootprintAndReplacementGraphRemainAuthoritative()
        {
            var owner = Add("SummitSinger"); Native(View().ForegroundTile, Resource(owner.BlueprintName));
            var document = Document(owner, null); Assert.True(zone.MoveEntity(owner, X + 1, Y)); Assert.False(ExamineDocumentBuilder.IsCurrentSubject(document));
            zone.GetCell(X, Y).Objects.Add(owner); Assert.IsNull(View().Owner); Native(View(X + 1, Y).ForegroundTile, Resource(owner.BlueprintName));
            owner.GetPart<PhysicsPart>().InInventory = new Entity(); Assert.False(View(X + 1, Y).NativeForeground); owner.GetPart<PhysicsPart>().InInventory = null;
            owner.AddPart(new SpatialFootprintPart { CellsRaw = "0,0" }); Assert.True(zone.TryChangeFootprint(owner, "0,0;1,0")); Assert.False(View(X + 1, Y).NativeForeground);
            Assert.True(zone.TryChangeFootprint(owner, "0,0")); Native(View(X + 1, Y).ForegroundTile, Resource(owner.BlueprintName));
            manager.CachedZones[zone.ZoneID] = new Zone(zone.ZoneID);
            Assert.False(world.TryResolvePresentation(zone, X + 1, Y, out _)); Assert.False(world.TryGetPresentationSubjectSprite(zone, owner, X + 1, Y, out _, out _));
        }

        [Test] public void SentinelMovesOntoRealTankWithoutHidingItselfThenRevealsTheUnchangedTank()
        {
            Add("TepuiStone"); Add("TepuiStone", X + 1, Y); var tank = Add("TankBrocchinia", X + 1, Y); var sentinel = Add("BrocchiniaSentinel");
            var well = tank.GetPart<WellPart>(); Assert.NotNull(well); Assert.IsNull(tank.GetPart<LiquidPoolPart>()); Assert.False(tank.GetPart<PhysicsPart>().Solid);
            Assert.AreEqual(2, tank.GetPart<RenderPart>().RenderLayer); Assert.AreEqual(10, sentinel.GetPart<RenderPart>().RenderLayer);
            var initialTank = View(X + 1, Y).ForegroundTile; Assert.AreSame(Resources.Load<Texture2D>("Sprites/Live16x24/stump-materials"), initialTank.sprite.texture);
            using (var paint = new Paint(world, zone)) using (var portraits = Portraits())
            {
                paint.Step(); long full = EnvironmentSpriteRenderer.Perf.FullPasses;
                Assert.True(MovementSystem.TryMove(sentinel, zone, 1, 0)); paint.Step();
                Assert.AreEqual(full, EnvironmentSpriteRenderer.Perf.FullPasses); Assert.AreSame(sentinel, View(X + 1, Y).Owner); Native(paint.At(X + 1, Y), Resource(sentinel.BlueprintName));
                Assert.True(sentinel.GetPart<RenderPart>().Visible); Assert.AreSame(well, tank.GetPart<WellPart>()); Assert.AreSame(zone.GetCell(X + 1, Y), zone.GetEntityCell(tank));
                var document = Document(sentinel, null); Assert.AreSame(Resource(sentinel.BlueprintName), portraits.GetPortrait(document, paint.Renderer).Texture);
                Assert.True(MovementSystem.TryMove(sentinel, zone, -1, 0)); paint.Step();
                Assert.AreEqual(full, EnvironmentSpriteRenderer.Perf.FullPasses); Assert.AreSame(tank, View(X + 1, Y).Owner); Assert.AreSame(initialTank, paint.At(X + 1, Y));
                Assert.AreSame(well, tank.GetPart<WellPart>()); Native(paint.At(X, Y), Resource(sentinel.BlueprintName));
            }
        }

        [Test] public void ExistingBodiesRemainPortableOutsideHabitatAndUrquSpawnConditions()
        {
            zone = Attach("Overworld.13.10.0"); Assert.False(FlatPixelGreyboxCatalog.IsAdmitted(zone));
            var state = new NarrativeStatePart(); NarrativeStatePart.Current = state; state.SetFact("UrquActive", 0);
            for (int i = 0; i < Species.Length; i++)
            {
                var owner = Add(Species[i], X + i, Y); owner.GetStat("Hitpoints").BaseValue = 1;
                owner.GetPart<BrainPart>().Passive = !owner.GetPart<BrainPart>().Passive; owner.GetPart<RenderPart>().DisplayName = "Visitor " + Species[i];
                if (i < 2) Assert.False(StumpFaunaHabitat.Allows(Species[i], zone.GetCell(X + i, Y)), "No tree or tank has been placed here.");
                var view = View(X + i, Y); Assert.AreSame(owner, view.Owner); Assert.True(view.NativeForeground); Native(view.ForegroundTile, Resource(Species[i]));
            }
            Assert.False(FlatPixelGreyboxCatalog.IsAdmitted(zone));
        }

        [TestCase(false)] [TestCase(true)]
        public void OptionalSquareInputsFailIndependentlyAndNeverAcceptSheetOrPaddedShapes(bool malformed)
        {
            var textures = Textures(); var invalid = malformed ? new Texture2D(16, 24) : null; if (invalid != null) borrowed.Add(invalid);
            for (int missing = 5; missing < 8; missing++)
            {
                var inputs = (Texture2D[])textures.Clone(); inputs[missing] = invalid;
                using (var art = Construct(inputs))
                {
                    var query = Resolver(art);
                    for (int i = 0; i < 5; i++) { Assert.True(query(Owner(FirstFive[i]), out var tile)); Assert.AreSame(textures[i], tile.sprite.texture); Assert.AreEqual(new Rect(0, 360, 16, 24), tile.sprite.rect); }
                    for (int i = 0; i < 3; i++) { bool ok = query(Owner(Species[i]), out var tile); Assert.AreEqual(i + 5 != missing, ok); if (ok) Native(tile, textures[i + 5]); else Assert.IsNull(tile); }
                }
            }
            // Sheet and square roles have explicit independent shape contracts.
            var swapped = (Texture2D[])textures.Clone(); swapped[0] = textures[5]; swapped[5] = textures[0];
            using (var art = Construct(swapped)) { Assert.False(Resolver(art)(Owner(FirstFive[0]), out _)); Assert.False(Resolver(art)(Owner(Species[0]), out _)); }
        }

        [Test] public void FiveArgumentCompatibilityDoesNotLoadNewResourcesAndEightArgumentInputsRemainIndependent()
        {
            var textures = Textures(); var five = new Texture2D[5]; Array.Copy(textures, five, 5);
            using (var legacy = Construct(five))
            {
                var query = Resolver(legacy);
                foreach (var name in FirstFive) Assert.True(query(Owner(name), out _));
                foreach (var name in Species) Assert.False(query(Owner(name), out _), "Old explicit injection must not add hidden Resources loads.");
            }
            var onlyNew = (Texture2D[])textures.Clone(); for (int i = 0; i < 5; i++) onlyNew[i] = null;
            using (var art = Construct(onlyNew))
            {
                var query = Resolver(art); foreach (var name in FirstFive) Assert.False(query(Owner(name), out _));
                for (int i = 0; i < 3; i++) { Assert.True(query(Owner(Species[i]), out var tile)); Native(tile, textures[i + 5]); }
            }
        }

        [Test] public void SharedGlyphsAndCorpseProvenanceDoNotBorrowNewBodies()
        {
            var textures = Textures(); using (var art = Construct(textures))
            {
                var query = Resolver(art); foreach (var name in Species) Assert.True(query(Owner(name), out _));
                foreach (var name in new[] { "HelmwoodFrog", "PrickleBrowGecko", "MawToad", "CreatureCorpse" })
                { var owner = Owner(name); owner.Properties["SourceBlueprint"] = "SkySari"; Assert.False(query(owner, out _)); }
            }
        }

        [Test] public void NewCachedSpritesAreDisposedWithoutChangingBorrowedInputsOrPeerCatalog()
        {
            var textures = Textures(); adapter = Construct(textures); var query = Resolver(adapter);
            var tiles = new Tile[3]; var sprites = new Sprite[3];
            for (int i = 0; i < 3; i++) { Assert.True(query(Owner(Species[i]), out tiles[i])); sprites[i] = tiles[i].sprite; Native(tiles[i], textures[i + 5]); }
            using (var peer = Construct(textures))
            {
                adapter.Dispose(); adapter.Dispose();
                for (int i = 0; i < 3; i++) { Assert.True(tiles[i] == null); Assert.True(sprites[i] == null); Assert.False(query(Owner(Species[i]), out _)); Assert.True(Resolver(peer)(Owner(Species[i]), out _)); }
                foreach (var texture in textures) { Assert.True(texture != null); Assert.AreEqual(FilterMode.Bilinear, texture.filterMode); Assert.AreEqual(TextureWrapMode.Repeat, texture.wrapMode); }
            }
        }

        sealed class RenderProbe : Part
        {
            public int Renders, Damages;
            public override bool HandleEvent(GameEvent e) { if (e.ID == "Render") Renders++; if (e.ID == "TakeDamage") Damages++; return true; }
        }
        sealed class Paint : IDisposable
        {
            readonly HotbarSaveFixture saved;
            readonly GameObject root;
            readonly Tilemap overlay, main, ground;
            public ZoneRenderer Renderer { get; }
            readonly Action<int, int, string> oldCell = ZoneRenderHooks.CellDirtyCallback;
            readonly Action<string> oldFull = ZoneRenderHooks.FullDirtyCallback;
            readonly FieldInfo bound = typeof(ZoneTileStateSystem).GetField("_boundRenderZone", S);
            readonly object oldBound; readonly Zone previous; readonly Action<int, int> oldChanged; readonly Action oldSight;
            readonly Dictionary<FieldInfo, object> perf = new Dictionary<FieldInfo, object>();
            public Paint(FlatPixelGreyboxCatalog catalog, Zone z)
            {
                oldBound = bound.GetValue(null);
                if (oldBound is WeakReference<Zone> weak && weak.TryGetTarget(out previous)) { oldChanged = previous.TileState.OnCellChanged; oldSight = previous.TileState.OnSightChanged; }
                try
                {
                    foreach (var field in typeof(EnvironmentSpriteRenderer.Perf).GetFields(BindingFlags.Public | BindingFlags.Static)) perf[field] = field.GetValue(null);
                    saved = new HotbarSaveFixture(); root = new GameObject("Stump summit fauna submitted grid", typeof(Grid)); saved.Root.transform.SetParent(root.transform, false);
                    main = saved.Root.GetComponent<Tilemap>(); var bg = new GameObject("Background", typeof(Tilemap)); bg.transform.SetParent(root.transform, false); ground = bg.GetComponent<Tilemap>();
                    var marks = new GameObject("Hazards", typeof(Tilemap)); marks.transform.SetParent(root.transform, false);
                    Renderer = saved.Renderer; Write(Renderer, "_tilemap", main); Write(Renderer, "_bgTilemap", ground); Write(Renderer, "_tileStateTilemap", marks.GetComponent<Tilemap>());
                    var camera = new GameObject("Camera", typeof(Camera)); camera.transform.SetParent(root.transform, false); camera.GetComponent<Camera>().orthographic = true; Write(Renderer, "_mainCamera", camera.GetComponent<Camera>());
                    var env = saved.Root.AddComponent<EnvironmentSpriteRenderer>(); env.Init(root.transform, main, ground); env.RenderingEnabled = true; env.FlatPixelGreyboxEnabled = true;
                    Write(env, "_flatPixelGreybox", catalog); overlay = (Tilemap)Read(env, "_overlayTilemap"); Write(Renderer, "_envSpriteRenderer", env); Write(Renderer, "_flatPixelModeEnabled", true); Renderer.SetZone(z);
                    ZoneRenderHooks.CellDirtyCallback = Renderer.MarkCellDirty; ZoneRenderHooks.FullDirtyCallback = Renderer.MarkDirty;
                }
                catch { Dispose(); throw; }
            }
            static Vector3Int Position(int x, int y) => new Vector3Int(x, Zone.Height - 1 - y, 0);
            public Tile At(int x, int y) { var at = Position(x, y); return overlay.GetTile<Tile>(at) ?? main.GetTile<Tile>(at); }
            public Matrix4x4 Transform(int x, int y) { var at = Position(x, y); return overlay.HasTile(at) ? overlay.GetTransformMatrix(at) : main.GetTransformMatrix(at); }
            public Color Tint(int x, int y) { var at = Position(x, y); return overlay.HasTile(at) ? overlay.GetColor(at) : main.GetColor(at); }
            public Color Lit(Color color, int x, int y) { var light = (LightMap)Read(Renderer, "_lightMap"); return light == null ? color : light.ApplyToColor(color, x, y); }
            public Tile GroundAt(int x, int y) => ground.GetTile<Tile>(Position(x, y));
            public void Dirty(int x, int y) => Renderer.MarkCellDirty(x, y, "Stump fauna fixture");
            public void Step() { try { typeof(ZoneRenderer).GetMethod("LateUpdate", I).Invoke(Renderer, null); } catch (TargetInvocationException e) { throw e.InnerException ?? e; } }
            public void Dispose()
            {
                try { saved?.Dispose(); if (root != null) Object.DestroyImmediate(root); }
                finally
                {
                    ZoneRenderHooks.CellDirtyCallback = oldCell; ZoneRenderHooks.FullDirtyCallback = oldFull; bound.SetValue(null, oldBound);
                    if (previous != null) { previous.TileState.OnCellChanged = oldChanged; previous.TileState.OnSightChanged = oldSight; }
                    foreach (var entry in perf) entry.Key.SetValue(null, entry.Value);
                }
            }
        }
    }
}
