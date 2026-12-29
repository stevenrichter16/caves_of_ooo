from footing import *
fresh=call('quartz-state','fresh-quartz-restored')
assert (fresh['x'],fresh['y'],fresh['tick'],fresh['hp'])==(70,18,9290,27)
assert fresh['quartz']==[{'id':'72083','n':1}] and fresh['placed']==[{'id':'72085','x':70,'y':18,'life':28,'enabled':True}],fresh['placed']
snap('05-fresh-continue')
for n in (14,13,1):
    keys(*['Period']*n)
    after=call('quartz-state',f'quartz-after-wait-{n}')
    assert (after['x'],after['y'])==(70,18) and after['hp']>14
    print(n,after['tick'],after['hp'],after['placed'],flush=True)
assert after['placed']==[] and after['quartz']==fresh['quartz']
snap('06-expired-same-position')
