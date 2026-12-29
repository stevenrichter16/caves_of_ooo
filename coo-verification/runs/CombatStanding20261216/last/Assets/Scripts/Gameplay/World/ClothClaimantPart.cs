using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// H1.4 — a wayfarer who claimed the player's cloth (<see cref="ClothClaims"/>).
    /// When none of the pursuers is left standing in the zone while the guest
    /// lives under the player's cloth, the defence is honoured once: the guest
    /// pays what they carry (<see cref="Gift"/> drams) and Tent-Right standing
    /// rises (canon: standing is "gained by ... defending guests").
    /// Diag: effect/ClaimHonored.
    /// </summary>
    public class ClothClaimantPart : Part
    {
        public const int Gift = 40;
        public const int HonorRep = 5;

        public override string Name => "ClothClaimant";

        /// <summary>Comma-separated pursuer entity IDs. Public for save-reach.</summary>
        public string Pursuers;
        public bool Honored;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "EndTurn" && !Honored) TryHonor();
            return true;
        }

        /// <summary>Honour the defence if it is done. Public for tests.</summary>
        public bool TryHonor()
        {
            var guest = ParentEntity;
            var zone = guest?.SpatialZone;
            if (Honored || zone == null || guest.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(guest)) return false;
            var cloth = guest.GetEffect<UnderTheClothEffect>();
            if (cloth == null || !cloth.HostSworn || cloth.ExpiryTick <= WorldClock.CurrentTick) return false;
            // Older saves can contain a guest with no pursuit. Keep the promise
            // to the guest, but never turn missing pursuers into a rescue.
            if (string.IsNullOrWhiteSpace(Pursuers)) return false;
            var ids = Pursuers.Split(',');
            foreach (string id in ids)
                if (id.Length == 0 || id != id.Trim()) return false;
            Entity host = null;
            foreach (var e in zone.GetReadOnlyEntities())
            {
                if (System.Array.IndexOf(ids, e.ID) >= 0
                    && e.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(e)) return false;
                if (e.ID == cloth.HostId && e.HasTag("Player")) host = e;
            }
            if (host == null || host.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(host)
                || !TentRightOath.IsSworn()) return false;
            if (!Ledger.TryCredit(host, Gift, "guest-gift", out _)) return false;
            Honored = true;
            int credited = PlayerReputation.ModifyWithReceipt(TentRightOath.Faction, HonorRep);
            MessageLog.AddAnnouncement("Your guest gives you " + Gift + " drams. \"You stood between. This is all I carry that is mine.\"");
            if (Diag.IsChannelEnabled("effect"))
                Diag.Record("effect", "ClaimHonored", actor: host, target: guest, payload: new { gift = Gift, requestedRep = HonorRep, rep = credited });
            return true;
        }
    }
}
