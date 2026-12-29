exec(open('play-detour.py').read().split('if __name__')[0])
before=observe(origin)
def check(name,level,tick,coord,fired=0,count=0):
 zone,turn,life,cell,nests,geckos=observe(name)
 assert (zone,turn,life,cell)==(f'Overworld.2.7.{level}',tick,'40/40',coord)
 assert len(nests)==1 and nests[0][2]==fired
 assert len(geckos)==count
assert before==observe('bypass-depart')
check('../EmptyCache20261215/stairs-west-result',2,2700,(54,19),1,16)
check('west-stepped',2,2700,(54,19),1,16)
check('bypass-result',1,2850,(40,12))
check('pause-paused',2,2710,(53,18))
check('resume-reloaded',2,2710,(53,18))
check('resume-arrived',1,2850,(40,12))
check('upstairs-reloaded',1,2850,(40,12))
check('downstairs-returned',2,2860,(40,12))
