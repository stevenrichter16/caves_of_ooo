from pathlib import Path
import sys,re
d=Path(sys.argv[1])
for path in (d/'owned').read_text().splitlines():
 f=Path(path);s=f.read_text()
 if 'Retort.cs' in f.name:
  el=re.search('dmg.AddAttribute\\("([^"]+)"',s).group(1)
  i=s.index('        {',s.index('public override void OnDefenderAfterAttackMissed'))
  j=s.index('\n        }',i)+len('\n        }')
  f.write_text(s[:i]+'            => CombatSystem.ApplyElementalRetort(ctx, this, "'+el+'", RETORT_DAMAGE);'+s[j:])
 if f.name=='CombatSystem.cs':
  a='        private readonly struct DirectHitText'
  assert s.count(a)==1
  f.write_text(s.replace(a,(d/'retort.txt').read_text()+a))
