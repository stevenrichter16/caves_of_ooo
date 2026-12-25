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

        protected override bool TryResolveFixture(Entity actor, Entity target, Zone zone)
        {
            if (target.HasTag("Creature") || target.HasPart<DestructiblePart>()
                || target.GetStatValue("Hitpoints", 0) > 0) return false;

            if (target.GetPart<CampfirePart>() is { } hearth)
            {
                if (!hearth.FiniteCooking) return false;
                string result = PortableKindling.StrikeCoals(target, zone);
                MessageLog.AddObserved(target, "Kindle strikes the " + target.GetDisplayName() + ". " + result);
                return true;
            }

            // An anchored material can accept a torch's heat without having
            // any HP. Strike the object itself, not a second film underneath.
            if (!WorldResourceActions.Ground(target, zone) || target.GetPart<PhysicsPart>().Takeable
                || !MaterialFieldActions.CanKindle(target)) return false;
            MaterialFieldActions.Kindle(actor, target, zone);
            MessageLog.AddObserved(target, "Kindle strikes the " + target.GetDisplayName()
                + (target.HasEffect<BurningEffect>() ? ". It catches fire." : ". It does not catch."));
            return true;
        }

        protected override void ApplyOnHitEffect(Entity target, Zone zone, System.Random rng)
        {
            // Direct heat through the thermal pipeline (FlameTemperature
            // check → TryIgnite → MaterialPart veto → wet suppression →
            // BurningEffect) — the ignition is the spell's identity.
            var impact = zone.GetEntityCell(target);
            var heatEvent = GameEvent.New("ApplyHeat");
            heatEvent.SetParameter("Joules", (object)FireDose.Ignition);
            heatEvent.SetParameter("Radiant", (object)false);
            heatEvent.SetParameter("Source", (object)ParentEntity);
            heatEvent.SetParameter("Zone", (object)zone);
            target.FireEvent(heatEvent);
            heatEvent.Release();

            // Neighbourhood warmth (7.5J each after the 8-way split) —
            // decorative at this magnitude, preserved from the mutation.
            MaterialSimSystem.EmitHeatFromCell(target, impact, zone, 60f);
        }
    }
}
