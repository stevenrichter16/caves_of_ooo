from browse import *
def oil(w,old):
 start(w,'../WardOil20261214/at-still');pack(w)
 rows=inventory_rows(w);loc=next(i for i,s in enumerate(rows) if s.strip().startswith('lamp oil '))
 primary=next(v for v in rows[:loc][::-1] if not v.startswith(' '));print('all items shows oil under',primary,flush=True)
 assert primary==('Materials' if old else 'Reagents')
 for cat in ['Reagents','Materials']:
  choose_category(w,cat);rows=inventory_rows(w);found=[x for x in rows if x.strip().startswith('lamp oil ')]
  print(cat,found,flush=True);assert len(found)==(0 if old and cat=='Reagents' else 1)
  if found and not old:
   assert rows[0]==cat
   if cat=='Reagents':capture(w,'oil-filter')
  n.step(w,'tap Escape;wait 0.20')
 n.step(w,'quit')
if __name__=='__main__':oil('prior-oil',True)
