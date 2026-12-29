from rim import *
def checkpos(src,expected):
 a=read(r/src);player=a['cells'][a['pid']];m=a['metadata'];turn=m["Turn"]
 out=(m["ActiveZoneID"],turn,player,m["HPSummary"]);print(src,out,flush=True)
 if expected:assert out[1:3]==expected,(out,expected)
 return out
def verify(w,src,di,free,name,goal):
 origin=checkpos(src,None);start(w,src)
 try:
  lab=n.cm(w,di,'object');print(lab[:13],flush=True);assert name in lab[0]
  if name=='sinkhole lip':
   n.pick(w,lab,'examine');capture(w,'rim-examine')
  back(w)
  head,t=step(w,di);reason="You can't walk through the "+name+"."
  assert head[0]==t[0] and reason in t[1][-1],(head,t)
  head2,t2=step(w,di);assert head2==t2
  n.step(w,'tap F2;wait 0.29');capture(w,'stopped')
  lines=(r/w/'stopped.labels.txt').read_text().replace('\n',' ')
  print('recent',lines[-427:],flush=True);assert lines.count(reason)==1,lines[-450:];back(w)
  n.archive(w,w+'-stopped');assert checkpos(w+'-stopped',None)==origin
  step(w,free);n.archive(w,w+'-walk');checkpos(w+'-walk',goal)
 finally:n.step(w,'quit')
def reload(w,src):
 a=checkpos(src,None);start(w,src)
 try:
  before,after=step(w,'W')
  assert after[0]==before[0] and "You can't walk through the sinkhole lip." in after[1][-1]
  n.archive(w,w+'-blocked');assert checkpos(w+'-blocked',None)==a
  step(w,'D');n.archive(w,w+'-walk');checkpos(w+'-walk',(25977,(51,16)))
 finally:n.step(w,'quit')
if __name__=='__main__':
 verify('rim','grove-beside','W','D','sinkhole lip',(25977,(51,16)))
 verify('spire',cave,'A','W','stalagmite',(2770,(44,16)))
 reload('resume','rim-stopped')
