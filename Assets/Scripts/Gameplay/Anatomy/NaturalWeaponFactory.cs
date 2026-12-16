namespace CavesOfOoo.Core.Anatomy
{
    /// <summary>
    /// Creates natural weapon entities for body part DefaultBehavior slots.
    /// These are simple entities with a MeleeWeaponPart — not full blueprint-derived objects.
    /// Follows the same in-code entity creation pattern as ExtraArmPrototypeMutation.
    /// </summary>
    public static class NaturalWeaponFactory
    {
        internal const string ViperVenom = "Poisoned,75,1d2,4,0";
        public static Entity Create(string blueprintName) => Create(blueprintName, allowFallback: true);

        // Save repair must not manufacture a generic weapon for an unknown
        // custom recipe. Explicit callers retain Create's historical fallback.
        internal static Entity CreateKnown(string blueprintName) => Create(blueprintName, allowFallback: false);

        private static Entity Create(string blueprintName, bool allowFallback)
        {
            switch (blueprintName)
            {
                case "DefaultFist":
                    return CreateWeapon("fist", "1d2", 0, "&y", "Bludgeoning Unarmed");
                case "DefaultHoof":
                    return CreateWeapon("hoof", "1d3", 0, "&w", "Bludgeoning Animal");
                case "DefaultBite":
                    return CreateWeapon("bite", "1d3+1", 0, "&r", "Piercing Cutting Animal");
                case "DefaultClaw":
                    return CreateWeapon("claw", "1d4", 0, "&r", "Cutting Animal");
                case "DefaultTendril":
                    return CreateWeapon("tendril", "1d3", 0, "&g", "Bludgeoning Animal");
                case "MarlbackRake":
                    return CreateWeapon("digging rake", "1d4", 1, "&w", "Cutting Animal");
                case "MarlbackGuardRake":
                    return CreateWeapon("hooked digging rake", "1d6", 2, "&w", "Cutting Animal");

                // ALPHA-READINESS combat-stakes SM3: natural weapons for
                // the bruisers stuck on the 1d2 default fist (see
                // Docs/ALPHA-READINESS.md item 1). Venomous species carry
                // Poisoned on-hit specs via the shipped spec format.
                case "BatBite":
                    return CreateWeapon("bite", "1d2", 0, "&y", "Piercing Animal");
                case "SlimePseudopod":
                    return CreateWeapon("pseudopod", "1d3", 0, "&g", "Bludgeoning Animal");
                case "CaveBearClaw":
                    return CreateWeapon("claw", "2d4", 1, "&w", "Cutting Animal");
                case "ScorpionSting":
                    return CreateWeapon("sting", "1d3", 1, "&g", "Piercing Animal", "Poisoned,50,1d4,6,0");
                case "WurmBite":
                    return CreateWeapon("maw", "2d6+1", 1, "&y", "Piercing Cutting Animal");
                case "SpiderBite":
                    // Round 6 — audit-surfaced: ParalyzedEffect finally
                    // has an inflictor (spiders paralyze prey).
                    return CreateWeapon("fangs", "1d4", 0, "&g", "Piercing Animal", "Poisoned,35,1d4,6,0;Paralyzed,20,0,2,0");
                case "ViperBite":
                    return CreateWeapon("fangs", "1d3", 1, "&G", "Piercing Animal", ViperVenom);
                case "ApeFist":
                    return CreateWeapon("fist", "1d6+1", 0, "&w", "Bludgeoning Animal");
                case "ScavengerClaw":
                    return CreateWeapon("claw", "1d4", 1, "&w", "Cutting Animal");
                case "BoneBlade":
                    return CreateWeapon("bone blade", "1d6+1", 1, "&Y", "Cutting");
                case "GolemFist":
                    return CreateWeapon("stone fist", "2d6", 2, "&w", "Bludgeoning");
                case "ProwlerClaw":
                    return CreateWeapon("claw", "2d4", 1, "&y", "Cutting Animal");
                case "StalkerClaw":
                    return CreateWeapon("claw", "2d4", 1, "&g", "Cutting Animal");
                case "GuardianFist":
                    return CreateWeapon("ancient fist", "2d6+2", 2, "&W", "Bludgeoning");
                case "ChoirLash":
                    return CreateWeapon("tendril", "2d4", 0, "&m", "Bludgeoning Animal");
                case "WightTouch":
                    return CreateWeapon("frozen touch", "1d6", 1, "&C", "Bludgeoning");
                case "HuskTouch":
                    return CreateWeapon("charred touch", "1d6", 1, "&r", "Bludgeoning");
                // Conversions of the four DEAD entity-level MeleeWeapon
                // parts the body-part-aware path never read (verifier
                // finding — these four also punched 1d2):
                case "GlowmawBite":
                    return CreateWeapon("maw", "2d4", 1, "&r", "Piercing Cutting Animal");
                case "TrollFist":
                    return CreateWeapon("fist", "2d6", 1, "&w", "Bludgeoning");
                case "MimicBite":
                    return CreateWeapon("maw", "1d8", 1, "&y", "Piercing Cutting");
                case "BanditBlade":
                    return CreateWeapon("blade", "1d6", 1, "&w", "Cutting");

                // BIOME-OVERHAUL A5: the last five 1d2-fist hostiles get
                // real natural weapons. HuskFist arcs on touch (same
                // Electrified spec ThunderHammer ships); SporeTouch puffs
                // fungal spores through the EmitGasOnHitRaw channel
                // (gas id from Content/Data/GasDefinitions).
                case "HuskFist":
                    return CreateWeapon("brass fist", "1d6", 1, "&y", "Bludgeoning", "Electrified,20,,3,1.0");
                case "GlassSting":
                    return CreateWeapon("glass stinger", "1d4", 2, "&W", "Piercing Animal");
                case "SporeTouch":
                    return CreateWeapon("spored touch", "1d4", 0, "&g", "Bludgeoning Animal", "", "fungal-spores,25");
                case "CultistKnife":
                    return CreateWeapon("ritual knife", "1d4", 1, "&M", "Cutting");

                // BIOME-OVERHAUL C-G: the nine biome-pass creatures
                // (Docs/BIOME-OVERHAUL.md §4.1). Registered together so
                // each phase's blueprint drop-in finds its case waiting.
                case "BreacherCleaver":
                    return CreateWeapon("cleaver", "2d5", 2, "&M", "Cutting Axe");
                case "MosshulkSlam":
                    return CreateWeapon("mossy fist", "2d5", 2, "&g", "Bludgeoning Animal");
                case "LurkerMaw":
                    return CreateWeapon("maw", "2d6", 2, "&y", "Piercing Cutting Animal");
                case "BrittleFangs":
                    return CreateWeapon("glass fangs", "1d6", 1, "&W", "Piercing Animal", "Bleeding,25,1d2,10,0");
                case "RotlingClaw":
                    return CreateWeapon("rotted claw", "1d3", 0, "&g", "Cutting Animal", "Poisoned,10,1d2,4,0");
                case "StranglerLash":
                    return CreateWeapon("strangling vine", "2d4", 2, "&G", "Bludgeoning Animal");
                case "SentinelHalberd":
                    return CreateWeapon("vault halberd", "2d6", 3, "&W", "Cutting Piercing");
                case "StalkerTalon":
                    return CreateWeapon("pale talon", "2d5", 2, "&C", "Cutting Animal");
                case "ObsidianFist":
                    return CreateWeapon("obsidian fist", "3d6", 3, "&m", "Bludgeoning");

                default:
                    return allowFallback ? CreateWeapon(blueprintName, "1d2", 0, "&y", "") : null;
            }
        }

        /// <summary>Correct the old stock venom in place after body load. The
        /// caller owns creature/slot admission. Preserve customized objects and
        /// every other saved field; changing the raw spec invalidates its cache.</summary>
        internal static void UpgradeLegacyViperVenom(Entity entity)
        {
            if (entity == null || entity.BlueprintName != "NaturalWeapon_fangs"
                || entity.Parts.Count != 2 || entity.Tags.Count != 1 || !entity.HasTag("Natural")
                || entity.Properties.Count != 0 || entity.Statistics.Count != 0) return;
            var weapon = entity.GetPart<MeleeWeaponPart>(); var render = entity.GetPart<RenderPart>();
            if (weapon?.ParentEntity != entity || render?.ParentEntity != entity
                || weapon.OnHitEffectsRaw != "Poisoned,75,1d6,8,0" || weapon.BaseDamage != "1d3"
                || weapon.PenBonus != 1 || weapon.HitBonus != 0 || weapon.MaxStrengthBonus != -1
                || weapon.Stat != "Strength" || weapon.Attributes != "Piercing Animal" || weapon.EmitGasOnHitRaw != ""
                || render.DisplayName != "fangs" || render.RenderString != ")" || render.ColorString != "&G"
                || render.RenderLayer != 0 || !render.Visible || render.BackgroundColor != ""
                || render.GlyphVariants != "" || render.DetailColor != "" || render.TileColor != ""
                || !string.IsNullOrEmpty(render.Tile) || render.VisualID != "" || render.VisualVariant != ""
                || render.VisualFacing != EntityVisualFacing.South) return;
            weapon.OnHitEffectsRaw = ViperVenom;
        }

        // Retain the original natural entity IDs. A marlback's rake is its claw,
        // not a tool another actor could disarm or pick up.
        private static string NaturalName(string name) => name switch
        {
            "digging rake" => "digging claw",
            "hooked digging rake" => "hooked digging claw",
            _ => name
        };

        internal static void RestoreClawName(BodyPart part)
        {
            string oldName = part.DefaultBehaviorBlueprint switch
            {
                "MarlbackRake" => "digging rake",
                "MarlbackGuardRake" => "hooked digging rake",
                _ => null
            };
            var attack = part._DefaultBehavior;
            if (oldName == null || attack == null || !attack.HasTag("Natural")
                || attack.BlueprintName != "NaturalWeapon_" + oldName) return;
            var render = attack.GetPart<RenderPart>();
            if (render?.DisplayName == oldName) render.DisplayName = NaturalName(oldName);
        }

        private static Entity CreateWeapon(string name, string damage, int penBonus, string color, string attributes, string onHitEffectsRaw = "", string emitGasOnHitRaw = "")
        {
            var entity = new Entity();
            entity.BlueprintName = "NaturalWeapon_" + name;
            entity.SetTag("Natural");
            entity.AddPart(new RenderPart
            {
                DisplayName = NaturalName(name),
                RenderString = ")",
                ColorString = color
            });
            entity.AddPart(new MeleeWeaponPart
            {
                BaseDamage = damage,
                PenBonus = penBonus,
                MaxStrengthBonus = -1,
                Stat = "Strength",
                Attributes = attributes,
                OnHitEffectsRaw = onHitEffectsRaw,
                EmitGasOnHitRaw = emitGasOnHitRaw
            });
            return entity;
        }
    }
}
