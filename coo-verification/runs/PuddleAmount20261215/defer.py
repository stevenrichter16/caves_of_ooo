from pathlib import Path
for f in ['Entities/Entity','Effects/StatusEffectsPart']:
 p=Path('Assets/Scripts/Gameplay/'+f+'.cs')
 s=p.read_text()
 sig='internal bool ApplyEffectWithReceipt(Effect effect, Entity source, Zone zone, Action beforeChange, Action afterChange)'
 assert s.count(sig)==1
 s=s.replace(sig,'''internal bool ApplyEffectWithReceipt(Effect effect, Entity source, Zone zone, Action beforeChange, Action afterChange,
            Action<Action> afterCommit = null)''')
 if f.startswith('Entities'):
  s=s.replace('ApplyEffectWithReceipt(effect, source, zone, beforeChange, afterChange);','ApplyEffectWithReceipt(effect, source, zone, beforeChange, afterChange, afterCommit);')
 else:
  s=s.replace('ApplyEffectInternal(effect, source, zone, false, beforeChange, afterChange);','ApplyEffectInternal(effect, source, zone, false, beforeChange, afterChange, afterCommit);')
  s=s.replace('Action beforeChange = null, Action afterChange = null)', 'Action beforeChange = null, Action afterChange = null, Action<Action> afterCommit = null)')
  for target in ('existing','effect'):
   old='if (!alreadyActive) TryNotifyStatusOnset('+target+', zone);'
   assert old in s
   s=s.replace(old, 'if (!alreadyActive) NotifyStatusOnset('+target+', zone, afterCommit);')
  i=s.index('        private void TryNotifyStatusOnset(')
  s=s[:i]+'''        // A paid action can still roll back after the effect takes hold. Only
        // the floating word waits. Gameplay and lifecycle events stay immediate.
        private void NotifyStatusOnset(Effect effect, Zone zone, Action<Action> afterCommit)
        {
            if (afterCommit == null) TryNotifyStatusOnset(effect, zone);
            else afterCommit(DeferredStatusOnset(effect, zone));
        }

        private Action DeferredStatusOnset(Effect effect, Zone zone)
            => () => TryNotifyStatusOnset(effect, zone);

'''+s[i:]
 p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Items/EmergencyDousingActions.cs')
s=p.read_text().replace('if (!target.ApplyEffect(incoming, actor, zone)) return Reject(actor, item, "wetness-refused");','''if (!target.ApplyEffectWithReceipt(incoming, actor, zone, null, null, tx.AfterCommit))
                    return Reject(actor, item, "wetness-refused");''')
p.write_text(s)
