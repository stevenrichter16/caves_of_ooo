from field import *
for z in sys.argv[1:]:
 a=read(r/z)
 print(z, [(c,b) for i,c,b in entities(a,None) if c and abs(c[0]-40)<3 and c[1]>=12 and b not in ('Grass','Dirt','Floor','FieldGrass','QuietMeadow','QuietGrass','SpreadGround','BareGround','GrassFloor','Road','RoadTile','Earth','GladeGrass')][:22])
