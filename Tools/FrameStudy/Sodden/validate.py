"""Validate the complete walk against same-state forced paints in another pass."""
from pathlib import Path
import argparse,re,sys
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'Beating'))
from timings import read_table,study,verify
parser=argparse.ArgumentParser()
parser.add_argument("folder",type=Path)
parser.add_argument("--table",type=Path,default=here/'timing.tsv')
parser.add_argument("--ordinary",action="store_true")
parser.add_argument("--grid",action="store_true",help="Require disclosed water on its own native grid at every comparison")
parser.add_argument("--open",action="store_true",help="Allow constant memory only if the whole map was visible at every step")
args=parser.parse_args()
folder=args.folder
table=read_table(args.table)
if args.ordinary==(folder/'design.txt').exists(): raise SystemExit('Unexpected fog mode')
if args.open and not args.ordinary: raise SystemExit("--open requires --ordinary")
study(folder,table,True,args.ordinary and not args.open)
log=(folder.parent/(folder.name+"-player.log")).read_text(errors='replace')
sight=re.findall(r'\[SightCount\] \[ComparePaint\] phase=([\w-]+)-walk step=(\d+) seen=(\d+) memory=(\d+) upper=(\d+)/(\d+)',log)
if args.open or sight:
    verify(folder,[(name,int(i)) for name,i,*_ in sight],
           [(name,i+1) for name,v in table.items() for i,_ in enumerate(v[-1])])
    for name in table:
        counts=[(int(v),int(m),int(u),int(n)) for q,_,v,m,u,n in sight if q==name]
        masks=set(re.findall(r'\[CompareHaze\] '+re.escape(name)+r'-walk \d+ bytes=\d+ image=(\w+)',log))
        whole=all(v==2000 and m==0 and u==n for v,m,u,n in counts)
        if (not args.ordinary and not whole) or (args.ordinary and len(masks)<2 and not whole):
            raise SystemExit(f"Unexpected sight on {name}")
        print(name,min(v for v,*_ in counts),max(m for _,m,*_ in counts),len(masks),"open" if whole else "occluded")
lines=[s for s in log.splitlines() if '[SoddenMarks]' in s]
marks=[]
flashes=0
for line in lines:
    m=re.fullmatch(r'\[SoddenMarks\] \[ComparePaint\] phase=([\w-]+)-walk step=(\d+) flash=(\d+) excess=0 windUpload=0 bankUpload=0 wind=0 bank=0',line.strip())
    if not m: raise SystemExit(f"Mismatch or malformed {line}")
    name,index,flash=m.groups()
    marks.append((name,int(index)))
    flashes+=int(flash)
verify(folder,marks,[(name,i+1) for name,v in table.items() for i,_ in enumerate(v[-1])])
print(f"{len(marks)} matching wind and bank masks, {flashes} replayed owner flashes.")

if args.grid or '[SoddenGrid]' in log:
    surfaces=[]
    received=0
    for line in log.splitlines():
        if '[SoddenGrid]' not in line: continue
        m=re.fullmatch(r'\[SoddenGrid\] \[ComparePaint\] phase=([\w-]+)-walk step=(\d+) liquid=(\d+) off=0',line.strip())
        if not m:raise SystemExit(f"Misaligned receivers or malformed record {line}")
        name,index,wet=m.groups()
        received+=int(wet)
        surfaces.append((name,int(index)))
    verify(folder,surfaces,marks)
    if received==0:raise SystemExit("No liquid tested")
    print(f"{received:,} disclosed water cells checked for displaced tiles.")
