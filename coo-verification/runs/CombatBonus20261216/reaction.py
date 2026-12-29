from proofs import *
src='../DrenchDirection20261215/southeast-kept'
def branch(s):
 w,*a=s.split(':')
 origin=src
 if a and a[0].startswith('@'):origin=a.pop(0)[1:]
 with session(w,origin) as j:
  cmd='reply '+' '.join(a) if origin==src else 'reply-read'
  before=act(j,cmd+';wait .22','before')
  print((r/j/'reply.txt').read_text().strip(),flush=True)
  if origin=='earned-save':
   assert frame((r/'old-shop'/'verified.txt').read_text())==frame(before)
   assert (r/j/'reply.txt').read_text().splitlines()[0]==(r/'old-shop'/'reply.txt').read_text().splitlines()[0]
  elif origin!=src:
   assert frame((r/origin[:-5]/'result.txt').read_text())==frame(before)
   prev=(r/origin[:-5]/'reply.txt').read_text().splitlines()[-1]
   assert prev==(r/j/'reply.txt').read_text().splitlines()[0],(j,prev,(r/j/'reply.txt').read_text())
   n.archive(j,j+'-saved')
   assert compare(origin)==compare(j+'-saved')
   print('reloaded',origin,flush=True)
   return
  out=act(j,'tap Period;wait .96;reply-read','result',True)
  print((r/j/'reply.txt').read_text().splitlines()[-1],flush=True)
  print(*[l for l in out.splitlines() if l.startswith('log:')][-12:],sep='\n',flush=True)
  if not w.startswith('old') and 'hp=0 ' not in place(out):n.archive(j,j+'-save')
if __name__=='__main__':branch(sys.argv[1])
