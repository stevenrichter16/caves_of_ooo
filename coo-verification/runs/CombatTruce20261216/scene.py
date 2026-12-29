from replay import *
src='../../checkpoints/FrostSpringTrap20261127/ArmedWater'
def readout(w,name,pic=False):
 n.step(w,'wait .3;truce-read'+(';scene '+name+';wait .22' if pic else ''))
 s=state(w);o=(r/w/'truce.txt').read_text().splitlines()[-1]
 (r/w/(name+'.txt')).write_text(s);(r/w/(name+'.obs')).write_text(o+'\n')
 print(s.splitlines()[0],o[:348],flush=True)
 return o
def direction(o,id):
 pts=[tuple(map(int,pt)) for pt in re.findall(r'@(\d+),(\d+)',o)]
 x,y=pts[0]
 x2,y2=next(tuple(map(int,re.search(r'@(\d+),(\d+)',q).groups())) for q in o.split('|')[2:] if id in q)
 return {(1,0):'D',(-1,0):'A',(0,1):'S',(0,-1):'W',(-1,-1):'Numpad7',(-1,1):'Numpad1',(1,-1):'Numpad9',(1,1):'Numpad3'}[x2-x,y2-y]
def openwork(w,mode='sworn',saved=None):
 start(w,saved or src)
 if saved==None:n.step(w,'truce-tent '+mode+';wait .9')
 o=readout(w,'arrived')
 if not saved:n.archive(w,w+'-start')
 a=n.chat(w,direction(o,'TentRightHost'),'host')
 print(a[-24:],flush=True)
 return a
if __name__=='__main__':
 openwork(*sys.argv[1:])
