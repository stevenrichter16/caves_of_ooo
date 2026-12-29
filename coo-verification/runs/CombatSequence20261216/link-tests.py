from collections import Counter
import xml.etree.ElementTree as x
def part(f,status=None):
 return Counter(e.get('fullname') for e in x.parse(f+'.xml').iter('test-case') if status==None or e.get('result')==status)
saved=part('final','Failed');passed=part('land','Passed')
assert sum(saved.values())==3 and not (saved-passed)
assert passed==part('land')
assert not part('land')-part('final')
assert not (part('../CombatConditions20261216/checked')-part('final','Passed'))
print('land',sum(passed.values()),'overlap',sum((passed&part('final')).values()),'corrected',sum(saved.values()),'total distinct cases',sum((passed|part('final','Passed')).values()))
