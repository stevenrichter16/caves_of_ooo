namespace CavesOfOoo.Core
{
    /// <summary>Authored permission for a committed physical throw to make a
    /// distracting impact. Sound hunters remember its landing, never the item.</summary>
    public sealed class ClatteringPart : Part, IDescribeUse
    {
        public override string Name => "Clattering";
        public bool Enabled = true;
        public int Order => 45;
        public const string Guidance = "Throw onto clear ground: its clatter can draw an idle sound-hunter toward the landing. Audible living prey takes priority. The item stays on the ground for recovery; the throw costs one action.";
        public const string PreviewGuidance = "Clatter: can draw idle sound-hunters toward the landing. Audible prey takes priority. Recover the item afterward.";

        public static bool Applies(Entity item)
        {
            if (item == null) return false;
            int providers = 0;
            foreach (var part in item.Parts) if (part is ClatteringPart && ++providers > 1) return false;
            var explicitPart = item.GetPart<ClatteringPart>();
            if (explicitPart != null) return explicitPart.ParentEntity == item && explicitPart.Enabled;
            // Narrow compatibility for the two authored pre-existing items.
            // A saved instance is never mutated by a reader or eligibility check;
            // an explicit instance Part (including Enabled=false) always wins.
            if (item.BlueprintName != "Dagger" && item.BlueprintName != "Bone") return false;
            var blueprint = HarvestablePart.Factory?.GetBlueprint(item.BlueprintName);
            if (blueprint?.Parts == null || !blueprint.Parts.TryGetValue("Clattering", out var parameters)
                || parameters == null) return false;
            return !parameters.TryGetValue(nameof(Enabled), out string value)
                || bool.TryParse(value, out bool enabled) && enabled;
        }
        /// <summary>Live item eligibility shared by landing and readers. Custody,
        /// range and listener priorities are checked only by the actual landing.
        /// A throwable payload consumes the item instead of providing a decoy.</summary>
        public static bool CanSoundOnLanding(Entity item) => Applies(item)
            && !item.HasTag("Creature") && item.GetPart<PhysicsPart>()?.Takeable == true
            && !(item.GetPart<StackerPart>() is { StackCount: <= 0 })
            && !ThrowPayloadResolver.HasTonicPayload(item) && !item.HasPart<GasGrenadePart>();

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (context?.Owner == ParentEntity && CanSoundOnLanding(ParentEntity))
                guide.Choices.Add("Throwing: " + Guidance + " No crafting materials are needed for throwing.");
        }
    }
}
