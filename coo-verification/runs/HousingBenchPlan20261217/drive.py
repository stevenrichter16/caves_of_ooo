from pathlib import Path
import subprocess,sys,re
r=Path(__file__).resolve().parent
def cmd(*v):return subprocess.check_output([sys.executable,*map(str,v)],text=True)
def step(who,keys):return cmd(r/'play.py','keys',who,keys)
def snap(who,id):step(who,'labels '+id);return (r/who/(id+'.labels.txt')).read_text().splitlines()
def key(row,want):
 for i,l in enumerate(row):
  if want.lower() in l.lower() and i and re.fullmatch('[a-z]',row[i-1]):return row[i-1].upper()
 raise RuntimeError((want,row))
def archive(who,name):
 step(who,'tap F5;wait 0.4')
 cmd(r/'play.py','archive',name)
def walk(who,src,x,y,name):
 moves=cmd(r/'walk.py',r/src,str(x),str(y)).strip()
 if moves: step(who,moves)
 archive(who,name)
 raw=(r/who/'state.txt').read_text();assert f'at={x},{y} ' in raw,raw[:180]
def chat(who,d,id):
 step(who,'tap C;tap '+d+';wait 0.3')
 items=snap(who,id+'-contact')
 step(who,'tap '+key(items,'chat')+';wait 2.45')
 return dialog(who,id)
def dialog(who,id):
 rows=snap(who,id)
 if any('Finish text' in l for l in rows):
  step(who,'tap Enter;wait 0.35');rows=snap(who,id+'-read')
 return rows
def choose(who,rows,term,nextid):
 step(who,'tap '+key(rows,term)+';wait 0.4')
 return dialog(who,nextid)
if __name__=='__main__':
 who='harvest'
 walk(who,'sill-entry',15,5,'clay-shop')
 rows=chat(who,'Numpad7','merchant')
 rows=choose(who,rows,'Trade','wares')
 print('\n'.join(rows[:95]))

def approach(who,src,x,y,id):
 opts=[]
 for dx,dy,d in [(1,0,'A'),(-1,0,'D'),(0,1,'W'),(0,-1,'S'),(1,1,'Numpad7'),(-1,-1,'Numpad3'),(-1,1,'Numpad9'),(1,-1,'Numpad1')]:
  result=subprocess.run([sys.executable,str(r/'walk.py'),str(r/src),str(x+dx),str(y+dy)],capture_output=True,text=True)
  if result.returncode or 'No path' in result.stderr:continue
  moves=result.stdout.strip();length=sum(map(int,re.findall(r'rep (\d+) ',moves)));opts.append((length,x+dx,y+dy,d))
 assert opts,(src,x,y)
 length,xx,yy,d=min(opts);print('walk',length,xx,yy,d,flush=True);walk(who,src,xx,yy,id)
 return d

def follow(who,target,label):
    current=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Wellmeet Keeper Field/Saves'
    dirs={(1,0):'D',(-1,0):'A',(0,1):'S',(0,-1):'W',(-1,-1):'Numpad7',(1,-1):'Numpad9',(-1,1):'Numpad1',(1,1):'Numpad3'}
    for i in range(65):
        state=step(who,'tap F5;wait 0.32')
        assert 'input=Normal\n' in state,state[:300]
        rows=cmd(r/'people.py',current).splitlines()
        orig=next(l for l in state.splitlines() if l.startswith('zone='))
        X,Y=map(int,re.search(r'at=(\d+),(\d+)',orig).groups())
        line=next(l for l in rows if re.match(r'\w+ '+target+r' \(',l))
        x,y=map(int,re.search(r'\((\d+), (\d+)\)',line).groups())
        if max(abs(x-X),abs(y-Y))<=1:
            cmd(r/'play.py','archive',label)
            return dirs.get((x-X,y-Y),'Numpad5')
        opts=[]
        for dx,dy in dirs:
            end=(x+dx,y+dy)
            res=subprocess.run([sys.executable,str(r/'walk.py'),str(current),*map(str,end)],text=True,capture_output=True)
            if res.returncode or 'No path' in res.stderr:continue
            seq=[k for n,k in re.findall(r'rep (\d+) (\w+)',res.stdout) for _ in range(int(n))]
            if seq:opts.append((len(seq),seq))
        assert opts,(line,orig)
        n,seq=min(opts)
        step(who,';'.join('tap '+k for k in seq[:min(6,max(1,n//2))]))
    raise RuntimeError('Could not catch up with '+target)
