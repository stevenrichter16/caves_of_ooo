from sill import *
def waittalk(w,tag):
 rows=n.snap(w,tag)
 if any('Finish text' in t for t in rows):n.step(w,'tap Enter;wait 0.22')
 return n.snap(w,tag+'-full')
def chooseLine(w,rows,txt,tag):
 n.pick(w,rows,txt);return waittalk(w,tag)
def finish():
 w='sill-old';rows=waittalk(w,'old-quote');print('old',rows,flush=True);capture(w,'wrong-cave-lead')
 rows=chooseLine(w,rows,"take the recipe",'old-paper');close(w);n.archive(w,'after-elder')
 rows=merchant(w,'52895');buy(w,'ward oil','sill-oil');n.archive(w,'bought-oil');n.step(w,'quit')
if __name__=='__main__':finish()
