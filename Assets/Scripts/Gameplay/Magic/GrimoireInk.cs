using CavesOfOoo.Skills;

namespace CavesOfOoo.Core
{
    public enum GrimoireNeed { None, MissingBook, DryBook }

    /// <summary>
    /// Where a rite finds the ink it is about to spend.
    ///
    /// <para>This lived on <see cref="StormAnvilMutation"/> because that
    /// was the first rite written, and by SM9 six other rites — plus
    /// <see cref="ConsumingRiteBase"/> itself — were reaching into a
    /// concrete sibling for a helper that has nothing to do with storms.
    /// A base class depending on one of its own siblings is backwards;
    /// this is the same code with the dependency pointing the right
    /// way.</para>
    /// </summary>
    public static class GrimoireInk
    {
        /// <summary>
        /// Finds an inked grimoire in the caster's pack. A rite is cast
        /// FROM the book, so a depleted or absent grimoire is a real
        /// refusal, not an error.
        /// </summary>
        public static GrimoireChargePart FindInked(Entity caster) => FindInked(caster, out _);

        public static GrimoireChargePart FindInked(Entity caster, out GrimoireNeed need)
        {
            need = GrimoireNeed.MissingBook;
            var inv = caster?.GetPart<InventoryPart>();
            if (inv == null) return null;
            for (int i = 0; i < inv.Objects.Count; i++)
            {
                var item = inv.Objects[i];
                if (item == null) continue;
                var charge = item.GetPart<GrimoireChargePart>();
                if (charge == null) continue;
                if (charge.HasCharge)
                {
                    need = GrimoireNeed.None;
                    return charge;
                }
                need = GrimoireNeed.DryBook;
            }
            return null;
        }

        // The spell owns the cost. Rental currency and ordinary spellbooks
        // don't pay it, and a skill's display name doesn't determine it.
        public static GrimoireNeed NeedFor(Entity caster, ActivatedAbility ability)
        {
            if (ability == null || ability.ID == System.Guid.Empty
                || caster?.GetPart<SkillsPart>()?.SkillList is not { } skills)
                return GrimoireNeed.None;
            foreach (var skill in skills)
            {
                if (skill is not ConsumingRiteSkillBase rite
                    || rite.ActivatedAbilityID != ability.ID) continue;
                FindInked(caster, out var need);
                return need;
            }
            return GrimoireNeed.None;
        }

        public static string Hint(GrimoireNeed need) => need switch
        {
            GrimoireNeed.MissingBook => "Carry a charged grimoire.",
            GrimoireNeed.DryBook => "Re-ink a grimoire.",
            _ => null
        };
    }
}
