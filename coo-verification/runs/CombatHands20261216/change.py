from pathlib import Path
import sys
def patch(p,*edits):
 p=Path(p);s=p.read_text()
 for a,b in edits:
  assert s.count(a)==1,(p,a)
  s=s.replace(a,b)
 p.write_text(s)
patch(sys.argv[1],
('private readonly string _subject, _kind;', 'private readonly string _subject, _kind, _from;'),
('public DamageLossText(string subject, string kind, bool enhancement = false)', 'public DamageLossText(string subject, string kind, bool enhancement = false, string from = null)'),
('_enhancement = enhancement;', '_enhancement = enhancement;\n                _from = from;'),
('MessageLog.Add($"{_subject} takes {amount}{kind} damage.");','string origin = _from == null ? "" : " from " + _from;\n                MessageLog.Add($"{_subject} takes {amount}{kind} damage{origin}.");'))
patch(sys.argv[2],
('string kind, bool damagesStructures = false, bool reportZero = true)', 'string kind, bool damagesStructures = false, bool reportZero = true, string coating = null)'),
('var text = new CombatSystem.DamageLossText(subject, kind);','''var text = new CombatSystem.DamageLossText(subject, kind,
                from: coating != null && subject != null ? $"the {coating} coating" : null);'''),
('string cause = kind == "acid" ? "acid corrosion" : kind == "bleed" ? "blood loss" : kind;','string cause = coating ?? (kind == "acid" ? "acid corrosion" : kind == "bleed" ? "blood loss" : kind);'))
patch(sys.argv[3],
('CombatSystem.ApplyDamage(target, dmg, FiniteLiquidFilmPart.ResolveSource(zone, SourceActorId), zone);','''var source = FiniteLiquidFilmPart.ResolveSource(zone, SourceActorId);
                ApplyPeriodicDamage(target, dmg, source, zone, kind: null, reportZero: false, coating: LiquidName);'''),
('int before = hp.BaseValue;\n            int after = System.Math.Min(before + heal, hp.Max);','int visibleBefore = hp.Value;\n            int before = hp.BaseValue;\n            int after = System.Math.Min(before + heal, hp.Max);'),
('hp.BaseValue = after;\n            Diag.Record("liquid", "HealTick"', '''hp.BaseValue = after;
            int recovered = hp.Value - visibleBefore;
            if (recovered > 0 && MessageLog.CanObserve(target))
                MessageLog.Add($"{target.GetDisplayName()} recovers {recovered} HP from {LiquidName}.");
            Diag.Record("liquid", "HealTick"'''))
