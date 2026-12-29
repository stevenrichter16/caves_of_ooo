from field import *
def locateall(a,blueprints):
 e=a['entries'];raw=a['raw'];st=a['string'];get=a['int_at'];found=[]
 for k in set(re.findall(rb'Overworld\.[0-9]+\.[0-9]+\.[0-9]+',raw)):
  s=k.decode();token=st(s);start=raw.find(token*2)
  if start<0:continue
  pos=start+2*len(token)+28
  try:
   for x in range(80):
    for y in range(25):
     count=get(pos+3)
     if not 0<=count<=90:raise ValueError()
     for j in range(count):
      ident=get(pos+7+j*4)
      if ident in e and e[ident][1] in blueprints:found.append((s,x,y,e[ident][:2]))
     pos+=7+4*count
  except (ValueError,IndexError):pass
 return found
if __name__=='__main__':print(locateall(read(r/'oil-job'),['OreCache','PaleSaltVein','AlchemyStill']))
