using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Kindle — a hot bolt whose entire purpose is setting the target
    /// alight. Skill-side port of <c>KindleMutation</c>
    /// (Docs/MUTATIONS-PORT-DOSSIERS.md); grimoire-taught via
    /// KindleGrimoire and SP-buyable in the Pyromancy tree.
    ///
    /// <para>Numbers preserved verbatim: 1d4 Fire, range 5, cooldown 6,
    /// <see cref="FireDose.Ignition"/> (600J) on-hit heat plus a 60J
    /// neighbourhood pulse. What changed is the walk: bolts now hit
    /// breakable Walls, pools and bushes the mutation path skipped.</para>
    /// </summary>
    public class Pyromancy_Kindle : ProjectileSpellSkillBase
    {
        public override string Name => nameof(Pyromancy_Kindle);

        public const int COOLDOWN = 6;
        public const int RANGE = 5;
        public const string DAMAGE_DICE = "1d4";

        protected override string CommandName => "CommandKindle";
        protected override AsciiFxTheme FxTheme => AsciiFxTheme.Fire;
        protected override int CooldownTurns => COOLDOWN;
        protected override int AbilityRange => RANGE;
        protected override string DamageDice => DAMAGE_DICE;
        protected override string ImpactVerb => "sears";
        protected override string ElementAttribute => "Fire";
        protected override string AbilityClass => "Pyromancy";

        // The ground is drawn first. Don't let an inert surface take the spark
        // meant for the coals sitting on it. An exposed surface still stops
        // the bolt, as does a body, breakable object or combustible patch.
        internal static bool UnderHearth(Entity surface, Entity actor, Cell cell, bool preview)
        {
            if (!surface.HasTag("Terrain") || !surface.HasPart<TileStateSourcePart>()
                || surface.GetPart<MaterialPart>()?.Combustibility != 0
                || surface.HasPart<DestructiblePart>() || surface.GetStat("Hitpoints") != null
                || surface.GetPart<PhysicsPart>() is not { Solid: false, Takeable: false }
                || cell.IsSolid(visibleOnly: preview)) return false;

            foreach (var other in cell.Occupants)
            {
                if (other == surface || (preview && !cell.ShowsOccupant(other))
                    || !AbilityTargeting.IsElementalTarget(other, actor)) continue;
                return other.GetPart<CampfirePart>()?.FiniteCooking == true
                    && other.GetPart<PhysicsPart>()?.Takeable == false;
            }
            return false;
        }

        protected override string ResolveFixture(Entity actor, Entity target, Zone zone)
        {
            if (target.HasTag("Creature") || target.HasPart<DestructiblePart>()
                || target.GetStatValue("Hitpoints", 0) > 0) return null;

            if (target.GetPart<CampfirePart>() is { } hearth)
                return hearth.FiniteCooking ? PortableKindling.StrikeCoals(target, zone) : null;

            // Fixed, non-damageable materials can still take a flame.
            if (!WorldResourceActions.Ground(target, zone) || target.GetPart<PhysicsPart>().Takeable)
                return null;
            if (!MaterialFieldActions.CanKindle(target))
                return MaterialFieldActions.KindleRefusal(target);
            MaterialFieldActions.Kindle(actor, target, zone);
            return target.HasEffect<BurningEffect>() ? "It catches fire." : "It does not catch.";
        }

        // Give exposed ingredients the same heat dose as any other hit.
        // Moisture, temperature and the normal material tick decide the result.
        protected override bool AffectsLooseMaterial(Entity target, Zone zone)
            => target.HasPart<CookablePart>() && target.HasPart<ThermalPart>()
                && target.GetPart<PhysicsPart>()?.Takeable == true && WorldResourceActions.Ground(target, zone);

        protected override void ApplyOnHitEffect(Entity target, Zone zone, System.Random rng)
        {
            // Direct heat through the thermal pipeline (FlameTemperature
            // check → TryIgnite → MaterialPart veto → wet suppression →
            // BurningEffect) — the ignition is the spell's identity.
            var heatEvent = GameEvent.New("ApplyHeat");
            heatEvent.SetParameter("Joules", (object)FireDose.Ignition);
            heatEvent.SetParameter("Radiant", (object)false);
            heatEvent.SetParameter("Source", (object)ParentEntity);
            heatEvent.SetParameter("Zone", (object)zone);
            target.FireEvent(heatEvent);
            heatEvent.Release();
            ReportUnlit(target);

            // Neighbourhood warmth (7.5J each after the 8-way split) —
            // decorative at this magnitude, preserved from the mutation.
            MaterialSimSystem.EmitHeatToAdjacent(target, zone, 60f);
        }

        /// <summary>The bolt is a flame to whatever lies where it ends, by
        /// the same rule as Ember Spit: oil lights, water boils off.</summary>
        protected override void OnLanded(Zone zone, Point impact, bool hit)
        {
            ZoneTileStateSystem.ApplyFireToTile(zone, impact.X, impact.Y, ParentEntity, Name);
            ZoneTileStateSystem.ResolveAfterAbility(zone, ParentEntity);
        }

        /// <summary>A bolt named for ignition that ignites nothing looks like
        /// a failure. Report which of the two reasons it was, from the state
        /// the target is actually in.</summary>
        private static void ReportUnlit(Entity target)
        {
            var thermal = target.GetPart<ThermalPart>();
            if (thermal == null || target.HasEffect<BurningEffect>() ||
                (!target.HasTag("Creature") && !target.HasPart<EquippablePart>()) ||
                !(target.GetPart<MaterialPart>()?.Combustibility > 0f)) return;
            if (!CombatHistory.Seen(target)) return;
            bool wet = target.GetEffect<WetEffect>()?.SuppressesIgnition == true;
            if (!wet && thermal.Temperature >= thermal.GetEffectiveFlameTemperature()) return;

            // Hits open Combat. Keep the reason with this strike even when
            // the world message scrolls away before the player can see it.
            CombatHistory.Add(CombatChange.Block, wet ? "Too wet to catch fire" : "Not hot enough to burn",
                CombatHistory.Name(target));
            MessageLog.AddObserved(target, target.GetDisplayName() + (wet
                ? " steams — too wet to catch."
                : " smokes, but is not hot enough to catch."));
        }
    }
}
