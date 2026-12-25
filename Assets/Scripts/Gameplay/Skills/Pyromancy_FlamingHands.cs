using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Flaming Hands — a point-blank cone of flame into a chosen
    /// adjacent cell. Port of <c>FlamingHandsMutation</c>, one of the
    /// two starting powers; buyable in Pyromancy and granted by the
    /// starting kit.
    ///
    /// <para><b>Level-scaling frozen at level 1 (user decision, plan
    /// §5):</b> flat 1d4 damage (was Level×1d4) and
    /// <see cref="FireDose.Attack"/> heat (was Attack + (Level−1)×
    /// Cantrip). The mutation's level-scaling tests are replaced by
    /// flat pins, deliberately.</para>
    ///
    /// <para>Cooldown 10. Hits each elemental target in the cell and
    /// heats the surface even when the square has no damageable body.
    /// A cast at bare ground still consumes the action.</para>
    /// </summary>
    public class Pyromancy_FlamingHands : SpellSkillPart
    {
        public override string Name => nameof(Pyromancy_FlamingHands);

        public const int COOLDOWN = 10;
        public const string DAMAGE_DICE = "1d4";

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Flaming Hands",
                Command = "CommandFlamingHands",
                Class = "Pyromancy",
                TargetingMode = AbilityTargetingMode.AdjacentCell,
                Range = 1,
                Cooldown = COOLDOWN,
            };
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx == null || ctx.Attacker == null || ctx.Rng == null) return false;
            var actor = ctx.Attacker;
            if (ctx.Zone == null) { EmitSkillRejectedDiag(ctx, "no_zone"); return false; }
            if (ctx.TargetCell == null) { EmitSkillRejectedDiag(ctx, "no_target_cell"); return false; }
            var zone = ctx.Zone;
            var targetCell = ctx.TargetCell;
            SpellFxCapture.AffectCell(zone, targetCell.X, targetCell.Y);

            ctx.BlocksTurnAdvance = true;

            // The player may be testing a spill. Only describe a change
            // on this square that was in view on both sides of the cast.
            bool CanSeeSurface() => actor.HasTag("Player") && zone.GetEntityCell(actor) != null
                && zone.LevelOf(actor) == WalkLevel.Ground && CellStatusReadout.IsDisclosedCell(zone, targetCell);
            int x = targetCell.X, y = targetCell.Y;
            bool visible = CanSeeSurface();
            bool steam = visible && zone.TileState.Cloud(x, y) == "steam";
            bool embers = visible && zone.TileState.HasResidue(x, y, "embers");

            // Heat the GROUND too — an oil slick lights on the cast.
            ZoneTileStateSystem.ApplyFireToTile(
                zone, targetCell.X, targetCell.Y, actor, Name);
            ZoneTileStateSystem.ResolveAfterAbility(zone, actor);

            // Everything fire can mean anything to — creatures and scenery.
            var targets = new System.Collections.Generic.List<Entity>();
            for (int i = 0; i < targetCell.Occupants.Count; i++)
            {
                var candidate = targetCell.Occupants[i];
                if (AbilityTargeting.IsElementalTarget(candidate, actor))
                    targets.Add(candidate);
            }

            if (targets.Count == 0)
            {
                string report = $"{actor.GetDisplayName()} blasts the ground with flames.";
                if (visible && CanSeeSurface())
                {
                    if (!steam && zone.TileState.Cloud(x, y) == "steam") report += " Steam rises from the surface.";
                    if (!embers && zone.TileState.HasResidue(x, y, "embers")) report += " Embers glow on the ground.";
                }
                MessageLog.Add(report);
            }
            else
            {
                string attackerName = actor.GetDisplayName();
                for (int i = targets.Count - 1; i >= 0; i--)
                {
                    var target = targets[i];
                    if (target == actor || zone.GetEntityCell(target) == null) continue;
                    SpellFxCapture.TargetAt(zone, target, new Point(targetCell.X, targetCell.Y));

                    int totalDamage = DiceRoller.Roll(DAMAGE_DICE, ctx.Rng);
                    if (totalDamage > 0)
                    {
                        string targetName = target.GetDisplayName();
                        int landed = SpellDamageHelpers.ApplySpellDamage(
                            target, totalDamage, "Heat", actor, zone);
                        MessageLog.Add($"{attackerName} blasts {targetName} with flames for {landed} damage!");

                        var heatEvent = GameEvent.New("ApplyHeat");
                        heatEvent.SetParameter("Joules", (object)FireDose.Attack);
                        heatEvent.SetParameter("Radiant", (object)false);
                        heatEvent.SetParameter("Source", (object)actor);
                        heatEvent.SetParameter("Zone", (object)zone);
                        SpellFxCapture.Target(zone, target);
                        target.FireEvent(heatEvent);
                        heatEvent.Release();
                    }
                }
            }

            // No body is required to complete the cast.
            return true;
        }
    }
}
