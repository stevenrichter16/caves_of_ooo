from pathlib import Path
from mist_show import gallery
d=Path(__file__).parent
def view(name,title,description,a,b,x=529,y=382,width=1058):
    return (name,title,description,x,y,width,d/(a+'.png'),d/(b+'.png'))
gallery([
 view('Sight','From the stairs','Same explored ground. The soft edge fades only the visible side, leaving the far bank hidden.','fog/shadow','below/shadow'),
 view('Shore','Opening up the chamber','Walk north and then west. All three brine tiles come into view. The warm ground still reads separately from the mist.','fog/void','below/void'),
 view('Trail','After walking back','The visited area is cool and muted. Only the near end of the pool is actually visible.','fog/voidAgain','below/voidAgain'),
 view('Chalk','One level below','The same fog sheet follows the stairs into limestone. The opening is narrow and the cache lies directly north.','continued/cave','below/cave'),
 view('KeptFog','Continue','Both frames use the new fog. A private save and a fresh launch preserve the last view of the pool and walls.','below/voidAgain','underAgain/reloaded')])
