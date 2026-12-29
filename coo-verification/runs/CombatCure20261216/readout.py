from pathlib import Path
import xml.etree.ElementTree as ET
d=Path(__file__).parent
red=ET.parse(d/'display-red.xml')
failed=red.findall('.//test-case[@result="Failed"]')
assert len(failed)==3 and all(any(t in c.get('name') for t in ('ARemainingConditionUsesOnlyRealTurnCounts','OneRecoveryPerCuredConditionThenOnlyAnItemUseIfAlreadyClear("Panacea")')) for c in failed)
cu,*_,desc=map(Path,(d/'owned').read_text().splitlines())
s=desc.read_text()
for old,new in [('''+ " damage a turn for "
                        + p.Duration + " turns."''','''+ " damage a turn"
                        + ForTurns(p.Duration) + "."'''),('''+ " for " + el.Duration + " turns."''','''+ ForTurns(el.Duration) + "."'''),('''+ " for " + s.Duration + " turns."''','''+ ForTurns(s.Duration) + "."''')]:
 assert s.count(old)==1,old;s=s.replace(old,new)
desc.write_text(s)
s=cu.read_text().replace('PoisonedEffect or BurningEffect or ConfusedEffect =>','PoisonedEffect or BurningEffect or ConfusedEffect or CharredEffect =>')
cu.write_text(s)
