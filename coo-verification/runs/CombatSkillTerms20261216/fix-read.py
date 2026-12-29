from pathlib import Path
d=Path(__file__).parent
yard,wood,build,content=map(Path,(d/'owned').read_text().splitlines())
s=build.read_text()
a='A fallen beam blocks the service opening on the other side.'
b='If a fallen beam blocks the service opening on the other side, haul it aside or cut it up.'
c='A fallen beam blocks the service opening. Haul it back, step aside and let go to clear a path to the cache. Or cut it up with a hatchet for 2 timber.'
e="The dispatch yard's service opening leads to the cache. To haul a beam clear, pull it toward you, step aside and let go."
assert s.count(a)==s.count(c)==1
build.write_text(s.replace(a,b).replace(c,e))
s=yard.read_text()
l='                    StringAssert.Contains("service opening", parked);'
assert s.count(l)==1
yard.write_text(s.replace(l,l+'''
                    StringAssert.Contains("If a fallen beam blocks the service opening",
                        f.Role("trap").GetPart<ExaminablePart>().BuildExamineLine());'''))
