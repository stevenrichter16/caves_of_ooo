"""Verify submitted commands and post-action state from the standalone drill."""
import csv,re,sys
from pathlib import Path

def require(ok,why):
    if not ok:raise SystemExit(why)

def take(name,folder,table):
    filename=root/folder
    require((filename/'done').is_file() and (filename/'design.txt').is_file(),folder+' incomplete')
    logs=(root/(folder+'-player.log')).read_text(errors='replace')
    require('Exception:' not in logs and 'Player left' not in logs,folder+' interrupted')
    with (filename/(name+'.tsv')).open() as f:
        rows=list(csv.DictReader(f,delimiter='\t'))
    with (Path(__file__).parent/table).open() as f:
        keys=next(row[5] for row in csv.reader(f,delimiter='\t') if row[0]==name)
    require(''.join(r['command'] for r in rows if r['command']!='-')==keys,name+' incomplete input')
    require(f'[SoddenClock] {name} frames={len(rows)} ' in logs,name+' clock')
    out=[s for s in logs.splitlines() if s.startswith('[Action] '+name+' ')]
    require(len(out)==len(keys)+2,name+' action count')
    for s in out:
        _,_,i,key,tick,coord,*rest=s.split()
        r=rows[int(i)]
        require((key,tick,coord)==(r['command'],r['tick'],f"{r['x']},{r['y']},"+
            ('Upper' if r['level']=='1' else 'Ground')),s)
    return out

def contains(row,*conditions):
    for s in conditions:require(s in row,f'Expected {s} in {row}')

def find(rows,*conditions):
    row=next((r for r in rows if all(q in r for q in conditions)),None)
    require(row,'No evidence for '+str(conditions))
    return row

def work(folder,table):
    stock=take('stock',folder,table)
    contains(stock[0],'timber=SalvagedTimber axe=Hatchet')
    find(stock,' G ','39,6,Upper','timber= axe=Hatchet')
    find(stock,' G ','43,6,Upper','timber= axe= hp=','SalvagedTimber')
    contains(stock[-1],'41,10,Ground')
    return stock

def harvest(name, start):
    mat=take(name,name,name+'.tsv')
    contains(mat[0],f'{start} 40,8,Ground','mat=WovenBasket[DriedPeatBrick]')
    find(mat,' T ',f'{start+70} 44,6,Upper','mat=WovenBasket[]',',DriedPeatBrick')
    saved=find(mat,' [ ')
    read=find(mat,' ] ')
    contains(saved,f'{start+90} 46,6,Upper','mat=WovenBasket[]',',DriedPeatBrick')
    contains(find(mat,' L '),f'{start+100} 45,6,Upper')
    require(saved.split(' [ ')[1]==read.split(' ] ')[1],'Drying mat save and load disagree')
    contains(mat[-1],f'{start+230} 58,8,Ground','mat=WovenBasket[]',',DriedPeatBrick')
    print('Took the one brick, saved and loaded the empty basket on the mat. Returned to ground at the side stair.')

def peat():
    harvest('drying',4310)
    work('cutting','cutting.tsv')
    cut=take('cutting','cutting','cutting.tsv')
    contains(cut[0],'4490 45,14,Ground','load=Grass,WovenBasket[SalvagedTimber] bank=Grass,PeatBank(10)')
    find(cut,' T ','4500 45,14,Ground','load=Grass,WovenBasket[]','SalvagedTimber*2')
    strikes=[row for row in cut if ' E ' in row and ',PeatBank(10)' not in row]
    require(len(strikes)==2,'Unexpected number of peat strikes')
    contains(strikes[0],'4510 45,14,Ground','bank=Grass,PeatBank(3)')
    contains(strikes[1],'4520 45,14,Ground','bank=Grass plank=')
    for row in cut:contains(row,'plank=Grass,Duckboard(8)')
    for key in (' [ ',' ] '):
        contains(find(cut,key),'4530 45,15,Ground','load=Grass,WovenBasket[] bank=Grass plank=','hp=40','SalvagedTimber*2')
    for i in range(5):find(cut,f'{4540+10*i} 45,{16+i},Ground')
    for i in range(7):find(cut,f'{4600+10*i} 47,{20-i},Ground')
    contains(cut[-1],'4660 47,14,Ground','load=Grass,WovenBasket[] bank=Grass plank=','hp=27','SalvagedTimber*2')
    print('Emptied the timber basket. Opened and reloaded a breach. Waded across and returned over the intact boards.')

def footing(name):
    dry=name=='rootway'
    steps=[8,7,6,5,4,3,2]+([3,4,5,6,7,8] if dry else [3])
    events=take(name,name,name+'.tsv')
    require(len(events)==len(steps)+1,name+' root crossing length')
    with (root/name/(name+'.tsv')).open() as f:
        frames=list(csv.DictReader(f,delimiter='\t'))
    for i,line in enumerate(events):
        n=min(i,len(steps)-1)
        y=steps[n]
        sample=frames[int(line.split()[2])]
        tick=(37820 if dry else 36570)+n*10
        rain=not dry and n>=3
        require(sample['zone']=='Overworld.15.7.0' and sample['rain']==str(rain),line)
        cover='firm' if not rain else 'soft' if n<=5 else 'open'
        pools=','.join(cover+('+' if row==y and cover!='open' else '')+'/60'
                       for row in range(3,7))
        wet=rain and n==7
        contains(line, f' {tick} 53,{y},Ground roots={pools} ',
                 ('coat=bog-mire/36 hp=39' if wet else 'coat=dry hp=40')+' drams=50 ')
    print(name, 'crossed both ways dry' if dry else 'soft at row 5, sank from the bank, wet on return')

root=Path(sys.argv[1])
if sys.argv[2:]==['--crest-only']:
    harvest('crest',9690)
    sys.exit(0)
if sys.argv[2:]==['--brine-only']:
    events=take('draw','flasks','flasks.tsv')
    log=(root/'flasks-player.log').read_text(errors='replace')
    levels=[s for s in log.splitlines() if s.startswith('[Drawdown] draw ')]
    require(len(levels)==len(events),'Drawdown count mismatch')
    fills=0
    entered=[]
    for step,entry in zip(events,levels):
        _,_,frame,key,feet,pool,stock,load,layer=entry.split()
        require(step.split()[2:4]==[frame,key],entry)
        require(feet+',Ground'==step.split()[5],entry)
        if key=='v':
            require(feet=='2,6',entry)
            fills+=1
        if key=='U':
            require(feet==pool,entry)
            entered.append(int(stock))
        require(pool=='2,5' and layer=='brine:2147483647',entry)
        require(int(stock)==max(0,90-12*fills) and int(stock)+int(load)==90,entry)
    require(fills==8 and entered==[6,0],'Expected both a wet visit and an exhausted bed after reload')
    saved,read=find(events,' [ '),find(events,' ] ')
    contains(saved,'9710 2,6,Ground')
    contains(find(events,' R '),'9720 3,6,Ground')
    require(saved.split(' [ ')[1]==read.split(' ] ')[1],'Flask save and load disagree')
    print('Drew 7 full flasks and a final 6 units. Visited at 6 and 0. Reload restored 90 carried and an empty bed with the brine film.')
    sys.exit(0)
if sys.argv[2:]==['--fell-only']:
    work('fell','fell.tsv')
    logs=take('fell','fell','fell.tsv')
    contains(logs[0],'4490 45,14,Ground')
    require(logs[0].endswith(',SalvagedTimber'),'Unexpected timber before chopping')
    contains(find(logs,' E '),'4500 45,14,Ground','SalvagedTimber*3')
    saved=find(logs,' [ ')
    read=find(logs,' ] ')
    contains(saved,'4510 44,14,Ground','SalvagedTimber*3')
    contains(find(logs,' R '),'4520 45,14,Ground')
    require(saved.split(' [ ')[1]==read.split(' ] ')[1],'Felled tree changed on reload')
    contains(logs[-1],'4520 45,14,Ground','SalvagedTimber*3')
    print('Took two timbers at (44,14), stood on the former foot, saved and reloaded there.')
    sys.exit(0)
if sys.argv[2:]==['--roots-only']:
    footing('rootway')
    footing('sinking')
    sys.exit(0)
peat()
if sys.argv[2:]==['--peat-only']:sys.exit(0)
work('work','work-actions.tsv')
sack=take('sack','work','work-actions.tsv')
contains(sack[0],'deck=Sack[Mushroom,SpeedTonic]')
find(sack,' G ','55,10,Upper','deck=Sack[]','Mushroom,SpeedTonic')
for x in range(48,65):find(sack,f' {x},8,Upper')
stave=take('stave','work','work-actions.tsv')
hits=[s for s in stave if ' E ' in s]
require(len(hits)==2,'Strike count mismatch')
contains(hits[0],'board=Grass,Duckboard(4)')
contains(hits[1],'board=Grass control=Grass,Duckboard(8)')
for row in (find(stave,' ] '),stave[-1]):
    contains(row,'4750 66,8,Ground','board=Grass control=Grass,Duckboard(8)','deck=Sack[]')
print('Took both items, ascended and descended, emptied the upper sack, broke the eastern board in two strikes and reloaded.')
old=take('reload','old','old.tsv')
contains(old[0],'board=Grass,Duckboard(8)','deck=Sack[Mushroom,SpeedTonic]')
contains(find(old,' ] '),'66,8,Ground','deck=Sack[] board=Grass control=Grass,Duckboard(8)','SalvagedTimber,Mushroom,SpeedTonic')
for x in range(48,65):find(old,f' {x},8,Upper')
contains(old[-1],'47,8,Ground')
for row in take('yard','old','old.tsv'):
    contains(row,'timber= axe= hp=','SalvagedTimber,Mushroom,SpeedTonic')
print('Loaded pre-overhaul copy. Board, deck and both upper pickups retained edits on the reverse route.')
work('retail','district.tsv')
paid=take('toll','retail','district.tsv')
contains(paid[0],'39,9,Ground','-paid=False','drams=50')
find(paid,' E ','-paid=True','drams=46')
contains(paid[-1],'41,9,Ground','-paid=False','drams=46')
free=take('bank','bypass','bypass.tsv')
for i,r in enumerate(free[1:-1]):
    x,y=(60,13+i) if i<9 else (68-i,21) if i<49 else (20,69-i)
    contains(r,f'{4310+10*(i+1)} {x},{y},Ground','-paid=False','drams=50')
print('Four drams for one crossing. South bank 58 dry steps without payment.')
kit=take('kit','retail','district.tsv')
contains(kit[0],'LeatherBoots,Buckler,KnotflaxCord*2','FilterHood,AcidworkerApron')
contains(kit[-1],'Locker(14)[]','KnotflaxCord*2')
salvage=take('salvage','retail','district.tsv')
contains(salvage[0],'salvage=StoneFloor,SoddenWorksSalvage')
contains(salvage[-1],'salvage=StoneFloor hp=','SalvagedTimber*5')
crop=take('harvest','retail','district.tsv')
contains(crop[-1],'crop=Grass hp=','SumpsievePad*2,SumpsieveSeed')
bench=take('bench','retail','district.tsv')
contains(bench[0],'-fixed=False','SalvagedTimber*5','drams=46')
find(bench,' E ','-fixed=True','SalvagedTimber*3','drams=46')
for r in (find(bench,' ] '),bench[-1]):
    contains(r,'34,7,Ground','-fixed=True','drams=44','KnotflaxCord,','SumpsievePad,SumpsieveSeed,SoddenFieldDressing')
print('Locker empty, four timbers salvaged, two pads harvested, two timbers spent on repair. Dressing and repair persisted.')
duel=take('duel','duel','duel.tsv')
find(duel,'51,8,Upper','frog=52,8,Upper,9')
find(duel,'51,8,Upper','frog=52,8,Upper,3')
find(duel,'51,8,Upper','frog=absent')
find(duel,'65,8,Ground')
require(int(re.search(r'hp=(\d+)',duel[-1]).group(1))<40,'No return damage')
print('Upper combat fixture took and dealt damage. Far landing reached.')
