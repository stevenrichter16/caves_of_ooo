from pathlib import Path
import shutil,sys,subprocess,time,json,os
r=Path(__file__).resolve().parent
target=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Ledger Traveler Compatibility/Saves'
repo=Path('/Users/steven/caves-of-ooo')
act=sys.argv[1]
def until(fn):
 for i in range(1200):
  if fn(): return
  time.sleep(.1)
 raise RuntimeError('timeout')
if act=='pick':
 dest=r/sys.argv[2]; words=sys.argv[3]; tail=sys.argv[4] if len(sys.argv)>4 else ''
 lines=(dest/'state.txt').read_text().splitlines()
 menu=next(line for line in lines if line.startswith('item menu '))
 pre,opts=menu.split(': ',1);selected=int(pre.split()[-1])
 rows=opts.split(' | ');hits=[i for i,row in enumerate(rows) if row.startswith(words)]
 assert len(hits)==1,(words,rows)
 delta=hits[0]-selected; commands=([f'rep {abs(delta)} {"Down" if delta>0 else "Up"}'] if delta else [])+['tap Enter','wait 0.25']
 if tail:commands.append(tail)
 subprocess.run([sys.executable,__file__,'keys',dest.name,';'.join(commands)],check=True)
elif act=='start':
 src=r/sys.argv[3]; dest=r/sys.argv[2]
 assert not dest.exists() and (src/'c6079358f8fc4e4d83fd8416612932e3'/'Quick.sav.gz').is_file()
 target.mkdir(parents=True,exist_ok=True)
 assert set(p.name for p in target.iterdir())<= {'c6079358f8fc4e4d83fd8416612932e3','.DS_Store'}
 shutil.copytree(src/'c6079358f8fc4e4d83fd8416612932e3',target/'c6079358f8fc4e4d83fd8416612932e3',dirs_exist_ok=True)
 subprocess.Popen(['bash',str(r/'run.sh'),dest.name],cwd=repo,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,start_new_session=True)
 until(lambda:(dest/'ready').exists())
 print((dest/'ready').read_text())
elif act=='keys':
 dest=r/sys.argv[2]
 cmd=sys.argv[3].split(';')
 n=len(list(dest.glob('done.*')))
 (dest/'cmd.tmp').write_text('\n'.join(cmd)+'\n')
 (dest/'cmd.tmp').rename(dest/'cmd.txt')
 until(lambda: len(list(dest.glob('done.*')))>n)
 st=(dest/'state.txt').read_text()
 with (dest/'played.txt').open('a') as file: file.write(sys.argv[3]+'\n'+st+'\n')
 lines=st.splitlines()
 for ln in lines:
  if ln.startswith(('input=','zone=','actor:','log:','item menu','UI','inventory pane','slots:','rows:','actions:')):print(ln[:2400])
elif act=='archive':
 dest=r/sys.argv[2]
 assert not dest.exists()
 shutil.copytree(target,dest)
 print(json.loads(next(dest.glob('*/Quick.json')).read_text())['Turn'])
