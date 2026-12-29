import sys,struct
args=list(sys.argv)
from replay import *
src='../WaterFromPack20261214/grove-walk-beside'
def back(w):
 for i in range(4):
  if state(w).startswith('input=Normal'):return
  n.step(w,'tap Escape;wait 0.17')
 assert state(w).startswith('input=Normal'),state(w)[:160]
def snap(w,name):
 rows=n.snap(w,name)
 print(name,'|'.join(rows)[:460],flush=True);return rows
def desc(w,dr,name):
 rows=n.cm(w,dr,name+'-menu');print(name,rows[:16],flush=True)
 n.pick(w,rows,'examine');snap(w,name)
 back(w)
def peek(w,dr,name):
 rows=n.cm(w,dr,name+'-open');print(name,rows[:17],flush=True)
 n.pick(w,rows,'open');return snap(w,name)
def check(name):
 a=read(r/name);p=a['pid'];f=a['field_ref'];out=[]
 for k,(ident,b,body) in a['entries'].items():
  if ident not in ['83335','83365']: continue
  i=body.index(a['string']('Contents'))+len(a['string']('Contents'));num=struct.unpack_from('<i',body,i)[0]
  out.append((ident,a['cells'].get(k),[a['entries'][ii][0:2] for ii in struct.unpack_from('<'+'i'*num,body,i+4)]))
 print(name,a['metadata']['Turn'],a['cells'][p],out,flush=True)
def base(w):
 start(w,src)
 try:
  check(src);n.walk(w,src,55,22,w+'-near');check(w+'-near')
  desc(w,'A','before');peek(w,'A','opened');back(w);desc(w,'A','closed')
  peek(w,'A','again');n.step(w,'tap Tab;wait 0.27');print(state(w)[:290],flush=True)
  back(w);n.archive(w,w+'-empty');check(w+'-empty');desc(w,'A','after')
 finally:n.step(w,'quit')
def revisit(w,s):
 start(w,s)
 try:
  desc(w,'A','returned');peek(w,'A','reopened');back(w);n.archive(w,w+'-after');check(w+'-after')
 finally:n.step(w,'quit')
if __name__=='__main__':
 if args[1]=='base':base(args[2])
 else:revisit(args[2],args[3])
