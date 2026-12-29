import pathlib as p
r=p.Path(__file__).parent
test,audio,gas,sleep,damage,status,rite,info=map(p.Path,(r/'owned').read_text().splitlines())
def replace(f,a,b):
 s=f.read_text()
 assert s.count(a)==1,(f,a)
 f.write_text(s.replace(a,b))
sleep.write_text('''namespace CavesOfOoo.Core
{
    /// <summary>Shared by sleep vapor and Still Heart. Hibernation has separate rules.</summary>
    public class AsleepByGasEffect : Effect
    {
        public override string DisplayName => "asleep";
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        public AsleepByGasEffect(int duration = 5)
        {
            Duration = duration;
        }

        public override bool AllowAction(Entity target) => Duration == 0;

        public override void OnApply(Entity target)
        {
            if (target != null)
                MessageLog.AddObserved(target, target.HasTag("Player") ? "You fall asleep." : target.GetDisplayName() + " falls asleep.");
        }

        public override void OnRemove(Entity target)
        {
            if (target != null)
                ReportObservedRemoval(target, target.HasTag("Player") ? "You wake up." : target.GetDisplayName() + " wakes up.");
        }

        // TakeDamage listeners can still absorb the hit. Only break the sleep
        // that was present before the hit, after the survivor actually lost HP.
        internal void WakeAfterDamage(Entity target)
        {
            if (Duration == 0 || Owner != target || target.GetEffect<AsleepByGasEffect>() != this) return;
            Duration = 0;
            target.GetPart<StatusEffectsPart>().RemoveEffect(this);
        }

        public override bool OnStack(Effect incoming)
        {
            if (!(incoming is AsleepByGasEffect other)) return false;
            if (Duration != DURATION_INDEFINITE && (other.Duration == DURATION_INDEFINITE || other.Duration >= Duration))
            {
                Duration = other.Duration;
                // A renewed dose on the sleeper's turn gets its full time,
                // just like a fresh one. A weaker breath buys no extra turn.
                JustApplied = Owner != null && TurnManager.Active?.CurrentActor == Owner;
            }
            return true;
        }
    }
}
''')
replace(gas,'''            target.GetPart<StatusEffectsPart>()?.RemoveEffect<AsleepByGasEffect>();
            target.ApplyEffect(new AsleepByGasEffect(duration: duration), BaseGas.Creator, zone);''','''            // Refresh through the normal veto and stack rules. Breathing again
            // does not wake a sleeper or cancel a longer Still Heart effect.
            if (!target.ApplyEffect(new AsleepByGasEffect(duration), BaseGas.Creator, zone)) return false;''')
replace(damage,'                var takeDamage = GameEvent.New("TakeDamage");','''                var sleepBeforeHit = target.GetEffect<AsleepByGasEffect>();
                var takeDamage = GameEvent.New("TakeDamage");''')
replace(damage,'                WorldAudioCombat.Impact(audioAttempt, committed.ActualDamage);','''                if (!committed.Killed && committed.ActualDamage > 0)
                    sleepBeforeHit?.WakeAfterDamage(target);
                WorldAudioCombat.Impact(audioAttempt, committed.ActualDamage);''')
replace(status,'''                if (i < _effects.Count)
                    _effects[i].OnTurnStart(ParentEntity, e);''','''                if (i >= _effects.Count) continue;
                var effect = _effects[i];
                effect.OnTurnStart(ParentEntity, e);
                // Damage may remove an earlier sleep and shift this very
                // effect into the next slot. Never pay a periodic tick twice.
                if (i > 0 && i <= _effects.Count && _effects[i - 1] == effect) i--;''')
replace(status,'                    effect.OnTurnEnd(ParentEntity, e);','''                    effect.OnTurnEnd(ParentEntity, e);
                    // Same index shift as a damaging turn-start tick.
                    if (i > 0 && i <= _effects.Count && _effects[i - 1] == effect) i--;''')
replace(status,'''                    string name = ParentEntity.GetDisplayName();
                    string effectName = _effects[i].DisplayName;
                    MessageLog.Add(name + " is " + effectName + " and cannot act!");''','''                    string subject = ParentEntity.HasTag("Player") ? "You are " : ParentEntity.GetDisplayName() + " is ";
                    MessageLog.AddObserved(ParentEntity, subject + _effects[i].DisplayName + " and cannot act!");''')
replace(info,'''                    return "Asleep - helpless until damaged or it wears off"
                        + ForTurns(asleep.Duration) + ".";''','''                    return "Asleep" + ForTurns(asleep.Duration)
                        + ". Losing HP wakes the sleeper. More sleep vapor can renew the effect.";''')
replace(rite,'''                ? caster.GetDisplayName() + " stills a heart — it will not wake until struck."''','''                ? (caster.HasTag("Player") ? "You still a heart." : caster.GetDisplayName() + " stills a heart.")
                    + " Damage can wake the sleeper early."''')
replace(audio,'''            var e=GameEvent.New("TakeDamage");e.SetParameter("Damage",new Damage(1));effect.OnTakeDamage(owner,e);e.Release();Assert.AreEqual(0,effect.Duration);Start();''','''            CombatSystem.ApplyDamage(owner,new Damage(1),null,Zone);
            Assert.AreEqual(19,owner.GetStatValue("Hitpoints"));Assert.AreEqual(0,effect.Duration);Start();''')
replace(test,'''            // Wake-on-damage: when the effect's OnTakeDamage fires
            // with a non-zero Damage amount, Duration drops to 0
            // (StatusEffectsPart's EndTurn cleanup removes it).''','''            // A committed loss wakes the sleeper before the next action gate.''')
replace(test,'''            // Directly fire OnTakeDamage with a 0-amount Damage.
            var e = GameEvent.New("TakeDamage");
            var d = new Damage(0);
            e.SetParameter("Damage", (object)d);
            fx.OnTakeDamage(target, e);
            e.Release();''','''            CombatSystem.ApplyDamage(target, new Damage(0), null, zone);''')
replace(test,'StringAssert.Contains("damage", EffectDescriber.Describe(sleep).ToLowerInvariant());','StringAssert.Contains("Losing HP wakes", EffectDescriber.Describe(sleep));')
