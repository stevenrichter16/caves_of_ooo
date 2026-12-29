from shop import *
s=market('tine-purchase-before')
assert s['zone']=='Overworld.13.7.0' and s['drams']==50,s
assert any(i['ID']=='7372' and i['BlueprintName']=='Scraper' for e in s['entities'] for i in (e['stocks'] or [])),s
trade('7367','tine-scraper')
item=offer('7372',blueprint='Scraper'); quote=call('trade-cursor','tine-scraper-price')
assert item['ID']=='7372' and 0<net(quote)<=50,quote
snap('01-purchased-scraper-quote')
approve()
s=market('tine-purchase-paid')
assert s['drams']==50-net(quote) and any(i['ID']==item['ID'] for i in s['pack']),s
print('Bought exact Scraper7372',quote['summary'],flush=True)
keep('BoughtScraper')
walk(21,14,'tine-to-stair')
keys('LeftShift+Period')
s=call('current','tine-depth-one')
print({k:s[k] for k in ('zone','x','y','tick','hp')},flush=True)
assert s['zone']=='Overworld.13.7.1',s
