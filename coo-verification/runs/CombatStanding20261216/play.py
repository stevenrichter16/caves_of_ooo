from pathlib import Path
import shutil,sys,subprocess,time,json,os
r=Path(__file__).resolve().parent
target=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Wellmeet Keeper Field/Saves'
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
 def idle():
  return not any('/Contents/MacOS/Wellmeet Keeper Field' in line and ' -batchmode ' in line and '.app/Contents/' in line and ' -c ' not in line for line in subprocess.check_output(['ps','-axo','command='],text=True).splitlines())
 until(idle)
 src=r/sys.argv[3]; dest=r/sys.argv[2]
 slots=[v.parent.name for v in src.glob('*/Quick.sav.gz')]
 assert not dest.exists() and len(slots)==1
 slot_id=slots[0]
 private_slots={'b343f331bf5d40a189c86e4aaba9aa47','695fef41bc834d999e7a4958fff9038e','16fab95ea7924138b5983ebd6ecb1e60','9ba2c3d179134acc9f898addede41f94','c864550dcaa84202befdb13ec862055d','d3c56928ecec4cd0a4532b3402867974','d7b0103b7d1e435eb34962bece31b0bb','c6079358f8fc4e4d83fd8416612932e3','50e670c30b6d48feb82756df64bd1cbc'}
 assert slot_id in private_slots
 target.mkdir(parents=True,exist_ok=True)
 assert set(p.name for p in target.iterdir())<= private_slots | {'.DS_Store'}
 for other in private_slots-{slot_id}:
  if (target/other).is_dir():shutil.move(target/other,r/('private-before-'+dest.name+'-'+other))
 shutil.copytree(src/slot_id,target/slot_id,dirs_exist_ok=True)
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
