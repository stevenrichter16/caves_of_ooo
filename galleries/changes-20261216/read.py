from pathlib import Path
import json,re,sys
docs=json.loads(Path(__file__).with_name('index.json').read_text())
plan=Path("Docs/PLAYER-ACTION-AUDIT-PLAN.md").read_text()
sections=re.split('^## ',plan,flags=re.M)
for row in docs[int(sys.argv[1])-1:int(sys.argv[2])]:
 f=Path(row['docs'][0]); body=f.read_text(); sec=next((b for b in sections if f.parent.name in b and len(b)<2400),'')
 if sys.argv[3]=='p': print(row['id'],re.sub(r'\[[^]]*\]\([^)]*\)|\*\*','',sec).strip()[:590] or body[:405])
 elif sys.argv[3]=='i':
  links=re.findall(r'\[([^\]]*)\]\(([^()]*?\.png)\)',body)
  print(row['id'],str([a for a,b in links])[:185] if links else 'NO',len(body))
 elif sys.argv[3]=='r':
  print(row['id'],body[:int(sys.argv[4])])
