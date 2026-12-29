from pathlib import Path
d=Path(__file__).parent
p=Path((d/'owned').read_text().splitlines()[0])
s=p.read_text()
assert s==(d/'before'/p).read_text()
t='            var committed = ApplyDamageCore(defender, damage, attacker, zone, audioAttempt);'
assert s.count(t)==1
s=s.replace(t,'''            string hitVerb = naturalTwenty ? $"{CRITICAL_HIT_TAG}LY {baseHitVerb}" : baseHitVerb;
            var hitText = new DirectHitText(attackerName, srcTag, hitVerb, defenderName, partDesc);
            var committed = ApplyDamageCore(defender, damage, attacker, zone, audioAttempt, directHit: hitText);''')
i=s.index('            // Tier 2.1: nat-20 hits include the CRITICAL_HIT_TAG')
j=s.index('            // Pass 4 §4A:',i)
s=s[:i]+'''            // A veto or full mitigation can return before any HP change.
            if (actualDamage == 0) hitText.Report(0, hpAfter);

'''+s[j:]
old='''        private static (int ActualDamage, bool Killed) ApplyDamageCore(Entity target, Damage damage, Entity source,
            Zone zone, WorldAudioCombatAttempt audioAttempt, string periodicCause = null)'''
assert s.count(old)==1
s=s.replace(old,'''        // Only the direct strike owns this text. A reaction may deal damage of
        // its own before the strike returns, even within the same strike scope.
        private readonly struct DirectHitText
        {
            private readonly string _attacker, _hand, _verb, _defender, _location;

            public DirectHitText(string attacker, string hand, string verb, string defender, string location)
            {
                _attacker = attacker;
                _hand = hand;
                _verb = verb;
                _defender = defender;
                _location = location;
            }

            public void Report(int amount, int remaining)
            {
                string health = remaining > 0 ? $" ({remaining} HP remaining)" : "";
                MessageLog.Add($"{_attacker}{_hand} {_verb} {_defender}{_location} for {amount} damage!{health}");
            }
        }

        private static (int ActualDamage, bool Killed) ApplyDamageCore(Entity target, Damage damage, Entity source,
            Zone zone, WorldAudioCombatAttempt audioAttempt, string periodicCause = null, DirectHitText? directHit = null)''')
key='                if (!committed.Killed && committed.ActualDamage > 0)'
assert s.count(key)==1
s=s.replace(key,'''                // Report the clamped loss before waking, reactions, death or drops
                // can change the story. A pre-commit reflection may have killed the source.
                if (directHit.HasValue && committed.ActualDamage > 0
                    && !IsDeathHandled(source) && source.GetStatValue("Hitpoints", 0) > 0)
                    directHit.Value.Report(committed.ActualDamage, target.GetStatValue("Hitpoints", 0));
'''+key)
p.write_text(s)
