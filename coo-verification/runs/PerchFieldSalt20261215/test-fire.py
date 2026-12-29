from seedbaseline import *
import sys
prev='../RestTiming20261215/'
def snapshot(src):
 a=read(r/src);p=a['pid'];c=a['cells'];f=a['field_ref'];q=c[p]
 return (checkpoint(src),sorted((i,bp,f(b,'StackCount')) for k,(i,bp,b) in a['entries'].items() if c.get(k)==q or (bp=='CandyCarrotSeed' and f(b,'InInventory')==p)))
def fire(w,rows):
 assert 'campfire underfoot' in rows and rows.count('campfire underfoot')==1,rows
 n.pick(w,rows,'campfire underfoot')
 sub=n.snap(w,'fire');print('fire',sub[:31],flush=True)
 assert 'campfire underfoot' not in sub and any(t.startswith('rest') for t in sub)
 return sub
def branch(w,src,do):
 start(w,src)
 try:
  base=snapshot(src);print(base,flush=True)
  rows=look(w,'Period','covered')
  if do=='bare':
   assert 'campfire underfoot' not in rows and 'rest (about 1 hour)' in rows
  elif do=='bed':
   assert 'bedroll underfoot' in rows and 'campfire underfoot' not in rows
  else:
   if do in ('rest','later'):assert 'read' in rows and 'take' in rows
   if do=='crop':assert 'gladroot crop' in ' '.join(rows)
   assert '<< everything here' in rows
   sub=fire(w,rows)
   game(w);n.archive(w,w+'-cancel')
   assert snapshot(w+'-cancel')==base
   rows=look(w,'Period','compare');n.pick(w,rows,'everything here')
   opts=n.snap(w,'picker');print('picker',opts)
   n.pick(w,opts,'campfire')
   alt=n.snap(w,'full-list-fire');assert alt==sub,(alt,sub)
   if do=='rest':
    game(w);sub=fire(w,look(w,'Period','direct'))
    n.pick(w,sub,'rest (');watch(w);game(w);n.archive(w,w+'-woke')
    now=snapshot(w+'-woke');print(now);assert now[0][0]==base[0][0]+60 and now[1]==base[1]
   if do=='later':
    game(w);rows=look(w,'Period','on-return');n.pick(w,rows,'take');watch(w);game(w);n.archive(w,w+'-taken');inspect(w+'-taken')
    rows=look(w,'Period','bare-again');assert 'campfire underfoot' not in rows and 'rest (about 1 hour)' in rows
 finally:n.step(w,'quit')
def winter(w):
 start(w,edge)
 try:
  rows=look(w,'D','unlit');assert 'campfire underfoot' not in rows;game(w)
  n.step(w,'tap D;wait 0.32');watch(w);n.archive(w,w+'-walked')
  assert checkpoint(w+'-walked')[2]==(16,15)
  pack(w);select(w,'watering grimoire');choose(w,'drop');n.step(w,'tap Enter;wait 0.4');game(w)
  n.archive(w,w+'-dropped');inspect(w+'-dropped')
  rows=look(w,'Period','book');sub=fire(w,rows);assert any('fuel fire' in l for l in sub)
  n.pick(w,sub,'fuel fire');print('fuels',n.snap(w,'fuels'));game(w)
  n.archive(w,w+'-back')
  assert snapshot(w+'-back')==snapshot(w+'-dropped')
 finally:n.step(w,'quit')
if __name__=='__main__':
 for label in sys.argv[1:]:
  if label=='cold':winter(label);continue
  src={'rest':prev+'loose-at-fire','later':'rest-woke','crop':prev+'seed-fire-after','bed':prev+'seed-blanket-after','bare':prev+'overfire-spot'}[label]
  branch(label,src,label)
