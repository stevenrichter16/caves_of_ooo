using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Spellcraft and both Ward Gleam grimoires use this equipped-item cleanse.
    /// The wearer and carried spares keep their effects. An empty cast is free.
    /// </summary>
    public class Spellcraft_WardGleam : SpellSkillPart
    {
        public override string Name => nameof(Spellcraft_WardGleam);

        public const int COOLDOWN = 15;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Ward Gleam",
                Command = "CommandWardGleam",
                Class = "Spellcraft",
                TargetingMode = AbilityTargetingMode.SelfCentered,
                Range = 0,
                Cooldown = COOLDOWN,
            };
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx == null || ctx.Attacker == null) return false;
            var actor = ctx.Attacker;

            var inventory = actor.GetPart<InventoryPart>();
            if (inventory == null) { EmitSkillRejectedDiag(ctx, "no_inventory"); return false; }

            bool removedAny = false;
            var equipped = inventory.GetAllEquipped();
            for (int i = 0; i < equipped.Count; i++)
            {
                Entity item = equipped[i];
                bool removedFromItem = false;
                var statuses = item.GetPart<StatusEffectsPart>();
                if (statuses == null) continue;
                // Report at removal, before a reaction can reapply a mark.
                // The shared receipt also keeps another wearer's gear private.
                if (statuses.GetEffect<AcidicEffect>()?.RemoveWithReport(statuses,
                    item.GetDisplayName() + " is no longer corroding.") == true)
                {
                    SpellFxCapture.RecordOutcome(ctx.Zone, actor, "cleansing", "Acidic", 1);
                    removedFromItem = true;
                }
                if (statuses.GetEffect<CharredEffect>()?.RemoveWithReport(statuses,
                    "Ward Gleam cleared charring from " + item.GetDisplayName() + ".") == true)
                {
                    SpellFxCapture.RecordOutcome(ctx.Zone, actor, "cleansing", "Charred", 1);
                    removedFromItem = true;
                }
                removedAny |= removedFromItem;
            }

            if (actor.HasTag("Player"))
            {
                if (!removedAny) MessageLog.Add("Nothing to cleanse on equipped gear.");
                if (AcidRinseActions.HasRinsableAcid(actor))
                    MessageLog.Add("For yourself, choose Rinse acid with "
                        + AcidRinseActions.WaterCost + " clean water.");
            }
            if (!removedAny) EmitSkillRejectedDiag(ctx, "nothing_to_cleanse");
            return removedAny;
        }
    }
}
