from basket import *
a=read(r.parent/'NestReturn20261215/bank-around-past')
for i,(x,y),b in entities(a,None):
 if b in ['Player','PricklebrowNest','StairsUp','StairsDown','RopeAnchor','CaveStairsDown'] or 'Stairs' in b or 'Snake' in b or 'Gecko' in b or 'Frog' in b: print(b,i,x,y)
for y in range(15,24):
 print(y,''.join('M' if 'MirePool' in s else 'N' if 'PricklebrowNest' in s else '@' if 'Player' in s else '#' if any(b in ['SandstoneWall','Rock','Stalagmite','Wall','Rubble'] for b in s) else '.' for s in [[b for i,c,b in entities(a,None) if c==(x,y)] for x in range(46,63)]))
