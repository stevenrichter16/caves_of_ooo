using System;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
namespace CavesOfOoo.Rendering
{
    /// <summary>Exact neutral residents, portable with their living owners.
    /// Names, relationships, services and belongings remain simulation-owned.</summary>
    public sealed class FlatPixelSharedResidentsCatalog : IDisposable
    {
        public const string KeepersResourcePath = "Sprites/Live16x24/settlement-keepers";
        public const string FactorResourcePath = "Sprites/Environment/concord_factor";
        readonly Tile factor, posyBaker;
        readonly Tile villager, merchant, weaponsmith, tinker, wellKeeper, elder, child, innkeeper, quartermaster, scribe;
        readonly bool drawPacks;
        Texture2D packTexture;
        Tile carrier;
        bool disposed;
        public FlatPixelSharedResidentsCatalog()
            : this(Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.CastResourcePath),
                Resources.Load<Texture2D>("Sprites/Environment/merchant"),
                Resources.Load<Texture2D>("Sprites/Environment/weaponsmith"),
                Resources.Load<Texture2D>("Sprites/Live16x24/shared-specialists"),
                Resources.Load<Texture2D>("Sprites/Environment/elder"),
                Resources.Load<Texture2D>("Sprites/Environment/village_child"),
                Resources.Load<Texture2D>(KeepersResourcePath), Resources.Load<Texture2D>(FactorResourcePath),
                Resources.Load<Texture2D>(FlatPixelEastKitchenCatalog.CookResourcePath), true) { }
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16)
            : this(cast64, merchant16, null) { }
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16, Texture2D weaponsmith16)
            : this(cast64, merchant16, weaponsmith16, null) { }
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16, Texture2D weaponsmith16, Texture2D specialists32)
            : this(cast64, merchant16, weaponsmith16, specialists32, null, null) { }
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16, Texture2D weaponsmith16, Texture2D specialists32, Texture2D elder16, Texture2D child16)
            : this(cast64, merchant16, weaponsmith16, specialists32, elder16, child16, null) { }
        /// <summary>Also the original settlement keepers (Innkeeper, Quartermaster, Scribe; 48x24).</summary>
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16, Texture2D weaponsmith16, Texture2D specialists32, Texture2D elder16, Texture2D child16, Texture2D keepers48)
            : this(cast64, merchant16, weaponsmith16, specialists32, elder16, child16, keepers48, null) { }
        /// <summary>Optional approved Concord Factor body for the exact Gantry Candy Tax clerk.
        /// Inputs are borrowed; missing art keeps the authored glyph without reloading resources.</summary>
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16, Texture2D weaponsmith16, Texture2D specialists32, Texture2D elder16, Texture2D child16, Texture2D keepers48, Texture2D factor16)
            : this(cast64, merchant16, weaponsmith16, specialists32, elder16, child16, keepers48, factor16, null) { }
        /// <summary>Optional approved cook body for the exact Posy baker; textures remain borrowed.</summary>
        public FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16, Texture2D weaponsmith16, Texture2D specialists32, Texture2D elder16, Texture2D child16, Texture2D keepers48, Texture2D factor16, Texture2D cook16)
        {
            posyBaker = Build(cook16, 16, 24, 0, "Posy baker");
            factor = Build(factor16, 16, 16, 0, "Candy Tax clerk");
            villager = Build(cast64, 64, 24, 0, "villager");
            merchant = Build(merchant16, 16, 16, 0, "merchant");
            weaponsmith = Build(weaponsmith16, 16, 16, 0, "weaponsmith");
            tinker = Build(specialists32, 32, 24, 0, "tinker");
            wellKeeper = Build(specialists32, 32, 24, 16, "well-keeper");
            elder = Build(elder16, 16, 16, 0, "elder");
            child = Build(child16, 16, 16, 0, "village-child");
            innkeeper = Build(keepers48, 48, 24, 0, "innkeeper");
            quartermaster = Build(keepers48, 48, 24, 16, "quartermaster");
            scribe = Build(keepers48, 48, 24, 32, "scribe");
        }
        internal FlatPixelSharedResidentsCatalog(Texture2D cast64, Texture2D merchant16,
            Texture2D weaponsmith16, Texture2D specialists32, Texture2D elder16, Texture2D child16,
            Texture2D keepers48, Texture2D factor16, Texture2D cook16, bool drawPacks)
            : this(cast64, merchant16, weaponsmith16, specialists32, elder16, child16, keepers48, factor16, cook16)
        {
            this.drawPacks = drawPacks;
        }

        public static bool HasKnownRole(Entity owner)
            => ExpectedColor(owner?.BlueprintName) != null
                || owner?.BlueprintName == "GleanersPorter" && owner.HasPart<TravelerSafetyPart>()
                || owner?.BlueprintName == "Creature" && owner.HasPart<RoadTravelerPart>();
        static string ExpectedColor(string role)
        {
            switch (role)
            {
                case "Villager": return "&g";
                case "Merchant": return "&W";
                case "Weaponsmith": return "&r";
                case "Tinker": return "&c";
                case "WellKeeper": return "&C";
                case "Elder": return "&M";
                case "VillageChild": return "&Y";
                case "Innkeeper": return "&B";
                case "Quartermaster": return "&Y";
                case "Scribe": return "&M";
                default: return null;
            }
        }
        // Other jobs borrow the same base creatures, including officers
        // and a local produce courier. Only the traveling roles own these bodies.
        static bool RoadBody(Entity owner, RenderPart render)
        {
            bool porter = owner.BlueprintName == "GleanersPorter";
            if (render?.RenderString != "@" || render.ColorString != (porter ? "&Y" : "&c")
                || Owned<TravelerSafetyPart>(owner) == null || Owned<TravelCarePart>(owner) == null
                || Owned<RoadsideVisitorPart>(owner) == null || Owned<TravelMemoryPart>(owner) == null
                || owner.HasPart<GuardDutyPart>() || owner.HasPart<WatchAgencyPart>()
                || owner.HasPart<WestBankProduceCourierPart>() || owner.HasPart<QuestBeaconPart>()) return false;
            if (porter)
            {
                if (Owned<LocalPorterPart>(owner) == null || owner.HasPart<TraderPart>()) return false;
                if (!owner.HasPart<RoadTravelerPart>()) return !owner.HasPart<ConversationPart>();
            }
            else if (owner.BlueprintName != "Creature" || owner.HasPart<LocalPorterPart>()) return false;

            if (Owned<ConversationPart>(owner)?.ConversationID != RoadTravelerPart.Conversation
                || Owned<RoadTravelerPart>(owner) is not { } visitor) return false;
            return visitor.Kind switch
            {
                RoadPurpose.Market => porter,
                RoadPurpose.Visit => !porter && !owner.HasPart<TraderPart>(),
                RoadPurpose.Shopping => !porter && Owned<TraderPart>(owner) != null,
                _ => false
            };
        }

        public bool TryResolve(Entity owner, out Tile tile)
        {
            tile = null;
            if (disposed || !HasKnownRole(owner) || !owner.HasTag("Creature")
                || owner.HasTag("Player") || owner.HasTag("Item") || owner.HasTag("Terrain") || owner.HasTag("Corpse")
                || ForeignMeaning(owner)) return false;
            var r = Owned<RenderPart>(owner); var p = Owned<PhysicsPart>(owner);
            var hp = owner.GetStat("Hitpoints");
            int candy = CandyRole(owner, r);
            int posy = PosyRole(owner, r);
            bool road = owner.BlueprintName is "Creature" or "GleanersPorter";
            bool ordinary = road ? RoadBody(owner, r) : r != null && r.RenderString == (owner.BlueprintName == "VillageChild" ? "c" : "@")
                && r.ColorString == ExpectedColor(owner.BlueprintName);
            if (r == null || !r.Visible || r.RenderLayer != 10 || !ordinary && candy == 0 && posy == 0
                || !string.IsNullOrEmpty(r.BackgroundColor) || !string.IsNullOrEmpty(r.VisualID)
                || !string.IsNullOrEmpty(r.VisualVariant) || !string.IsNullOrEmpty(r.GlyphVariants)
                || p == null || p.Takeable || p.InInventory != null || p.Equipped != null
                || Owned<Body>(owner) == null || Owned<BrainPart>(owner) == null
                || Owned<ExaminablePart>(owner) == null || Owned<InventoryPart>(owner) == null
                || !road && owner.BlueprintName != "VillageChild"
                    && (Owned<TraderPart>(owner) == null || Owned<ConversationPart>(owner) == null)
                || hp == null || hp.Owner != owner || hp.BaseValue <= 0 || !SingleCell(owner)
                || road && (hp.Value <= 0 || CombatSystem.IsDeathHandled(owner))
                || !OptionalOwned<StatusEffectsPart>(owner)) return false;
            if (owner.HasPart<StackerPart>())
            { var stack = Owned<StackerPart>(owner); if (stack == null || stack.StackCount <= 0) return false; }
            switch (owner.BlueprintName)
            {
                case "Creature": tile = villager; break;
                case "GleanersPorter":
                    if (!drawPacks) return false;
                    if (carrier == null)
                    {
                        packTexture = PeatWorksPalette.CreateRoadPorter();
                        carrier = Build(packTexture, 16, 24, 0, "road porter");
                    }
                    tile = carrier;
                    break;
                case "Villager": tile = candy == 2 ? factor : posy == 2 ? posyBaker : villager; break;
                case "Merchant": tile = merchant; break;
                case "Weaponsmith": tile = weaponsmith; break;
                case "Tinker": tile = tinker; break;
                case "WellKeeper": tile = wellKeeper; break;
                case "Elder": tile = elder; break;
                case "VillageChild": tile = child; break;
                case "Innkeeper": tile = innkeeper; break;
                case "Quartermaster": tile = quartermaster; break;
                case "Scribe": tile = scribe; break;
            }
            return tile != null;
        }
        // Exact quest aliases only. Ordinary neutral residents retain their portable contract.
        // Names, payment/completion facts and inventories never drive appearance.
        static int CandyRole(Entity owner, RenderPart render)
        {
            if (owner.BlueprintName != "Villager" || render == null
                || !(render.RenderString == "c" && render.ColorString == "&m"
                    || render.RenderString == "P" && render.ColorString == "&W")) return 0;
            var zone = owner.SpatialZone;
            if (zone?.ZoneID != GantryCompositionPlan.ZoneID
                || owner.GetProperty("SettlementId") != zone.ZoneID
                || !FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return 0;
            var map = WorldLocationContext.For(zone).WorldMap;
            var cell = zone.GetEntityCell(owner);
            if (map.GetBiome(7, 8) != BiomeType.Spread || !AreaCompositionScope.IsGantrySite(map.GetPOI(7, 8))
                || cell == null || cell.ParentZone != zone || !ReferenceEquals(zone.GetCell(cell.X, cell.Y), cell)
                || !cell.Objects.Contains(owner)
                || owner.HasPart<SpatialFootprintPart>() && !zone.IsFootprintCurrent(owner)) return 0;
            var conversation = Owned<ConversationPart>(owner);
            if (render.RenderString == "c")
                return conversation?.ConversationID == "CandyCitizen" && !owner.HasPart<QuestBeaconPart>() ? 1 : 0;
            var beacon = Owned<QuestBeaconPart>(owner);
            return conversation?.ConversationID == "CandyTax_Quest" && beacon?.Quest == "TheCandyTax" ? 2 : 0;
        }
        static int PosyRole(Entity owner, RenderPart render)
        {
            if (owner.BlueprintName != "Villager" || render == null
                || !(render.RenderString == "h" && render.ColorString == "&K"
                    || render.RenderString == "b" && render.ColorString == "&w")) return 0;
            var zone = owner.SpatialZone;
            if (zone?.ZoneID != "Overworld.5.9.0" || owner.GetProperty("SettlementId") != zone.ZoneID
                || !FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return 0;
            var map = WorldLocationContext.For(zone).WorldMap;
            var cell = zone.GetEntityCell(owner);
            if (map.GetBiome(5, 9) != BiomeType.Spread || !string.IsNullOrEmpty(map.GetPOI(5, 9).Profile)
                || cell == null || cell.ParentZone != zone || !ReferenceEquals(zone.GetCell(cell.X, cell.Y), cell)
                || !cell.Objects.Contains(owner)
                || owner.HasPart<SpatialFootprintPart>() && !zone.IsFootprintCurrent(owner)) return 0;
            var conversation = Owned<ConversationPart>(owner);
            if (render.RenderString == "h")
                return conversation?.ConversationID == "Hermit_Quest" && !owner.HasPart<QuestBeaconPart>() ? 1 : 0;
            var beacon = Owned<QuestBeaconPart>(owner);
            return conversation?.ConversationID == "Baker_Quest" && beacon?.Quest == "MessageForHermit" ? 2 : 0;
        }
        static bool ForeignMeaning(Entity owner)
            => owner.HasPart<ContainerPart>() || owner.HasPart<LockPart>() || owner.HasPart<ForgePart>()
                || owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || owner.HasPart<HarvestablePart>() || owner.HasPart<LiquidPoolPart>() || owner.HasPart<WellPart>()
                || owner.HasPart<WellSitePart>() || owner.HasPart<DoorPart>() || owner.HasPart<RegionalSignpostPart>() || owner.HasPart<CampfirePart>()
                || owner.HasPart<AlchemyStillPart>() || owner.HasPart<TriggerOnStepPart>()
                || owner.HasPart<StairsDownPart>() || owner.HasPart<StairsUpPart>()
                || owner.HasPart<DestructiblePart>() || owner.HasPart<GasPoolPart>()
                || owner.HasPart<TileStateSourcePart>();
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
            return part != null && part.Offsets.Length == 1 && part.Offsets[0] == Vector2Int.zero
                && ((owner.BlueprintName != "Elder" && owner.BlueprintName != "VillageChild")
                    || owner.SpatialZone == null || owner.SpatialZone.IsFootprintCurrent(owner));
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
            DestroyFrame(carrier); DestroyOwned(packTexture);
            DestroyFrame(factor); DestroyFrame(posyBaker); DestroyFrame(villager); DestroyFrame(merchant); DestroyFrame(weaponsmith);
            DestroyFrame(tinker); DestroyFrame(wellKeeper); DestroyFrame(elder); DestroyFrame(child);
            DestroyFrame(innkeeper); DestroyFrame(quartermaster); DestroyFrame(scribe);
        }
        static void DestroyFrame(Tile tile)
        { if (tile == null) return; DestroyOwned(tile.sprite); DestroyOwned(tile); }
        static void DestroyOwned(Object value)
        { if (value == null) return; if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
    }
}
