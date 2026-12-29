from pathlib import Path
d=Path(__file__).resolve().parent
def scene(name,title,description,x,y,w,frame,first='supply',second='final'):
 return (name,title,description,x,y,w,d/first/(frame+'.png'),d/second/(frame+'.png'))
duel=list(scene('Combat','On the bank','The marlback gleaner follows as the traveler steps back onto the bank. Same positions, one extra turn in the second fight. Damage rolls differ.',482,365,415,'fight'))
duel[-1]=d/'crust/close.png'
rows=[
 scene('Bank','At the pool','Three brine cells meet under the marsh. A sharp back wall and broken salt rim frame the water.',430,380,384,'here'),
 scene(None,'At normal zoom','The near bank comes into sight first. The edges stop at the edge of sight.',457,362,518,'normal','control','returnTrip'),
 scene(None,'A full flask','The four measures came from the eastern cell. A dark band of wet rock is now exposed along the back.',430,380,337,'filled'),
 scene('Wading','Walking through brine','The traveler steps into the middle. The quartz and the water are still visible on the right.',513,380,386,'underfoot'),
 tuple(duel),
 scene(None,'Back from the limestone','A trip down the stairs and back. Skimming brine crust did not lower the waterline.',472,384,485,'returned','control','coast')]
rows.insert(2,('Draw','Drawing brine','Both frames use the new art. Look for the newly exposed face behind the water at the right.',430,380,343,d/'final/here.png',d/'final/filled.png'))
rows.append(scene('Memory','Back in the fog','Only the near end is still visible. The gaps in the explored ground on the left no longer turn black. Both frames use the new pool art.',331,254,494,'shadow','continued','fog'))
rows.append(('Kept','Saving the draw','The same waterline and cracked glow-quartz after Continue. The tonic flask still holds 4/4 brine.',430,380,364,d/'final/lit.png',d/'reload/kept.png'))
