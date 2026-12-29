from pathlib import Path
from scan import methods
import sys
d=Path(__file__).parent
cs,e,l,rt,dt,*effects=map(Path,(d/'owned').read_text().splitlines())
def change(p,before,after):
 s=p.read_text();assert s.count(before)==1,(p,before);p.write_text(s.replace(before,after))
# Only the outgoing message changes. Do not silence nested log producers or stop cleanup.
rows=list(methods());assert len(rows)==29 and set(p for p,*_ in rows)==set(effects)
for p,a,b,z in rows:
 v=z.replace('MessageLog.AddObserved(', 'ReportObservedRemoval(').replace('MessageLog.Add(', 'ReportRemoval(')
 s=p.read_text();assert z==s[a:b]
 p.write_text(s[:a]+v+s[b:])
change(l,'            MessageLog.AddObserved(target, subject + change + LiquidName + ".");','''            string message = subject + change + LiquidName + ".";
            if (removed) ReportObservedRemoval(target, message);
            else MessageLog.AddObserved(target, message);''')
anchor='        public virtual void OnRemove(Entity target) { }'
change(e,anchor,anchor+'''

        // Died dispatches the normal removal hooks to undo stats, light and other
        // state. Only the effect's exit message would falsely imply recovery.
        protected void ReportRemoval(string message)
        {
            if (LastRemovalCause != CAUSE_OWNER_DIED) MessageLog.Add(message);
        }

        protected void ReportObservedRemoval(Entity target, string message)
        {
            if (LastRemovalCause != CAUSE_OWNER_DIED) MessageLog.AddObserved(target, message);
        }''')
change(e,'? CombatSystem.ApplyDamageAndGetAmount(target, damage, source, zone)','''? CombatSystem.ApplyDamageAndGetAmount(target, damage, source, zone,
                    periodicCause: kind == "acid" ? "acid corrosion" : kind == "bleed" ? "blood loss" : kind)''')
for p,before,after in [
 ('ElectrifiedEffect','CombatSystem.ApplyDamage(target, damage, source: null, zone);','CombatSystem.ApplyDamageAndGetAmount(target, damage, null, zone, periodicCause: "electric shock");'),
 ('FungalInfectionEffect','CombatSystem.ApplyDamage(target, d, source: null, zone: zone);','CombatSystem.ApplyDamageAndGetAmount(target, d, null, zone, periodicCause: "fungal infection");'),
 ('PoisonedByGasEffect','CombatSystem.ApplyDamage(target, dmg, DamageSource, zone);','CombatSystem.ApplyDamageAndGetAmount(target, dmg, DamageSource, zone, periodicCause: "poison gas");')]:
 change(next(f for f in effects if f.stem==p),before,after)
change(cs,'''        internal static int ApplyDamageAndGetAmount(Entity target, Damage damage, Entity source, Zone zone)
            => ApplyDamageCore(target, damage, source, zone, default).ActualDamage;

        private static (int ActualDamage, bool Killed) ApplyDamageCore(Entity target, Damage damage, Entity source, Zone zone, WorldAudioCombatAttempt audioAttempt)''','''        // A cause is presentation-only and belongs to this hit. A reaction can
        // commit a different death before the original call returns.
        internal static int ApplyDamageAndGetAmount(Entity target, Damage damage, Entity source, Zone zone,
            string periodicCause = null)
            => ApplyDamageCore(target, damage, source, zone, default, periodicCause).ActualDamage;

        private static (int ActualDamage, bool Killed) ApplyDamageCore(Entity target, Damage damage, Entity source,
            Zone zone, WorldAudioCombatAttempt audioAttempt, string periodicCause = null)''')
change(cs,'                    HandleDeath(target, source, zone);','''                    HandleDeath(target, source, zone,
                        announce: periodicCause == null || MessageLog.CanObserve(target),
                        periodicCause: periodicCause);''')
change(cs,'        internal static void HandleDeath(Entity target, Entity killer, Zone zone, bool announce)','''        internal static void HandleDeath(Entity target, Entity killer, Zone zone, bool announce,
            string periodicCause = null)''')
change(cs,'''            string targetName = target.GetDisplayName();
            string killerName = killer?.GetDisplayName() ?? "something";
            if (announce) MessageLog.Add($"{targetName} is killed by {killerName}!");''','''            if (announce)
            {
                // A delayed hit can outlive or outdistance its source. Keep the
                // actual killer for credit and events even when only the cause is known.
                bool nameSource = periodicCause == null || (killer != target && MessageLog.CanObserve(killer)
                    && killer.SpatialZone == target.SpatialZone && (zone == null || killer.SpatialZone == zone));
                string killerName = nameSource ? killer?.GetDisplayName() ?? "something" : periodicCause;
                MessageLog.Add($"{target.GetDisplayName()} is killed by {killerName}!");
            }''')
