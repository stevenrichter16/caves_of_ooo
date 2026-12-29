from scrape import *

paid=json.loads((ROOT/'new-world-scrape-paid.json').read_text())['data']['result']
again=survey('fresh-scraper-continue')
for k in ('zone','x','y','tick','hp','drams','inventory','sources','purseWeight'):
    assert paid[k]==again[k],(k,paid[k],again[k])
assert count(again,'VentScale')==2 and source(again)['remaining']==2
print('Fresh Continue',again['tick'],again['hp'],source(again)['remaining'],flush=True)
