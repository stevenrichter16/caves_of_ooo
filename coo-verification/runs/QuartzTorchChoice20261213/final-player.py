from compare import *
w='release-preview'
launch(w,'at-forge')
open_food(w,'glow-quartz')
for which,condition in [('torch','held and lit'),('dagger','equipped')]:
 select(w,'infuse '+which+' at forge')
 lines=snap(w,'offer-'+which)
 assert f'+2 light radius while {condition}' in lines,lines[-15:]
 assert any(l=='2-10 / 13 choices - scroll to continue' or l=='1-9 / 13 choices - scroll to continue' for l in lines),lines[-18:]
 print(which,lines[-5:],flush=True)
pick(w,'infuse dagger at forge');game(w);archive(w,'release-paid');print(observations(w),flush=True);step(w,'quit')
w='release-return'
launch(w,'release-paid')
assert any(l.startswith('observed Dagger 2708') and 'bonus=2' in l for l in observations(w))
assert any(l.startswith('observed GlowQuartz 2720 stack=4') for l in observations(w))
print(observations(w),flush=True);step(w,'quit')
