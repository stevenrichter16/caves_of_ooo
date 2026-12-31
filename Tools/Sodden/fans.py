"""Six turns of the same flooded stand. Native screen tests, then clusters."""
from ink import Path,np,png,proof,palette
from banks import stroke
import sys
# A fan. A pair of split spindles. A horizontal windbreak. A shed tuft.
# The shake of a seed head. The brush breaking down beside a working path.
edges=[
[(1,6),(3,10),(4,4),(9,1),(13,6),(15,14)],
[(0,17),(2,3),(4,8),(11,7),(12,12),(14,16)],
[(1,15),(5,6),(8,3),(11,7),(14,5),(15,11)],
[(0,13),(2,15),(3,9),(5,7),(9,11),(14,14)],
[(0,14),(2,10),(7,1),(8,7),(10,14),(13,10)],
[(0,13),(3,16),(6,8),(9,15),(14,11),(15,18)]]
def rush(j):
 a=np.zeros((24,16),int)
 anchor=[7,6,3,9,10,7][j]
 bottom=[21,19,22,21,22,17][j]
 def draw(x,y,u,v,c,w=1):
  stroke(a,x,y,u,v,c,w)
 def path(coords,c,w=1):
  for (x,y),(u,v) in zip(coords,coords[1:]):draw(x,y,u,v,c,w)
 for i,(x,y) in enumerate(edges[j]):
  root=anchor-2+i*4//5
  bent=j in (3,5) or (j==2 and i==3)
  ear= j==1 and i in (1,3) or j==4 and i==2 or j==2 and i==2
  if bent:
   kn=(root+(x-root)*3//5,y-3)
  else:
   kn=(root+(x-root)//4,(bottom+y)//2)
  ink=1 if i in (1,2) else 2
  if ear:
   h=y+(7 if j!=4 else 10)
   draw(root,bottom,x,h,1,2)
   draw(root,bottom-4,x,h,5)
   sign=-1 if j==1 and x<8 or j==4 else 1
   for n in range(h-y):
    r=x+sign*(n//3 if j==2 else 1 if 1<n<5 else 0)
    w=(3 if j==4 else 2) if 1<n<h-y-1 else 1
    draw(r-w//2-1,y+n,r+w//2,y+n,1)
    draw(r-w//2,y+n,r+w//2-1,y+n,6)
    if n%4!=0:draw(r-w//2,y+n,r-w//2,y+n,7 if n<4 else 5)
    if j==4 and n<5:draw(r+1,y+n,r+2+n%2,y+n-1,5 if n>2 else 7)
   continue
  path([(root-1,bottom),kn,(x,y)],ink,3 if not bent else 2)
  path([(root,bottom-3),kn,(x,y)],3 if i%3 else 4)
  if bent and j!=2:
   draw(*kn,x,y,5 if i%3 else 4)
 if j in (1,4):
  path([(anchor-1,bottom),(anchor+1,bottom-6),(anchor+6,bottom-9)],1,2)
  path([(anchor,bottom-1),(anchor+1,bottom-7),(anchor+6,bottom-9)],3)
 draw(anchor-3,bottom,anchor+3,bottom,1)
 draw(anchor-3,bottom-1,anchor,bottom-1,2)
 draw(anchor+1,bottom-2,anchor+3,bottom-3,3)
 return a
def show(folder):
 folder.mkdir(exist_ok=True)
 a=np.zeros((60,144),int)
 for k in range(6):
  a[2:26,4+24*k:20+24*k]=rush(k)
 for k,scene in enumerate((1,4,5)):
  for i in (0,1):
   u=4+24*k+72*i
   a[32:56,u:u+16]=rush(scene)
 t=palette('b8b991 101c1c 263928 4f6836 9da955 a37d4d 863d29 e4a957')
 b=t[a]
 b[:29]=palette('c4c1a0 102025')[(a[:29]!=0).astype(int)]
 b[29:,:72]=palette('938f84 192221 192221 4b5350 b2b7ad 4b5350 4b5350 b2b7ad')[a[29:,:72]]
 b[29:,72:]=palette('34442b 101c1c 263928 618045 b2b66c bd8950 863d29 f7c775')[a[29:,72:]]
 png(folder/'Turns-1x.png',b)
 proof(folder/'Turns.png',b,6)
if __name__=='__main__':show(Path(sys.argv[1]))
