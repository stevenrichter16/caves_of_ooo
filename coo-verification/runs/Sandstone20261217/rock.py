import sys,subprocess,pathlib
d=pathlib.Path(__file__).parent
name=sys.argv[1]
out=d/name
def keys(words):
    subprocess.run([sys.executable,str(d/'play.py'),'keys',name,words],check=True,stdout=subprocess.DEVNULL)
def hp(tag):
    return next((int(line.split('|')[5]) for line in (out/(tag+'.txt')).read_text().splitlines() if line.startswith('61,9|') and line.split('|')[2]=='SandstoneWall'),0)
assert hp('spawn')==30
records={}
for i in range(1,31):
    tag='hit'+str(i)
    keys(('' if i==1 else 'tap C;tap A;')+'tap Enter;wait .34;shot '+tag+';survey '+tag)
    h=hp(tag)
    band=0 if h==0 else 1 if h<=3 else 2 if h<=7 else 3 if h<=15 else 4 if h<=22 else 5
    if band not in records:
        records[band]=(tag,h)
        if band==3:
            keys('tap F5;wait 1;shot pausedWall;survey checkpoint')
            subprocess.run([sys.executable,str(d/'play.py'),'archive','splitWall'],check=True)
    if h==0:break
print(records,flush=True)
keys('tap A;wait .6;shot past;survey past;quit')
assert len(records)==6
