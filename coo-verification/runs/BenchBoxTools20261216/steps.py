from replay import *
def play(w,steps):
 for i in steps:
  if i.startswith('start='):start(w,i[6:]);continue
  if i.startswith('save='):n.archive(w,i[5:]);continue
  if i=='quit':n.step(w,i);break
  if i.startswith('look='):
   k,title=i[5:].split(',')
   rows=n.cm(w,k,title)
  elif i.startswith('select='):
   tag,term,title=i[7:].split(',')
   rows=(r/w/(tag+'.labels.txt')).read_text().splitlines()
   n.pick(w,rows,term);rows=n.snap(w,title)
  else:
   title,keys=i.split('=',1)
   n.step(w,keys+';wait .3;pantry')
   rows=n.snap(w,title)
  print(title,state(w).splitlines()[0], ' '.join(rows)[:880],flush=True)
  (r/w/(title+'.txt')).write_text(state(w))
if __name__=='__main__':play(sys.argv[1],sys.argv[2:])
