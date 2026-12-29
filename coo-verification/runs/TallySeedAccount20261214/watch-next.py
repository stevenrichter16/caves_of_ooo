from lamps import *
def readtalk(w,tag):
 n.step(w,'wait 1.0')
 return n.snap(w,tag)
def instruct():
 w='teach-the-watch';start(w,'met-scribe');rows=known(w,'52928','teacher')
 rows=readtalk(w,'current')
 if any('teach you' in x for x in rows):
  n.pick(w,rows,'teach you');rows=readtalk(w,'lesson')
 assert 'reforge' not in ' '.join(rows).lower()
 print('lesson',rows,flush=True)
 n.pick(w,rows,'this copy');rows=readtalk(w,'learned');print('learned',rows,flush=True)
 close(w);n.archive(w,'trained-warden');n.step(w,'quit')
 before=holdings('met-scribe');after=holdings('trained-warden');print('before and after',before,after,flush=True)
 assert before.pop('53069')[0]=='GrimoireCopy' and before==after
w='repaired-watch';rows=readtalk(w,'actual-answer');print(rows,flush=True);assert 'grimoire copy to keep' in ' '.join(rows).lower()
capture(w,'advice');close(w);n.step(w,'quit')
instruct()
inspect('visible-trained','trained-warden','52884','warden knows how to maintain')
unbound()
