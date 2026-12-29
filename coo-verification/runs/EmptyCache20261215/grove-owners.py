from basket import *
from collections import Counter
a=read(r/'grove-empty');x,y=a['cells'][a['pid']]
print(Counter(b for k,(i,b,body) in a['entries'].items() if k in a['cells']).most_common(88))
print(sorted((max(abs(xx-x),abs(yy-y)),b,xx,yy) for i,(xx,yy),b in entities(a,None) if b not in ['Grass','Tree','Player','Dirt','Flower','Plant','Road','Shrub','GrassFloor','TallGrass'])[:28])
