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

root=Path(sys.argv[1])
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
