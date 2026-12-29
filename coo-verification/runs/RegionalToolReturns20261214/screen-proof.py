from gravel import *
from helpers import open_food
import json
def proof(which):
 a=read(r/which);f=a['field_ref'];ids=a['entries'];out={}
 for token,(ident,bp,body) in ids.items():
  if bp in ('HandSieve','SilverSand','CoarseGrit','SillBankGravel','LiquidFlask') and (f(body,'InInventory')==a['pid'] or a['cells'].get(token)==a['cells'].get(a['pid'])):
   out[ident]=[bp,'pack' if f(body,'InInventory')==a['pid'] else 'feet']
 return out
def screen(w,kind,opening):
 if opening:start(w,'packet');open_food(w,'bank gravel')
 n.cmd(r/'play.py','pick',w,kind);close(w);n.archive(w,w+'-paid');items=proof(w+'-paid');print(w,items,flush=True);n.step(w,'quit');return items
left=screen('screen-rented','screen size grades and leave',False)
both=screen('screen-both','screen and pack both',True)
for p in [left,both]:
 assert ['SilverSand','pack'] in p.values() and p.get('95219')==['HandSieve','pack'] and '97976' not in p,p
assert ['CoarseGrit','feet'] in left.values() and ['CoarseGrit','pack'] in both.values()
start('after-screen','screen-rented-paid');n.archive('after-screen','screen-continued');again=proof('screen-continued');assert again==left,(again,left)
n.step('after-screen','quit')
(r/'screen-proof.json').write_text(json.dumps({'left':left,'both':both,'continued':again},indent=2))
