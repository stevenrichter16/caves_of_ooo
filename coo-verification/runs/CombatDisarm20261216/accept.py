from pathlib import Path
import hashlib,json,re
r=Path(__file__).resolve().parent
p=r.parent/'CombatPeace20261216'
def raw(run,key):return (r/run/(key+'.order')).read_text().strip()
def logs(run,key):return [l[5:] for l in (r/run/(key+'.txt')).read_text().splitlines() if l.startswith('log: ')]
for tag in ['rebolt','regas','refungus']:
 assert (r/tag/'match.txt').is_file(),tag
b=raw('arc','loaded');e=raw('arc','impact')
target=lambda s:int(re.search(r'12619=40,6/(\d+)',s)[1])
inc=logs('arc','impact');direct=[x for x in inc if 'Your Arc Bolt jolts' in x];shock=[x for x in inc if 'electric shock damage.' in x]
assert len(direct)==len(shock)==1,inc
amt=lambda l:int(re.search(r'\b(\d+) (?:electric shock )?damage',l)[1])
assert target(b)-target(e)==amt(direct[0])+amt(shock[0]),[b,e,inc]
assert inc.index(direct[0])<inc.index(shock[0]),inc
assert 'CombatPeace' in p.name
print('bolt',target(b),target(e),direct,shock)
for name,kind in [('gas','poison gas'),('fungus','fungal infection')]:
 line=logs(name,'second');a=raw(name,'condition');z=raw(name,'second')
 print(name,a[:52],z[:52], [x for x in line if kind+' damage.' in x])
 assert len([x for x in line if kind+' damage.' in x])==2,line
 assert any(kind+' damage.' in x for x in logs('re'+name,'next')),kind
v=json.loads((r/'rescue-final-save-compatibility.json').read_text())
a=json.loads((r/'production-before.json').read_text());base=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert len(a)==4 and all(hashlib.sha256((base/k).read_bytes()).hexdigest()==v for k,v in a.items())
print('production unchanged', v['tick'],v['hp'],v['drams'],len(v['inventory']))
