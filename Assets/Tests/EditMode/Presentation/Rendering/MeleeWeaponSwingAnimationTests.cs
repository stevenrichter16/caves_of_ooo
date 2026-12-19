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
                    Assert.That(vis.Duration, Is.InRange(0.22f, 0.45f), $"Duration out of snappy combat range for {bp}");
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

                // Every single weapon must paint opaque pixels during wind-up, peak impact, and follow-through
                var frontTex = study.FrontTexture;
                foreach (var vis in visuals)
                {
                    foreach (float u in new[] { 0.16f, 0.44f, 0.72f })
                    {
                        study.RenderFrame(92, 54, vis, u);
                        var px = frontTex.GetPixels32();
                        int opaque = 0;
                        for (int i = 0; i < px.Length; i++)
                            if (px[i].a > 0) opaque++;
                        Assert.Greater(opaque, 12, $"Weapon {vis.Key} drew too few pixels at u={u:F2}");
                    }
                }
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
        [TestCase("ThunderHammer", 0, 1)]
        [TestCase("CryoLance", 1, -1)]
        [TestCase("FirstRootGlaive", -1, 1)]
        [TestCase("Battleaxe", 1, 0)]
        [TestCase(null, 1, 0)]
        public void LivePlayerMeleeAttackPlaysWeaponSwingInAllDirectionsAndRecoversCleanly(string weaponBlueprint, int dx, int dy)
        {
            using var f = new MeleeFixture();
            if (weaponBlueprint != null)
                f.EquipWeapon(weaponBlueprint);
            var foe = f.SpawnFoe(8 + dx, 9 + dy);
            bool initialFlip = f.Body.flipX;

            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            Assert.IsTrue(f.Actors.IsMeleeSwingActive, "Player attack at visible creature should activate melee swing");
            Assert.AreEqual(weaponBlueprint ?? "Unarmed", f.Actors.ActiveMeleeWeaponKey);

            // Step into mid-swing and verify active front plane renders visible weapon pixels
            f.Tick(0.14f);
            Assert.IsTrue(f.Actors.IsMeleeSwingActive);
            var frontPlane = f.Actors.transform.Find("Tool action")?.GetComponent<SpriteRenderer>();
            Assert.NotNull(frontPlane);
            Assert.IsTrue(frontPlane.enabled);
            var px = frontPlane.sprite.texture.GetPixels32();
            int painted = 0;
            for (int i = 0; i < px.Length; i++) if (px[i].a > 0) painted++;
            Assert.Greater(painted, 20, "Mid-swing front sheet should draw weapon, arm, and slash arc");

            // Step past full swing duration -> cleanly ends, disables planes, restores original flip
            f.Tick(0.50f);
            Assert.IsFalse(f.Actors.IsMeleeSwingActive);
            Assert.IsFalse(frontPlane.enabled);
            Assert.AreEqual(initialFlip, f.Body.flipX);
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
            f.Tick(0.16f);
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
