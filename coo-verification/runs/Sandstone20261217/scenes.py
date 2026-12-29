from pathlib import Path
d=Path(__file__).resolve().parent
old=d/'control'
new=d/(d/'chosen').read_text().strip()
def scene(slug,caption,note,x,y,w,name):
    return (slug,caption,note,x,y,w,old/(name+'.png'),new/(name+'.png'))
rows=[
 scene('Arrival','Below the landing','Standing one step north of the ladder. The same traveler has come down from the flooded wood. A broken line of sediment marks the natural rock. The squared wall to the south can also be broken.',552,360,940,'look'),
 scene('Ladder','Find the way back','The ladder has a dark opening between the rungs and a green lip where it meets the bank above. Rubble is low and passable. The pale stone spire to the east is solid.',579,375,530,'look'),
 scene('LastBlow','One hit left','After 39 strikes the eastern wall still blocks the traveler. The wall is now in the last of five visible damage stages. The walls in the dark keep their remembered shapes.',586,380,254,'finalBlow'),
 scene('Opening','Through the gap','The eastern block collapsed into loose stone. I walked onto the rubble. A chest and a vein came into view through the gap.',630,415,392,'through'),
 scene('Vault','The chamber','I broke a second wall, moved south, then southeast. The brass clasp belongs to a chest. The two green clusters are separate harvests.',580,361,415,'quartz'),
 scene('Harvest','One seam left','I harvested the deposit immediately east for two pieces of glow-quartz. The other one is still available. Ordinary floor shows where the first seam was.',580,361,415,'mined')
]
