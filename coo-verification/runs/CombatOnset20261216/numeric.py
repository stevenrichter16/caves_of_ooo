from pathlib import Path
d=Path(__file__).parent
cs,ct,ef,et=map(Path,(d/'owned').read_text().splitlines())
s=cs.read_text()
s=s.replace('directHit: hitText','directHit: hitText')
k='''            string periodicCause = null)
            => ApplyDamageCore(target, damage, source, zone, default, periodicCause).ActualDamage;'''
assert s.count(k)==1
s=s.replace(k,'''            string periodicCause = null, PeriodicDamageText periodicText = default)
            => ApplyDamageCore(target, damage, source, zone, default, periodicCause, periodicText: periodicText).ActualDamage;

        // The subject was visible when the tick began. Damage may remove the
        // subject, and its original source need no longer be present or alive.
        internal readonly struct PeriodicDamageText
        {
            private readonly string _subject, _kind;

            public PeriodicDamageText(string subject, string kind)
            {
                _subject = subject;
                _kind = kind;
            }

            public void Report(int amount)
            {
                if (_subject != null)
                    MessageLog.Add(_subject + " takes " + amount + " " + _kind + " damage.");
            }
        }''')
s=s.replace('WorldAudioCombatAttempt audioAttempt, string periodicCause = null, DirectHitText? directHit = null)','''WorldAudioCombatAttempt audioAttempt, string periodicCause = null,
            DirectHitText? directHit = null, PeriodicDamageText periodicText = default)''')
k='''                if (directHit.HasValue && committed.ActualDamage > 0
                    && source != null && !IsDeathHandled(source) && source.GetStatValue("Hitpoints", 0) > 0)
                    directHit.Value.Report(committed.ActualDamage, target.GetStatValue("Hitpoints", 0));'''
assert s.count(k)==1
s=s.replace(k,'''                if (committed.ActualDamage > 0)
                {
                    if (!directHit.HasValue)
                        periodicText.Report(committed.ActualDamage);
                    else if (source != null && !IsDeathHandled(source) && source.GetStatValue("Hitpoints", 0) > 0)
                        directHit.Value.Report(committed.ActualDamage, target.GetStatValue("Hitpoints", 0));
                }''')
cs.write_text(s)
s=ef.read_text();i=s.index('            // Scenery still uses hardness');j=s.index('\n        }',i)
s=s[:i]+'''            var text = new CombatSystem.PeriodicDamageText(subject, kind);
            if (structure == null)
            {
                string cause = kind == "acid" ? "acid corrosion" : kind == "bleed" ? "blood loss" : kind;
                int lost = CombatSystem.ApplyDamageAndGetAmount(target, damage, source, zone, cause, text);
                // A fully resisted or cancelled tick never committed a loss.
                if (lost == 0) text.Report(0);
                return;
            }

            // Scenery still uses hardness, destruction and spill rules. Its
            // structural HP can go negative, so cap only the displayed loss.
            text.Report(System.Math.Min(health, DestructionSystem.RouteDamage(target, damage, source, zone, narrateStrike: false)));'''+s[j:]
ef.write_text(s)
