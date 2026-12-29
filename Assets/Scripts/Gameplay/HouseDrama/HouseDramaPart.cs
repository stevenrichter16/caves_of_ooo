namespace CavesOfOoo.Core
{
    /// <summary>
    /// Attached to entities that participate in a House Drama as a named NPC role.
    /// Stores drama identity and role so conversation predicates and actions can
    /// query drama state via the speaker entity.
    ///
    /// Tags set on Initialize() are readable by the existing IfSpeakerHaveTag predicate,
    /// making drama-role-gated conversation nodes work without new predicates.
    /// </summary>
    public class HouseDramaPart : Part
    {
        public override string Name => "HouseDrama";

        /// <summary>Drama ID — matches HouseDramaData.ID in the JSON.</summary>
        public string DramaID;

        /// <summary>
        /// NPC role within the drama:
        /// FoundationalDead | LostDead | DiminishedHead | RisingInheritor |
        /// NamedAntagonist | SilencedHelper
        /// </summary>
        public string NpcRole;

        /// <summary>NPC ID — matches the Id field in NpcRoleData in the drama JSON.</summary>
        public string NpcId;

        // Older saves can still have a generic occupation on the borrowed
        // body. Read the authored identity without rewriting a saved name.
        internal string DisplayName(string fallback)
        {
            if (ParentEntity == null || !string.Equals(fallback, ParentEntity.BlueprintName,
                    System.StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(DramaID)
                || string.IsNullOrEmpty(NpcId) || ParentEntity.GetTag("DramaNpcId") != NpcId
                || ParentEntity.GetTag("DramaID") != DramaID) return fallback;
            var roles = Data.HouseDramaLoader.Get(DramaID)?.NpcRoles;
            if (roles != null)
                foreach (var role in roles)
                    if (role?.Id == NpcId && role.Role == NpcRole && role.Alive && !string.IsNullOrWhiteSpace(role.DisplayName))
                        return role.DisplayName;
            return fallback;
        }

        public override void Initialize()
        {
            if (ParentEntity == null) return;

            // Expose drama identity as tags so existing conversation predicates
            // (IfSpeakerHaveTag) can gate dialogue without new predicate code.
            ParentEntity.SetTag("DramaID", DramaID ?? "");
            ParentEntity.SetTag("NpcRole", NpcRole ?? "");
            ParentEntity.SetTag("DramaNpcId", NpcId ?? "");
        }
    }
}
