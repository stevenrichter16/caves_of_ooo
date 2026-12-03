using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        // The host's pitch points to the next dawn. Replay in place before
        // reading the cord, then restore both files of the populated fork.
        IEnumerator SaltWaitThroughDawn(string workingPath)
        {
            const string carrierId = "concernguest:firsttent.clan:host";
            var concern = ConcernRegistry.Get("firsttent.clan");
            var host = Zone.GetReadOnlyEntities().First(e => e.BlueprintName == "TentRightHost");
            var guest = Zone.GetReadOnlyEntities().Single(e => e.ID == carrierId);
            int start = Tick;
            int dawn = (start / WorldClock.DayLengthTicks + 1) * WorldClock.DayLengthTicks;
            string binaryHash = HashFile(workingPath);
            string metadataHash = HashFile(HydroMetadataPath(workingPath));
            Require(ConcernConversation.StateOf(concern, host, Player) == ConcernConversation.State.Working,
                "the unspent dawn replay starts with an open concern and its original guest");
            int guestHp = guest.GetStatValue("Hitpoints");
            int travelerHp = Player.GetStatValue("Hitpoints");
            int waits = 0;
            string stopped = "reached dawn";
            int targetedTurns = 0;
            int lowestGuestHp = guestHp;
            while (Tick < dawn)
            {
                if (Zone.GetEntityCell(guest) == null || guest.GetStatValue("Hitpoints") <= 0 ||
                    ConcernConversation.StateOf(concern, host, Player) != ConcernConversation.State.Working)
                {
                    stopped = "the carrier or concern changed";
                    break;
                }
                if (Player.GetStatValue("Hitpoints") < travelerHp || waits >= 130)
                {
                    stopped = "traveler injured or wait limit reached";
                    break;
                }
                if (Zone.GetReadOnlyEntities().Any(e => e.GetPart<BrainPart>()?.Target == guest))
                    targetedTurns++;
                yield return Paid(Tap(Key.Period), "local", "first-tent-wait-for-dawn");
                waits++;
                lowestGuestHp = System.Math.Min(lowestGuestHp, guest.GetStatValue("Hitpoints"));
            }
            _observations.Add(new { phase = "carrier-next-dawn", start, dawn, end = Tick, waits, stopped, targetedTurns,
                lowestGuestHp, guestHp, guestHpAfter = guest.GetStatValue("Hitpoints"), travelerHp,
                travelerHpAfter = Player.GetStatValue("Hitpoints"), present = Zone.GetEntityCell(guest) != null,
                guest = guest.ID, cloth = guest.HasEffect<UnderTheClothEffect>(),
                state = ConcernConversation.StateOf(concern, host, Player).ToString() });
            yield return Capture("salt-wait-through-dawn");
            yield return RestoreAcidFork(workingPath, binaryHash, metadataHash);
            var restored = Zone.GetReadOnlyEntities().Single(e => e.ID == carrierId);
            var restoredHost = Zone.GetReadOnlyEntities().First(e => e.BlueprintName == "TentRightHost");
            Check("salt_dawn_replay", Tick == start && restored.GetStatValue("Hitpoints") == guestHp &&
                ConcernConversation.StateOf(concern, restoredHost, Player) == ConcernConversation.State.Working);
        }
    }
}
