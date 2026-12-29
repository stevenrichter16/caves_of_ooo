from scrape import *
old=json.loads((ROOT/'old-behind-rock.json').read_text())['data']['result']
s=survey('new-behind-rock')
for k in ('zone','x','y','tick','hp','drams','inventory','sources'):
    assert s[k]==old[k],(k,s[k],old[k])
assert not source(s)['ray'] and not s['scrapeRows'] and source(s)['remaining']==4,s
menu=open_scraper('new-scraper-behind-rock')
assert not any(a['command'].startswith(('ScrapeSource','ScrapePack')) for a in menu['actions']),menu
snap('03-new-no-vent-through-rock')
back_out()
s=survey('new-unchanged-behind-rock')
for k in ('x','y','tick','hp','inventory','sources'):
    assert s[k]==old[k],(k,s[k],old[k])

walk(24,9,'ordinary-around-rock')
seen=survey('source-from-clear-side')
v=source(seen)
assert v['visible'] and v['explored'] and v['ray'] and v['rawDistance']==2 and v['remaining']==4,seen
quote=seen['scrapeRows'][0]
assert quote['Command'].startswith('ScrapePack|14443|') and not quote['IsDisabled'],quote
menu=open_scraper('new-visible-pack-scrape')
select_scrape(menu,quote['Command'],'04-clear-side-pack-quote')
p=survey('new-pack-scrape-paid')
assert p['tick']==seen['tick']+10 and count(p,'VentScale')==1 and source(p)['remaining']==3,p
keep('ReachedAndScraped')

walk(23,9,'adjacent-vent')
menu=aims(work(22,10,'adjacent-source-menu'),VENT,by_prefix('ScrapeSource|14443|'))
choose(menu,by_prefix('ScrapeSource|14443|'),'05-adjacent-source-scrape')
q=survey('new-world-scrape-paid')
assert count(q,'VentScale')==2 and source(q)['remaining']==2,q
assert len([i for i in q['inventory'] if i['ID']==SCRAPER])==1,q
keep('ScrapedSharedVein')
print('Matched wall and paid clear approaches',s['tick'],p['tick'],q['tick'],q['hp'],flush=True)
