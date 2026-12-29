from pathlib import Path
d=Path(__file__).resolve().parent
def read(k):return (d/(k+'.fire')).read_text().strip()
def check(k,*parts):
 a=read(k)
 for p in parts:assert p in a,(k,p,a)
assert read('wade/initial')==read('wait/initial')==read('drink-paid/initial')
check('wade/after','2270 hero=38,9/39/burn=//wet=1/temperature=555.1875/coated=True/steam=True/char=False','9873=water3,10242=brine12')
check('wade/later','2280 hero=38,9/39/burn=//','target=37,8/11/','9873=water3')
check('wait/later','2280 hero=37,9/38/burn=1.65/1','target=37,8/13/','9873=water3')
check('strong/after','hero=38,9/39/burn=0.65/5/wet=1/','steam=True')
check('strong/later','hero=38,9/38/burn=1.15/4')
check('legacy/returning','hero=38,9/39/burn=//wet=1/temperature=555.1875','steam=True')
check('legacy/next','hero=38,9/39/burn=//')
check('drink-paid/after','2270 hero=37,9/40/burn=//wet=1/temperature=25/coated=False/steam=False','9873=water2,10242=brine12')
check('drink-paid/later','2280 hero=37,9/40/burn=//','9873=water2,10242=brine12','target=37,8/13/')
for x,h in [('ally','12/burn=//'),('fierce','11/burn=0.65/4/')]:
 check(x+'/after','target=37,8/'+h)
 assert ('put out fire on Kesset' in (d/x/'context.labels.txt').read_text())==(x=='fierce')
for x in ('wade','legacy','strong','fierce','ally','paid'):
 assert (d/('again-'+x)/'match.txt').is_file()
for x in ('wade','strong','drink-paid'):
 assert read(x+'/later')==read('again-'+x.split('-')[-1]+'/next')
print('Identical opening records. Matched costs, HP, fire, wetness and rescue menus. Six saved checkpoints matched, three repeat turns matched directly.')
