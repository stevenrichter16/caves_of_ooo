from account import *
def farm(w,src,give=False,home=False):
 start(w,src)
 a=read(r/src);fs=entities(a,'Farmer');pos=a['cells'][a['pid']];fs.sort(key=lambda row:max(abs(row[1][0]-pos[0]),abs(row[1][1]-pos[1])))
 print('farmers',fs,flush=True)
 ident=fs[0][0];rows=known(w,ident,'farmer');print('farmer',rows,flush=True)
 if give:
  rows=chooseLine(w,rows,'seed account','accept-notice');print('handed',rows,flush=True);capture(w,'farmer-answers');close(w);n.archive(w,'farmer-received');receipt('farmer-received')
 else:close(w)
 if home:
  travel(w,0,4);report(w);n.archive(w,'letter-reported');receipt('letter-reported')
 else:
  shop=merchant(w,'52799');print('shop',shop[:95],flush=True);capture(w,'armorer-shelf');close(w);n.archive(w,w+'-compared');receipt(w+'-compared')
 n.step(w,'quit')
if __name__=='__main__':farm('paid-farmer','paid-sill')
