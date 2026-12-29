from pathlib import Path
from mist_show import pair
d=Path(__file__).parent
for tag,frame,x,y,width in [('Hall','stairs',525,354,795),('Pocket','vein',463,352,494),('Crack','split',520,309,502),('Breach','breach',520,309,502),('Passage','gap',520,309,502)]:
 pair(tag,x,y,width,d/('ivoryBefore/'+frame+'.png'),d/('ivoryFinal/'+frame+'.png'))
