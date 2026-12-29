from pathlib import Path
g=Path('Assets/Scripts/Gameplay')
p=g/'AI/PlayerReputation.cs'
s=p.read_text()
i=s.index('        {',s.index('public static void Modify('))
j=s.index('        /// <summary>',i)
s=s[:i]+'''            => ModifyWithReceipt(faction, delta, silent);

        // A deed can succeed while standing is already at its limit. Report
        // the amount credited by this call, even if a later listener acts too.
        internal static int ModifyWithReceipt(string faction, int delta, bool silent = false)
        {
            if (string.IsNullOrEmpty(faction) || faction == "Player" || delta == 0) return 0;

            int oldRep = Get(faction);
            int newRep = Clamp((long)oldRep + delta);
            int applied = newRep - oldRep;
            if (applied == 0) return 0;

            var oldAttitude = GetAttitude(faction);
            _reputation[faction] = newRep;
            if (silent) return applied;

            var newAttitude = GetAttitude(faction);
            string displayName = FactionManager.GetDisplayName(faction);
            string direction = applied > 0 ? "improves" : "worsens";
            MessageLog.Add($"Your reputation with {displayName} {direction} by {Math.Abs(applied)}.");
            if (oldAttitude != newAttitude)
                MessageLog.Add($"{displayName} now considers you {GetAttitudeLabel(newAttitude)}.");
            return applied;
        }

'''+s[j:]
s=s.replace('private static int Clamp(int value)', 'private static int Clamp(long value)').replace('return Math.Max(MIN_REP, Math.Min(MAX_REP, value));','return (int)Math.Max(MIN_REP, Math.Min(MAX_REP, value));')
p.write_text(s)
p=g/'World/ClothClaimantPart.cs'
s=p.read_text().replace('PlayerReputation.Modify(TentRightOath.Faction, HonorRep);','int credited = PlayerReputation.ModifyWithReceipt(TentRightOath.Faction, HonorRep);').replace('new { gift = Gift, rep = HonorRep }','new { gift = Gift, requestedRep = HonorRep, rep = credited }')
p.write_text(s)
