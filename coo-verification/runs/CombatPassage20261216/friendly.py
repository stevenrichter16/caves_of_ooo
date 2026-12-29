from journey import *
def examine_people(w,name):
 n.archive(w,name)
 a=read(r/name)
 pos=a['cells'][a['pid']]
 print('player at',pos,[(c,b,i) for i,c,b in entities(a,None) if max(abs(c[0]-pos[0]),abs(c[1]-pos[1]))<=5 and b not in ('Grass','FieldGrass','Tree','Bush','Rubble','Corpse','GrassFloor','Dirt','Reeds','GoldCoin')][:24],flush=True)
 print([l[:622] for l in state(w).splitlines() if l.startswith(('see:','log:'))][-6:],flush=True)
if __name__=='__main__':
 w='next-block'
 start(w,'first-walk')
 checkpoint(w,'rep 5 S;wait .41','glade')
 examine_people(w,'next-before')
