import sys,pathlib,re
def methods():
 for p in pathlib.Path("Assets/Scripts").rglob("*.cs"):
  s=p.read_text()
  if 'OnRemove(' not in s or 'MessageLog' not in s:continue
  for m in re.finditer(r'override\s+void\s+(OnRemove|Remove)\(Entity \w+\)',s):
   w=s[m.end():];w=w.lstrip();start=len(s)-len(w)
   if w.startswith('=>'):end=w.find(';')+1
   else:
    depth=0;end=0
    for i,c in enumerate(w):
     if c=='{':depth+=1
     if c=='}':
      depth-=1
      if not depth:end=i+1;break
   z=w[:end]
   if 'MessageLog.' in z:yield p,start,start+end,z
if __name__=='__main__':
 for p,i,j,z in methods():
  if len(sys.argv)==1:print(p, 'direct',z.count('MessageLog.Add('),'observed',z.count('MessageLog.AddObserved('))
  elif sys.argv[1]=='all' or p.stem in sys.argv[1:]:print(p.stem,z[:1150])
