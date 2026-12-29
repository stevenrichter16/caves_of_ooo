import pathlib,re,subprocess,sys,os
k=pathlib.Path(sys.argv[1]); name=sys.argv[2]; limit=int(sys.argv[3]) if len(sys.argv)>3 else 15
env={**os.environ,'COO_KEYS':str(k)}
dirs={(0,1):'Down',(0,-1):'Up',(-1,0):'Left',(1,0):'Right',(-1,-1):'Numpad7',(1,-1):'Numpad9',(-1,1):'Numpad1',(1,1):'Numpad3',(0,0):'Period'}
sg=lambda x: (x>0)-(x<0)
for n in range(limit+1):
 s=(k/'state.txt').read_text(); origin=re.search(r'at=(\d+),(\d+)',s); loc=re.search(re.escape(name)+r' (\d+),(\d+)',s)
 if not origin or not loc or not s.startswith("input=Normal"): print(s[:250]);break
 x,y=map(int,origin.groups());a,b=map(int,loc.groups()); dx,dy=a-x,b-y
 if max(abs(dx),abs(dy))<=1:
  print(f'Approached {name} at {a},{b} from {x},{y}.'); subprocess.run(['Tools/PlayHarness/keys.sh','tap c; tap '+dirs[sg(dx),sg(dy)]+'; wait 0.15; shot encounter'],env=env,stdout=subprocess.DEVNULL);break
 subprocess.run(['Tools/PlayHarness/keys.sh','tap '+dirs[sg(dx),sg(dy)]],env=env,stdout=subprocess.DEVNULL)
else: print('Still walking')
