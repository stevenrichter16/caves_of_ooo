from verify import *
for m in ['venom','venomcover']:
 check(m,'again')
 print(carried(m,'19790'))
 assert carried(m)==carried('open')
 assert carried(m,'19790')==[('19792','HealingTonic',1,None),('19794' if m=='venom' else '19795','TonicFlask',1,0)]
 assert 'Antidote PoisonedEffect' in obs(m,'exposure')
 assert 'HealingTonic,TonicFlask ]' in obs(m,'again')
 assert obs(m,'again').startswith('3840 19790@43,12/19:agi14:dv6:raw0:cf:seen'+str(m=='venom'))
 assert not any('Returned' in l for l in log(m,'again'))
assert log('venomcover','again')==log('venomcover','prep')
assert log('venom','again')[-3:]==['marlback patchbearer takes 1 poison damage.','marlback patchbearer is no longer poisoned.','marlback patchbearer drinks antidote.']
print('Matching counts and types after both real treatments. Only visible patient reported.')
