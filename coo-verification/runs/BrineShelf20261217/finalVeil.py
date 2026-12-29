from pathlib import Path
from mist_show import gallery
d=Path(__file__).parent
def view(name,title,description,a,b,x=529,y=382,width=1058):
    return (name,title,description,x,y,width,d/(a+'.png'),d/(b+'.png'))
gallery([
 view('Crate','An openable crate','Walk around the crate and face west. The action hint stays in the sidebar. Only the outline draws here.','grey/west','halo/west',497,377,256),
 view('Sight','From the stairs','Same explored ground. The soft edge fades only the visible side, leaving the far bank hidden.','rawBed/shadow','speed/shadow'),
 view('Shore','Opening up the chamber','Walk north and then west. All three brine tiles come into view. The warm ground still reads separately from the mist.','rawBed/void','speed/void'),
 view('Trail','After walking back','The visited area is cool and muted. Only the near end of the pool is actually visible.','rawBed/voidAgain','speed/voidAgain'),
 view('Underground','At the edge of the light','Same approach and turn. Combat rolls differed. The enemy outline is visible beside the brine pool.','continued/fight','mistCombat/fight',456,374,658),
 view('Chalk','One level below','The same fog sheet follows the stairs into limestone. The opening is narrow and the cache lies directly north.','rawBed/cave','speed/cave'),
 view('KeptFog','Continue','Both frames use the new fog. A private save and a fresh launch preserve the last view of the pool and walls.','speed/voidAgain','lastMist/closed')])
