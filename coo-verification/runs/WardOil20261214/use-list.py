from recipeview import *
w='recipe-list';n.step(w,'rep 4 Down;tap Enter;wait .24');rows=n.snap(w,'open-alchemy');print('expanded',rows[13:45],flush=True)
for j in range(50):
 rows=n.snap(w,'selected')
 if 'SELECTED RECIPE' in rows:
  k=rows.index('SELECTED RECIPE')
  if rows[k+1].lower()=='ward oil':
   print('ward row',rows[k:],flush=True);capture(w,'ward-oil-recipe');n.step(w,'tap Enter;wait .45');print('after enter',n.snap(w,'after-recipe')[-18:],flush=True);close(w);n.archive(w,'made-from-recipe-list');p=carried('made-from-recipe-list');print('got',p,flush=True);assert sum(it[1] for it in p.values() if it[0]=='WardOil')==2;n.step(w,'quit');break
 n.step(w,'tap Down')
else:raise RuntimeError('recipe row not reached')
