from scrape import *
walk(24,11,'wall-side-approach')
s=survey('old-behind-rock')
v=source(s)
assert s['zone']=='Overworld.13.7.2' and (s['x'],s['y'])==(24,11) and v['rawDistance']==2 and not v['ray'],s
assert len(s['scrapeRows'])==1 and s['scrapeRows'][0]['Command']=='ScrapeSource',s
keep('BehindRock')
menu=open_scraper('old-scraper-packed')
select_scrape(menu,'ScrapeSource','02-old-vent-through-rock')
paid=survey('old-scraped-through-rock')
assert count(paid,'VentScale')==count(s,'VentScale')+1 and source(paid)['remaining']==v['remaining']-1,paid
print('Old branch paid across solid rock at',paid['tick'],paid['hp'],v['ID'],v['remaining'],'to',source(paid)['remaining'],flush=True)
