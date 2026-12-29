from walkroom import *
def again(w,src,old,direction,label):
 start(w,src);do(w,'wait .1');record(w,'arrival')
 assert canonical(w)==canonical(old)
 seeLine(w,direction,'check',label,True)
 n.step(w,'quit')
if __name__=='__main__':
 again('again','saved-gap','gap','W',gapline)
 again('intact','roundtrip-rock','rock','S',enclosed)
