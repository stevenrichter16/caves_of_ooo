from pathlib import Path
d=Path(__file__).parent
paths=list(map(Path,(d/'owned').read_text().splitlines()))
et,ct,ef,lc=paths[:4]
def change(p,old,new):
 s=p.read_text();assert s.count(old)==1,(p,old,s.count(old));p.write_text(s.replace(old,new))
change(et,'''                Assert.AreEqual(dead ? 0 : 1, MessageLog.Count, (dead ? "defeated" : "living") + " subject: " + MessageLog.GetLast());''','''                int liveReports = effect is ElectrifiedEffect ? 2 : 1; // Contact also stuns this creature.
                Assert.AreEqual(dead ? 0 : liveReports, MessageLog.Count,
                    (dead ? "defeated" : "living") + " subject: " + MessageLog.GetLast());''')
key="        // Died dispatches the normal removal hooks"
change(ef,key,'''        // A final hit can dispatch effects after defeat. Gate only the subject's
        // new status text. Heat, coatings, nearby witnesses and drops still run.
        protected static void ReportOnset(Entity target, string message)
        {
            if (!CombatSystem.IsDeathHandled(target)) MessageLog.Add(message);
        }

        protected static void ReportObservedOnset(Entity target, string message)
        {
            if (!CombatSystem.IsDeathHandled(target)) MessageLog.AddObserved(target, message);
        }

'''+key)
change(lc,'else MessageLog.AddObserved(target, message);','else ReportObservedOnset(target, message);')
for p in paths[4:-1]:
 s=p.read_text();assert s==(d/'before'/p).read_text(),p
 i=s.index('public override void OnApply(Entity target)');j=s.index('\n        }',i)
 part=s[i:j];assert part.count("MessageLog.Add")==1,p
 part=part.replace('MessageLog.AddObserved(target, ','ReportObservedOnset(target, ').replace('MessageLog.Add(', 'ReportOnset(target, ')
 p.write_text(s[:i]+part+s[j:])
 if p.name in ('ParchedEffect.cs','ShatterArmorEffect.cs'):
  change(p,'MessageLog.Add(Owner.GetDisplayName()', 'ReportOnset(Owner, Owner.GetDisplayName()')
 if p.name=='RootedEffect.cs':
  change(p,') ExplainHold();',') ExplainHold(target);')
  change(p,'internal void ExplainHold()', 'internal void ExplainHold(Entity target)')
  change(p,'MessageLog.Add(message);', 'ReportOnset(target, message);')
change(paths[-1],'root.ExplainHold();','root.ExplainHold(ParentEntity);')
