using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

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
    public class HouseDramaPart : Part, IInventoryActionReceiptOwner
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

        private const string ReadTally = "ReadOfferedHouseTally";
        public bool OwnsInventoryReceipt(string command) => command == ReadTally;

        internal const string HomeProperty = "HouseDramaHomeZone";
        // Unlike a tile or a recent sound, both of these properties are written at settlement creation.
        internal string HomeZone => ParentEntity?.GetProperty(HomeProperty) ?? ParentEntity?.GetProperty("SettlementId");
        internal bool IsTravelling => ParentEntity?.HasEffect<RecruitedEffect>() == true
            || ParentEntity?.GetPart<BrainPart>()?.PartyLeader != null;

        // Only two observations of the same ordinary step form a witnessed departure.
        // The pending half never belongs in a saved game.
        [System.NonSerialized] private Cell observedFrom, observedTo;
        [System.NonSerialized] private List<Entity> observers;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" || (e.ID == "InventoryAction" && e.GetStringParameter("Command") == ReadTally))
                return HandleOfferedTally(e);

            if (e.ID == "BeforeMove" && e.GetParameter<Entity>("Actor") == ParentEntity)
            {
                observedFrom = observedTo = null;
                observers?.Clear();
                var from = e.GetParameter<Cell>("SourceCell");
                var to = e.GetParameter<Cell>("TargetCell");
                if (string.IsNullOrEmpty(DramaID) || string.IsNullOrEmpty(NpcId)
                    || from == null || to == null || from.ParentZone != to.ParentZone
                    || !AIHelpers.IsAdjacent(from.X, from.Y, to.X, to.Y)
                    || !VisiblePersonAt(from)) return true;

                observedFrom = from;
                observedTo = to;
                foreach (var resident in from.ParentZone.GetReadOnlyEntitiesWithPart<BrainPart>())
                    if (resident != ParentEntity && HouseWitnessDirections.IsResident(resident, from.ParentZone)
                        && CanWitness(resident, ParentEntity, from))
                        (observers ??= new List<Entity>()).Add(resident);
            }
            else if (e.ID == "AfterMove" && e.GetParameter<Entity>("Actor") == ParentEntity)
            {
                var from = observedFrom;
                var to = observedTo;
                observedFrom = observedTo = null;
                if (from != null && to == e.GetParameter<Cell>("Cell") && !e.GetParameter<bool>("Forced")
                    && from.X == e.GetIntParameter("OldX", -1) && from.Y == e.GetIntParameter("OldY", -1)
                    && observers?.Count > 0 && VisiblePersonAt(to))
                {
                    string sighting = null;
                    foreach (var resident in observers)
                        if (HouseWitnessDirections.IsResident(resident, to.ParentZone) && CanWitness(resident, ParentEntity, to))
                        {
                            sighting ??= HouseWitnessDirections.VillageArea(from.X, from.Y) + ", walking "
                                + SoundingRodPart.Bearing(to.X - from.X, to.Y - from.Y);
                            HouseWitnessDirections.RememberDeparture(resident, to.ParentZone, this, sighting);
                        }
                }
                observers?.Clear();
            }
            return true;
        }

        private bool HandleOfferedTally(GameEvent e)
        {
            var reader = e.GetParameter<Entity>("Actor");
            var merchant = ParentEntity;
            var zone = e.GetParameter<Zone>("Zone") ?? reader?.SpatialZone;
            var cell = e.GetParameter<Cell>("WorldMenuCell") ?? zone?.GetEntityCell(merchant);
            bool CanRead() => cell != null && merchant?.GetPart<HouseDramaPart>() == this
                && zone?.GetEntityCell(merchant) == cell
                && HouseWitnessNotes.CanReadSaltTally(reader, merchant, zone);
            if (!CanRead()) return true;

            if (e.ID == "GetInventoryActions")
            {
                e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint(ReadTally,
                    "read the offered dispatch tally", ReadTally, "Read the entry Maren is holding open.", 'r', 15,
                    false, ActionTime.Free).AtVisibleEntity(zone, merchant);
                return true;
            }

            var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (transaction == null || !transaction.TryClaim(merchant, reader, ReadTally)) return true;
            transaction.BeforeCommit(CanRead);
            transaction.AfterCommit(() => HouseWitnessNotes.TryReadSaltTally(reader, merchant, zone));
            e.Handled = true;
            return false;
        }

        private bool VisiblePersonAt(Cell cell)
        {
            return WorldResourceActions.Ground(ParentEntity, cell.ParentZone)
                && cell.ParentZone.GetEntityCell(ParentEntity) == cell
                && ParentEntity.GetPart<RenderPart>()?.Visible == true
                && !CombatSystem.IsDeathHandled(ParentEntity) && ParentEntity.GetStatValue("Hitpoints") > 0;
        }

        internal static bool CanWitness(Entity resident, Entity subject, Cell seen)
        {
            if (seen == null || subject.GetPart<RenderPart>()?.Visible != true) return false;
            var zone = seen.ParentZone;
            var eye = zone.GetEntityCell(resident);
            var brain = resident.GetPart<BrainPart>();
            return eye != null && brain != null && resident.HasPart<ConversationPart>()
                && WorldResourceActions.ActorCurrent(resident, zone)
                && !resident.HasEffect<AsleepByGasEffect>() && !resident.HasEffect<HibernatingEffect>()
                && CreatureBehaviors.PerceptionOf(resident) == null
                && AIHelpers.ChebyshevDistance(eye.X, eye.Y, seen.X, seen.Y) <= brain.SightRadius
                && AIHelpers.HasLineOfSight(zone, eye.X, eye.Y, seen.X, seen.Y);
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
