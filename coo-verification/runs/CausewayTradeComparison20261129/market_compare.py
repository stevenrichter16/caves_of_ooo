from compare import state, obj, start, stop, archive
from work import *
import heapq
import os

BUYER=os.environ.get('COO_FIELD_BUYER','elder')
EXPECTED={'quiet': ('18120',()), 'covered': ('18124',('18122','18123'))}


def find_buyer(branch, wanted=BUYER, entered=False):
    if entered:
        return walk_to_merchant(branch,wanted)
    keys('LeftShift+Comma')
    atlas=state(branch+'-buyer-atlas')
    assert (atlas['x'],atlas['y'],atlas['zone'])==(49,10,'WorldMap'),atlas
    keys('LeftArrow','LeftArrow','LeftArrow','LeftArrow','UpArrow')
    atlas=state(branch+'-buyer-sumphold-atlas')
    assert (atlas['x'],atlas['y'],atlas['zone'])==(45,9,'WorldMap'),atlas
    keys('LeftShift+Period')
    location=state(branch+'-buyer-arrival')
    assert (location['x'],location['y'],location['zone'],location['hp'])==(39,11,'Overworld.15.6.0',17),location
    label=branch+'TownLanding'
    if not (ROOT/'archives'/label/'receipt.json').exists():
        keys('F5')
        subprocess.run([sys.executable,str(ROOT/'archive.py'),label,branch+'-market-fork.json'],check=True,capture_output=True,text=True)
    return walk_to_merchant(branch,wanted)


def walk_to_merchant(branch,wanted):
    prior_steps=[(40,10),(41,9),(42,8),(41,7),(42,6)]
    for n in range(10):
        scout=call('local-buyers',branch+'-east-scout-'+str(n))
        assert scout['hp']==17,scout
        candidates=[v for v in scout['shoppers'] if v['name']==wanted]
        if n<len(prior_steps):
            x,y=prior_steps[n]
            g=call('grid')
            assert g['rows'][y][x]=='.' and all(max(abs(e['x']-x),abs(e['y']-y))>1 for e in scout['wildlife']),scout
            keys(DIRECTIONS[(x-scout['x'],y-scout['y'])])
            continue
        if len(candidates)!=1:
            if (scout['x'],scout['y'])==(42,6):
                g=call('grid')
                if g['rows'][5][42]=='.' and all(max(abs(w['x']-42),abs(w['y']-5))>1 for w in scout['wildlife']):
                    keys('UpArrow')
                    continue
            raise RuntimeError(('Eligible buyer not visible from the east route', wanted, scout))
        buyer=candidates[0]
        dx,dy=buyer['x']-scout['x'],buyer['y']-scout['y']
        if max(abs(dx),abs(dy))<=1:
            return buyer
        g=call('grid',branch+'-town-grid-'+str(n))
        from_at=(scout['x'],scout['y'])
        reach=(buyer['x'],buyer['y'])
        dangers=[(one['x'],one['y']) for one in scout['wildlife']]
        def gap(a,b):return max(abs(a[0]-b[0]),abs(a[1]-b[1]))
        queue=[(0,from_at,[])]; best={from_at:0}
        while queue:
            cost,current,steps=heapq.heappop(queue)
            if gap(reach,current)<=1:
                keys(steps[0])
                break
            if cost!=best[current]:continue
            for (dx,dy),key in DIRECTIONS.items():
                x,y=current[0]+dx,current[1]+dy
                if not 35<=x<=46 or not 3<=y<=14 or g['rows'][y][x]!='.':continue
                danger=min((gap((x,y),e) for e in dangers),default=8)
                if danger<=2:continue
                pos=(x,y)
                total=cost+1+max(0,5-danger)
                if total>=best.get(pos,10**9):continue
                best[pos]=total
                heapq.heappush(queue,(total,pos,steps+[key]))
        else: raise RuntimeError(('Stop at observed road obstacle',scout))
    raise RuntimeError(('Buyer moved beyond the short approach',buyer))


def open_trade(branch,buyer):
    menu=work(buyer['x'],buyer['y'],branch+'-buyer-menu')
    choose(aims(menu,buyer['ID'],'Chat'),'Chat')
    d=call('dialogue',branch+'-buyer-dialogue')
    assert d['open'],d
    choice=next(i for i,t in enumerate(d['choices']) if 'trade' in t.lower())
    if choice: keys(*(['DownArrow']*choice))
    keys('Enter')
    entered=call('sale-receipt',branch+'-buyer-stock')
    assert entered['buyerId']==buyer['ID'] and entered['buyer']==buyer['name'],entered
    return entered


def sell_one(id,label,show=False):
    s=call('trade-cursor')
    if s['panel']!=1:
        keys('Tab')
        s=call('trade-cursor')
    row=next(entry for entry in s['pack'] if entry['ID']==id)
    assert row['count']==1,row
    change=row['i']-s['right']
    if change: keys(*(['DownArrow' if change>0 else 'UpArrow']*abs(change)))
    selected=call('trade-cursor',label+'-selected')
    assert selected['right']==row['i'] and not selected['deal'],selected
    keys('Enter')
    quote=call('sale-receipt',label+'-quote')
    q=quote['quote']
    assert q=={'ID':id,'BlueprintName':row['BlueprintName'],'price':q['price'],'count':1,'panel':1} and q['price']>0,quote
    if show: snap(label)
    keys('Y')
    done=call('sale-receipt',label+'-paid')
    revenue=done['drams']-quote['drams']
    assert revenue==q['price']==quote['buyerPurse']-done['buyerPurse'],(quote,done)
    assert done['buyerId']==quote['buyerId'] and done['quote'] is None,done
    assert all(item['ID']!=id for item in done['pack']),done
    amount=lambda s:sum(o['units'] for o in s['buyerStock'] if o['BlueprintName']==row['BlueprintName'])
    assert amount(done)==amount(quote)+1,(quote,done)
    if not any(item['ID']==id for item in done['buyerStock']):
        assert amount(quote)>0,done
    return revenue


def run_market(branch,wanted=BUYER):
    settled=(ROOT/'archives'/(branch+'BuyerSales')/'receipt.json').exists()
    assert not settled, f'{branch} already has a completed sale checkpoint'
    ready=(ROOT/'archives'/(branch+'BuyerApproach')/'receipt.json').exists()
    replay=(ROOT/'archives'/(branch+'TownLanding')/'receipt.json').exists()
    checkpoint='fork-'+branch+'-baked'
    if replay or ready:
        checkpoint='fork-'+branch+('-approach' if ready else '-town')
        current=(ROOT/('fork-'+branch+'-baked.cs')).read_text()
        current=current.replace('/archives/'+branch+'Baked/','/archives/'+branch+('BuyerApproach' if ready else 'TownLanding')+'/')
        (ROOT/(checkpoint+'.cs')).write_text(current)
    start(checkpoint,branch+'-market-fork','Overworld.15.6.0' if replay or ready else 'Overworld.19.7.0')
    baked=state(branch+('-market-source-approach' if ready else '-market-source-town' if replay else '-market-source'))
    clay,oils=EXPECTED[branch]
    assert (baked['tick'] in (5910,5920) if ready else baked['tick']==(5860 if replay else 5740)) and baked['hp']==17 and baked['drams']==17,baked
    assert all(obj(baked,id)['held']==baked['actor'] for id in (clay,*oils)),baked
    if ready:
        local=call('local-buyers',branch+'-approach-fresh')
        buyer=next(v for v in local['shoppers'] if v['name']==wanted)
        assert max(abs(local['x']-buyer['x']),abs(local['y']-buyer['y']))<=1,(local,buyer)
    else:
        buyer=find_buyer(branch,wanted,replay)
    label=branch+'BuyerApproach'
    if not (ROOT/'archives'/label/'receipt.json').exists():
        keys('F5')
        subprocess.run([sys.executable,str(ROOT/'archive.py'),label,branch+'-market-fork.json'],check=True,capture_output=True,text=True)
    enter=open_trade(branch,buyer)
    sale=sell_one(clay,branch+'-clay-confirm',show=True)
    premium=[sell_one(oil,branch+'-oil-confirm-'+str(i+1),show=i==0) for i,oil in enumerate(oils)]
    back_out()
    final=state(branch+'-market-final')
    assert final['hp']==17 and final['drams']==enter['drams']+sale+sum(premium),final
    keys('F5')
    result=subprocess.run([sys.executable,str(ROOT/'archive.py'),branch+'BuyerSales',branch+'-market-fork.json'],check=True,capture_output=True,text=True)
    print(branch,'buyer',buyer,'clay',sale,'oil',premium,'purse',final['drams'],'tick',final['tick'],flush=True)
    return final


if __name__=='__main__':
    for branch in (sys.argv[1:] or ['quiet','covered']):
        try: run_market(branch)
        finally: stop()
