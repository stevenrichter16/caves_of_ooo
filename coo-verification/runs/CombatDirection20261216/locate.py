from field import *
for z in sys.argv[1:]:
 data=read(r/z)
 print(z,[(c,b) for i,c,b in entities(data,None) if b in ('Player','FallenBeam','StrongBox','SpikeTrap','Hatchet','MarlbackScrabbler','MarlbackGleaner','Chest','FrostLichenPatch')])
