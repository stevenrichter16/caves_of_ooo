using System;
using System.Text;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Rendering
{
    /// <summary>Explicit, read-only details for a current registry row or owned ability.
    /// Declarations are inspected on detached skill instances; nothing is learned or activated.</summary>
    public static class AbilityDetailsBuilder
    {
        public static string BuildForSkill(Entity actor, string className)
        {
            if (actor == null || string.IsNullOrEmpty(className)) return null;
            string name, description; int cost, flags; PowerData power = null;
            if (SkillRegistry.TryGetSkillByClass(className, out var root))
            { name = root.Name; description = root.Description; cost = root.Cost; flags = root.Flags; }
            else if (SkillRegistry.TryGetPowerByClass(className, out power))
            { name = power.Name; description = power.Description; cost = power.Cost; flags = power.Flags; }
            else return null;
            var eligibility = SkillPurchaseEligibility.Evaluate(actor, className);
            bool owned = actor.GetPart<SkillsPart>()?.HasSkill(className)==true;
            if (!owned && (flags & SkillData.FLAG_HIDDEN) != 0) return null;
            if (!owned && (flags & SkillData.FLAG_OBFUSCATED) != 0 && !eligibility.Succeeded
                && eligibility.Reason != BuySkillAction.FailureReason.InsufficientSP) return "Details remain unknown until requirements are met.";

            var text = new StringBuilder(name);
            string warning=PurchaseWarning(actor,className);
            if(!string.IsNullOrEmpty(warning))text.Append("\n\n").Append(warning);
            var skill = Declaration(className);
            var spec = skill?.DeclareActivatedAbility(actor);
            var ownedSkill=actor.GetPart<SkillsPart>()?.GetSkill(className);
            int bonusRank=ownedSkill?.BonusRank??0;
            if(eligibility.MaxRank>1 || bonusRank>0)
            {
                int rank=actor.GetPart<SkillsPart>()?.GetRank(className)??0;
                text.Append("\n\nRank: ").Append(rank).Append('/').Append(eligibility.MaxRank);
                if(bonusRank>0)
                {
                    text.Append("\nLearned: ").Append(eligibility.OldRank)
                        .Append(". Gear: +").Append(bonusRank).Append(" while equipped.");
                    if((long)eligibility.OldRank+bonusRank>eligibility.MaxRank)
                        text.Append(" Rank capped at ").Append(eligibility.MaxRank).Append('.');
                    if (power == null && eligibility.OldRank == 0)
                        text.Append("\nYou can learn powers in this discipline while the gear is equipped.");
                }
                if(rank>0)text.Append("\nCurrent: ").Append(skill?.DescribeRank(rank));
                if(eligibility.OldRank<eligibility.MaxRank)
                {
                    int next=eligibility.OldRank+1;
                    text.Append(bonusRank>0?"\nNext learned rank ":"\nNext rank ").Append(next).Append(": ").Append(skill?.DescribeRank(next));
                }
            }
            AppendBladeState(text,actor,className);
            string condition = ConditionToClear(actor, className);
            if (condition != null) text.Append("\n\n").Append(ClearHint(condition));
            text.Append("\n\n").Append(description);
            AppendActivation(text, actor, skill, spec);
            text.Append("\n\nLearning: ").Append(owned && eligibility.OldRank>=eligibility.MaxRank ? "Already learned." : PurchaseState(actor, eligibility));
            cost=eligibility.Cost;
            if (cost >= 0 && eligibility.OldRank < eligibility.MaxRank) text.Append("\nPurchase: ").Append(cost).Append(" SP. Available: ").Append(actor.GetStatValue("SP")).Append('.');
            if (power != null)
            {
                text.Append("\nRequired tree: ").Append(DisplayClassName(actor, power.ParentSkillClass)).Append('.');
                if (!string.IsNullOrWhiteSpace(power.Requires)) text.Append("\nRequires: ").Append(ClassNames(actor, power.Requires)).Append('.');
                if (!string.IsNullOrWhiteSpace(power.Exclusion)) text.Append("\nIncompatible with: ").Append(ClassNames(actor, power.Exclusion)).Append('.');
                if (!string.IsNullOrWhiteSpace(power.Minimum)) text.Append("\nAttributes: ").Append(Attributes(power.Attribute, power.Minimum)).Append('.');
            }
            return text.ToString();
        }

        // Null keeps the normal targeting hint. An empty name means the
        // player knows this cleanse, but there is nothing it can clear.
        internal static string ConditionToClear(Entity actor, string className) =>
            className == nameof(Acrobatics_EvasiveRoll) && actor?.HasTag("Player") == true
                ? Acrobatics_EvasiveRoll.ConditionToClear(actor) : null;

        internal static string ClearHint(string condition) => condition.Length == 0
            ? "Nothing to clear. No turn or cooldown spent."
            : "Would clear " + condition + ".";

        public static string PurchaseWarning(Entity actor,string className)
        {
            if(className!=nameof(LongBlades_Riposte))return "";
            var skills=actor?.GetPart<SkillsPart>();
            return skills?.HasSkill(nameof(LongBlades_Deflect))!=true && skills?.HasSkill(nameof(LongBlades_EnGarde))!=true
                && actor?.HasEffect<EnGardeEffect>()!=true
                ? "No parry source yet. Learn Deflect or En Garde to trigger Riposte." : "";
        }
        static void AppendBladeState(StringBuilder text,Entity actor,string className)
        {
            if(className!=nameof(LongBlades_Deflect) && className!=nameof(LongBlades_Riposte) && className!=nameof(LongBlades_EnGarde))return;
            var guard=actor.GetPart<StatusEffectsPart>()?.GetEffect<EnGardeEffect>();
            bool guarded=guard!=null && !guard.Spent && guard.Duration>0;
            bool blade=BladeDefense.FindLongBlade(actor)!=null;
            bool blocked=actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()==true;
            int rank=actor.GetPart<SkillsPart>()?.GetRank(nameof(LongBlades_Deflect))??0;
            int passive=BladeDefense.DeflectChance(rank);
            int chance=passive+(guarded?BladeDefense.GuardBonus:0);
            text.Append("\n\nDefense now (guard ").Append(guarded?"active): ":"inactive): ")
                .Append(!blade?"needs a held long blade.":blocked?"unable to react.":chance+"% parry on an eligible adjacent strike.");
            if(className==nameof(LongBlades_EnGarde))
                text.Append("\nWhile guarding: ").Append(passive+BladeDefense.GuardBonus)
                    .Append("% parry (+").Append(BladeDefense.GuardBonus).Append(" points).");
            else if(className==nameof(LongBlades_Deflect))
            {
                int previewRank=Math.Max(1,rank);
                text.Append("\nWith Deflect rank ").Append(previewRank).Append(": ")
                    .Append(BladeDefense.DeflectChance(previewRank)).Append("% parry (passive).");
            }
            text.Append("\nGuard: ").Append(guarded?guard.Duration+" of your turns left; one eligible strike.":"inactive.");
            if(actor.GetPart<SkillsPart>()?.HasSkill(nameof(LongBlades_Riposte))==true)
                text.Append("\nCounter allowance: ").Append(actor.GetPart<RiposteAllowancePart>()?.Spent==true?"spent until your turn completes.":"available.");
        }

        public static string BuildForAbility(Entity actor, Guid abilityId)
        {
            var ability = actor?.GetPart<ActivatedAbilitiesPart>()?.GetAbility(abilityId);
            if (ability == null) return null;
            string details = BuildForSkill(actor, ability.SourcePowerClass);
            var text = new StringBuilder(details ?? ability.DisplayName);
            if (details == null)
                AppendActivation(text, actor, null, new ActivatedAbilitySpec { TargetingMode = ability.TargetingMode, Range = ability.Range, Cooldown = ability.MaxCooldown });
            text.Append(ability.CooldownRemaining > 0
                ? "\n\n" + ability.CooldownRemaining + " remaining on cooldown." : "\n\nOff cooldown.");
            int slot = actor.GetPart<ActivatedAbilitiesPart>().GetSlotForAbility(abilityId);
            text.Append("\nShortcut: ").Append(slot < 0 ? "unbound; Enter in the ability manager still activates." : AbilityManagerStateBuilder.SlotToHotkey(slot).ToString());
            AppendLiveBuffs(text, actor);
            return text.ToString();
        }

        internal static BaseSkillPart Declaration(string className)
        {
            if (string.IsNullOrEmpty(className) || !SkillsPart.IsKnownSkillClass(className)) return null;
            var type = typeof(BaseSkillPart).Assembly.GetType("CavesOfOoo.Skills." + className);
            return type != null && !type.IsAbstract && typeof(BaseSkillPart).IsAssignableFrom(type)
                ? Activator.CreateInstance(type) as BaseSkillPart : null;
        }

        static void AppendActivation(StringBuilder text, Entity actor, BaseSkillPart skill, ActivatedAbilitySpec spec)
        {
            if (spec == null) { text.Append("\n\nPassive - no activation or cooldown."); return; }
            if (skill is Acrobatics_EvasiveRoll)
            {
                text.Append('\n'); AppendCooldown(text, actor, spec);
                return;
            }
            text.Append("\n\nRange: ").Append(spec.Range).Append(spec.Range == 1 ? " cell." : " cells.").Append("\nTargeting: ");
            if (skill is ConsumingRiteSkillBase rite)
            {
                switch (rite.Shape)
                {
                    case ConsumingRiteSkillBase.RiteShape.Self: text.Append("yourself."); break;
                    case ConsumingRiteSkillBase.RiteShape.Radius: text.Append("radius ").Append(rite.Range).Append(" around you, excluding you."); break;
                    case ConsumingRiteSkillBase.RiteShape.Cone: text.Append("widening cone in one of eight directions; solid cover blocks its rays."); break;
                    default: text.Append("first creature along one of eight directions; solid cover stops the line."); break;
                }
                text.Append("\nCost: 1 ink from a carried charged grimoire per cast.");
                text.Append("\nSpends up to ").Append(rite.Slots).Append(" marks per target.");
                text.Append(rite.Shape == ConsumingRiteSkillBase.RiteShape.Self
                    ? "\nCollateral: this rite targets you."
                    : "\nCollateral: creatures in its shape include companions and neutral creatures.");
                var ink = GrimoireInk.FindInked(actor, out var need);
                text.Append(ink == null ? "\nNo ink for this rite. " + GrimoireInk.Hint(need)
                    : "\nNext carried book: " + ink.Charges + " ink remaining.");
            }
            else text.Append(spec.TargetingMode == AbilityTargetingMode.SelfCentered ? "centered on you; area and effects as described above."
                : spec.TargetingMode == AbilityTargetingMode.CursorCell ? "cursor-selected tile within range; confirm to act."
                : spec.TargetingMode == AbilityTargetingMode.AdjacentCell ? "chosen adjacent cell." : "one of eight directions; shape and interception as described above.");
            AppendCooldown(text, actor, spec);
        }

        static void AppendCooldown(StringBuilder text, Entity actor, ActivatedAbilitySpec spec)
        {
            text.Append("\nCooldown: ").Append(spec.Cooldown).Append(" turns after successful use");
            int sooner = Willpower.Percent(actor);
            text.Append(sooner > 0 && spec.Cooldown > 1 ? ", " + sooner + "% sooner with your Willpower." : ".");
        }

        static void AppendLiveBuffs(StringBuilder text, Entity actor)
        {
            var effects = actor.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects == null) return;
            foreach (var effect in effects)
                if (effect != null && effect.Duration > 0 && (effect.GetType().Name == "LeyTapEffect" || effect.GetType().Name == "HeartFlameEffect"))
                    text.Append("\nActive spell bonus: ").Append(EffectDescriber.Describe(effect));
        }
        static string PurchaseState(Entity actor, BuySkillAction.Result result)
        {
            if (result.Succeeded) return "Available to buy.";
            switch (result.Reason)
            {
                case BuySkillAction.FailureReason.InsufficientSP: return "More SP needed.";
                case BuySkillAction.FailureReason.MissingPrereq: return "Requires " + ClassNames(actor, result.Detail) + ".";
                case BuySkillAction.FailureReason.StatMinNotMet: return result.Detail + " requirement not met.";
                case BuySkillAction.FailureReason.Exclusion: return "Incompatible with " + ClassNames(actor, result.Detail) + ".";
                case BuySkillAction.FailureReason.NotPurchasable: return "Learned through discovery; not sold here.";
                default: return "Currently unavailable.";
            }
        }
        static string ClassNames(Entity actor, string classes)
        {
            var names = classes.Split(',');
            for (int i = 0; i < names.Length; i++)
            {
                var name = names[i].Trim();
                names[i] = DisplayClassName(actor, name);
            }
            return string.Join(", ", names);
        }
        /// <summary>Requirement labels honor hidden and obfuscated knowledge, including in readers.</summary>
        public static string DisplayClassName(Entity actor, string cls)
        {
            string name; int flags;
            if (SkillRegistry.TryGetSkillByClass(cls, out var root)) { name=root.Name; flags=root.Flags; }
            else if (SkillRegistry.TryGetPowerByClass(cls, out var power)) { name=power.Name; flags=power.Flags; }
            else return "Unknown requirement";
            var result=SkillPurchaseEligibility.Evaluate(actor,cls);
            bool owned=actor?.GetPart<SkillsPart>()?.HasSkill(cls)==true;
            if (!owned && ((flags&SkillData.FLAG_HIDDEN)!=0 || ((flags&SkillData.FLAG_OBFUSCATED)!=0
                && !result.Succeeded && result.Reason!=BuySkillAction.FailureReason.InsufficientSP))) return "Unknown requirement";
            return name;
        }
        static string Attributes(string attributes, string minimum)
        {
            var attrs = attributes.Split('|'); var mins = minimum.Split('|'); var groups = new string[Math.Min(attrs.Length, mins.Length)];
            for (int i = 0; i < groups.Length; i++)
            {
                var a = attrs[i].Split(','); var m = mins[i].Split(','); var requirements = new string[Math.Min(a.Length, m.Length)];
                for (int j = 0; j < requirements.Length; j++) requirements[j] = a[j].Trim() + " " + m[j].Trim();
                groups[i] = string.Join(" and ", requirements);
            }
            return string.Join(" or ", groups);
        }
    }
}
