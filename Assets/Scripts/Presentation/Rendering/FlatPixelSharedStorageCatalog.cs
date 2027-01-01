using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>Storage bodies and the live chest mimic's identical disguise.
    /// Borrows five immutable textures and owns the small wicker frame.
    /// Callers retain current graph, placement, selection and disclosure authority.</summary>
    public sealed class FlatPixelSharedStorageCatalog : IDisposable
    {
        readonly Tile chest, crate, strongBox, oreCache, hollowLog, basket;
        readonly Texture2D wicker;
        bool disposed;

        public FlatPixelSharedStorageCatalog()
            : this(Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.AnchorsResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.CellarResourcePath),
                Resources.Load<Texture2D>("Sprites/Environment/cont_strongbox"),
                Resources.Load<Texture2D>("Sprites/Environment/cont_ore_cache"),
                Resources.Load<Texture2D>("Sprites/Environment/cont_hollow_log"))
        {
            wicker = WeaveBasket();
            basket = Build(wicker, 16, 24, 0, "woven basket");
        }

        /// <summary>Independent optional resources. Explicit null does not reload.
        /// Square sources use their full original 16x16 bounds at 16 PPU.</summary>
        public FlatPixelSharedStorageCatalog(Texture2D openingAnchors, Texture2D openingCellar,
            Texture2D strongBoxTexture, Texture2D oreCacheTexture)
            : this(openingAnchors, openingCellar, strongBoxTexture, oreCacheTexture, null) { }

        /// <summary>Five independent borrowed inputs. Null or malformed groups
        /// remain unavailable without loading replacements from Resources.</summary>
        public FlatPixelSharedStorageCatalog(Texture2D openingAnchors, Texture2D openingCellar,
            Texture2D strongBoxTexture, Texture2D oreCacheTexture, Texture2D hollowLogTexture)
        {
            chest = Build(openingAnchors, 192, 24, 96, "chest");
            crate = Build(openingCellar, 144, 24, 16, "crate");
            strongBox = Build(strongBoxTexture, 16, 16, 0, "strongbox");
            oreCache = Build(oreCacheTexture, 16, 16, 0, "ore cache");
            hollowLog = Build(hollowLogTexture, 16, 16, 0, "hollow log");
        }

        /// <summary>Identity only, not permission to reveal or render an owner.</summary>
        public static bool HasKnownRole(Entity owner)
            => owner?.BlueprintName == "Chest" || owner?.BlueprintName == "LockedChest" || owner?.BlueprintName == "BaseChest"
                || owner?.BlueprintName == "Crate" || owner?.BlueprintName == "StrongBox"
                || owner?.BlueprintName == "OreCache" || owner?.BlueprintName == "MimicChest"
                || owner?.BlueprintName == "HollowLog" || owner?.BlueprintName == "WovenBasket";

        /// <summary>Pure invariant body lookup. Locks, contents, damage and mimic
        /// goals never select a new frame or mutate gameplay. Existing Render
        /// event cues are supplied once by the painter, not dispatched here.</summary>
        public bool TryResolve(Entity owner, out Tile tile)
        {
            tile = null;
            if (disposed || !HasKnownRole(owner) || owner.HasTag("Player")
                || owner.HasTag("Item") && owner.BlueprintName != "WovenBasket"
                    && !(owner.BlueprintName == "BaseChest" && HeldFixtureActions.IsPlayerHeld(owner))
                || owner.HasTag("Terrain") || owner.HasTag("Crop") || ForeignMeaning(owner)) return false;
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || physics == null || (physics.Takeable && owner.BlueprintName != "WovenBasket")
                || physics.InInventory != null || physics.Equipped != null
                || Owned<ContainerPart>(owner) == null || Owned<ExaminablePart>(owner) == null
                || !string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant)
                || !string.IsNullOrEmpty(render.GlyphVariants) || !SingleCell(owner)
                || !OptionalOwned<LockPart>(owner) || !OptionalOwned<StatusEffectsPart>(owner)) return false;
            if (owner.HasPart<StackerPart>())
            { var stack = Owned<StackerPart>(owner); if (stack == null || stack.StackCount <= 0) return false; }
            if (owner.BlueprintName == "MimicChest")
            {
                var hp = owner.GetStat("Hitpoints");
                if (!owner.HasTag("Creature") || render.RenderString != "="
                    || Owned<Body>(owner) == null || Owned<BrainPart>(owner) == null
                    || Owned<AIAmbushPart>(owner) == null || hp == null || hp.Owner != owner || hp.BaseValue <= 0)
                    return false;
                // Awake and dormant use the same body; no goal scan or early tell.
                tile = chest;
                return tile != null;
            }
            if (owner.HasTag("Creature") || owner.HasPart<BrainPart>() || owner.HasPart<Body>()
                || owner.GetStat("Hitpoints") != null || render.RenderLayer != 1) return false;
            switch (owner.BlueprintName)
            {
                case "WovenBasket":
                    // A dropped basket, a heavy freight basket and an old fixed
                    // basket share one shell. Never inspect cargo or pickup rights.
                    if (render.RenderString == "u" && Owned<MaterialPart>(owner)?.MaterialID == "Wood"
                        && OptionalOwned<DestructiblePart>(owner) && owner.GetPart<DestructiblePart>() is not { Gone: true })
                        tile = basket;
                    break;
                case "Chest":
                case "BaseChest":
                    if (render.RenderString == "=" && WoodBody(owner, 14, 1, true)) tile = chest;
                    break;
                case "LockedChest":
                    if (render.RenderString == "=" && Owned<LockPart>(owner) != null
                        && WoodBody(owner, 18, 2, true)) tile = chest;
                    break;
                case "Crate":
                    if (render.RenderString == "0" && WoodBody(owner, 10, 0, false)) tile = crate;
                    break;
                case "StrongBox":
                    if (render.RenderString == "=" && Owned<LockPart>(owner) != null && NoStructure(owner)) tile = strongBox;
                    break;
                case "OreCache":
                    if (render.RenderString == "*" && NoStructure(owner)) tile = oreCache;
                    break;
                case "HollowLog":
                    // This authored wooden container has no structural health
                    // or thermal part. Contents and locks do not change its body.
                    // Like existing storage roles, glyph colors remain semantic
                    // metadata; the painter preserves transient Render cues.
                    var material = Owned<MaterialPart>(owner);
                    if (render.RenderString == "=" && material != null && material.MaterialID == "Wood"
                        && !owner.HasPart<DestructiblePart>() && !owner.HasPart<ThermalPart>()
                        && (!owner.HasPart<SpatialFootprintPart>() || owner.SpatialZone == null
                            || owner.SpatialZone.IsFootprintCurrent(owner)))
                        tile = hollowLog;
                    break;
            }
            return tile != null;
        }

        static bool WoodBody(Entity owner, int maximum, int hardness, bool thermal)
        {
            var material = Owned<MaterialPart>(owner); var structure = Owned<DestructiblePart>(owner);
            return material != null && material.MaterialID == "Wood" && structure != null
                && !structure.Gone && !structure.Indestructible && structure.HP > 0 && structure.HP <= structure.MaxHP
                && structure.MaxHP == maximum && structure.Hardness == hardness
                && string.IsNullOrEmpty(structure.WreckageBlueprint)
                && (thermal ? Owned<ThermalPart>(owner) != null : !owner.HasPart<ThermalPart>());
        }
        static bool NoStructure(Entity owner)
            => !owner.HasPart<MaterialPart>() && !owner.HasPart<DestructiblePart>() && !owner.HasPart<ThermalPart>();
        static bool ForeignMeaning(Entity owner)
            => owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || (owner.HasPart<HarvestablePart>()
                    && (owner.BlueprintName != "HollowLog" || Owned<HarvestablePart>(owner)?.IsTimberChop != true))
                || owner.HasPart<LiquidPoolPart>() || owner.HasPart<WellPart>()
                || owner.HasPart<RepairablePart>() || owner.HasPart<DoorPart>() || owner.HasPart<ConversationPart>()
                || owner.HasPart<TraderPart>() || owner.HasPart<RegionalSignpostPart>() || owner.HasPart<CampfirePart>()
                || owner.HasPart<AlchemyStillPart>() || owner.HasPart<SoddenPreparationPart>() || owner.HasPart<TriggerOnStepPart>()
                || owner.HasPart<StairsDownPart>() || owner.HasPart<StairsUpPart>() || owner.HasPart<TileStateSourcePart>()
                || owner.HasPart<GasPoolPart>() || owner.HasPart<FiniteLiquidFilmPart>() || owner.HasPart<BurnOffGasPart>()
                || owner.HasPart("Restable") || owner.HasTag("Restable") || owner.HasTag("Plantable")
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker");
        static bool OptionalOwned<T>(Entity owner) where T : Part => !owner.HasPart<T>() || Owned<T>(owner) != null;
        static T Owned<T>(Entity owner) where T : Part
        {
            T found = null;
            for (int i = 0; i < owner.Parts.Count; i++)
                if (owner.Parts[i] is T part)
                { if (found != null || part.ParentEntity != owner) return null; found = part; }
            return found;
        }
        static bool SingleCell(Entity owner)
        {
            if (!owner.HasPart<SpatialFootprintPart>()) return true;
            var part = Owned<SpatialFootprintPart>(owner);
            return part != null && part.Offsets.Length == 1 && part.Offsets[0] == Vector2Int.zero;
        }
        static Texture2D WeaveBasket()
        {
            // Arched cane handle above a dark opening. Staggered reeds wrap
            // around three vertical ribs. Keep the outline inside the cell.
            string[] rows = {
                "......####......",
                ".....#whhc#.....",
                "....#h####c#....",
                "....#c#..#b#....",
                "...##c####b##...",
                "..#hhcbcccbcb#..",
                ".#hc#bddddb#cb#.",
                ".#cdd#####dddb#.",
                ".#whhccccccchc#.",
                ".#bcbhhchhcbdb#.",
                "..#hdccbccbdb#..",
                "..#cchhchhcdc#..",
                "..#hbhcbccbdd#..",
                "...#ccchccdb#...",
                "...#bbdbbddd#...",
                "....########...."
            };
            var pixels = new Color32[16 * 24];
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 16; x++)
            {
                int color = rows[y][x] switch {
                    'w' => 0xfff4bb, 'h' => 0xffd578, 'c' => 0xd99549,
                    'b' => 0x995136, 'd' => 0x562d28, '#' => 0x201621, _ => 0
                };
                if (color != 0)
                    pixels[(17-y)*16+x] = new Color32((byte)(color>>16), (byte)(color>>8), (byte)color, 255);
            }
            for (int x = 3; x <= 13; x++) pixels[16+x] = new Color32(20, 20, 33, 148);
            var texture = new Texture2D(16, 24, TextureFormat.RGBA32, false)
            {
                name = "Wicker", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            // Retain the 16 x 24 alpha profile for rain on the woven rim.
            texture.Apply(false, false);
            return texture;
        }
        static Tile Build(Texture2D texture, int width, int height, int x, string label)
        {
            if (texture == null || texture.width != width || texture.height != height) return null;
            var sprite = Sprite.Create(texture, new Rect(x, 0, 16, height), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
            sprite.name = "Live16x24 shared " + label; sprite.hideFlags = HideFlags.HideAndDontSave;
            var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name;
            tile.hideFlags = HideFlags.HideAndDontSave; tile.sprite = sprite;
            tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None;
            return tile;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            DestroyFrame(chest); DestroyFrame(crate); DestroyFrame(strongBox); DestroyFrame(oreCache); DestroyFrame(hollowLog);
            DestroyFrame(basket); DestroyOwned(wicker);
        }
        static void DestroyFrame(Tile tile)
        { if (tile == null) return; DestroyOwned(tile.sprite); DestroyOwned(tile); }
        static void DestroyOwned(Object value)
        { if (value == null) return; if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
    }
}
