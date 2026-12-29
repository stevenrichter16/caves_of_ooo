from room import *
import xml.etree.ElementTree as E
T=E.parse(r/'release2.xml').getroot()
print('Focused',T.get('total'),T.get('passed'),T.get('failed'),T.get('skipped'))
assert T.get('total')==T.get('passed')
print('HousingRoom cases',sum('HousingRoom' in x.attrib['name'] for x in T.iter('test-case')))
def stateAt(w,t):
 return next(x for x in (r/w/'pantry.txt').read_text().splitlines() if x.startswith(str(t)+' '))
def positions(s):
 return sorted(re.findall(r'panel=(\d+@\d+,\d+) standing=True solid=True movement=True state=Installed',s))
def summaryLine(label,s):
 print(label,s.split(' pack=')[0],str(len(positions(s)))+' standing',s.count('TimberWallPanelx1'),'spare',' '.join(re.findall(r'(?:door|rock|closed|bench|box|holds|at)=\S+|\d+-SteamCondenserx1',s)))
for back,closed,door,nid in [('rock',4630,17624,17625),('wood',4720,17619,17620)]:
 w=back+'back'
 yard=stateAt(back,4390)
 assert 'pos=45,13' in yard and yard.count('TimberWallPanelx1')==15
 base=held(back)
 assert int(base.split()[0])==closed and ('door=%d@45,11 closed=True'%door) in base and 'bench=17600@45,14' in base
 assert len(positions(base))==(10 if back=='rock' else 15)
 assert sorted(re.split(' (?=panel=|bench=|door=|rock=)',base))==sorted(re.split(' (?=panel=|bench=|door=|rock=)',stateAt(w,closed)))
 print(back, (closed-4390)//10,'turns from center to closed room with bench, matched Continue')
 summaryLine('After first load',stateAt(w,closed))
 a=stateAt(w,closed+40);assert 'pos=45,10' in a and 'closed=False' in a
 summaryLine('Out',a)
 b=stateAt(w,closed+80);c=stateAt(w,closed+90)
 assert 'pos=45,13' in b and 'box=17597 at=44,13' in b and '17601-IronSpikeComponentx1,15341-FireClayx1,17602-FireClayx1' in b
 assert 'IronSpike' not in c and '15341-FireClay' not in c and '17602-FireClayx1' in c and ('%d-SteamCondenserx1 box='%nid) in c
 assert 'holds=17598-LakePerchx2,9873-LiquidFlaskx1,17602-FireClayx1' in c
 summaryLine('Back with box',b);summaryLine('Made',c)
 assert canonical('completed'+back)==canonical(w) and positions(held(w))==positions(base)
 summaryLine('Next load',held('completed'+back))
for t in (4850,4860,4870,4890,4970,4980,4990):
 s=stateAt('woodback',t);print('Corner',s.split(' pack=')[0],len(positions(s)),'panels',re.search('closed=\\w+',s)[0],re.findall(r'panel=(\d+@4[34],11) .*?serial=(\d+)',s) if False else [(p.split()[0],p.split()[5]) for p in s.split(' panel=')[1:] if p.startswith(('17612@','17613@'))])
for w in ('doorfirst','benchfirst'):
 s=stateAt(w,4470)
 assert s.startswith('4470 pos=45,14 ') and 'door=17624@45,13 closed=True' in s and 'bench=17600@45,14' in s
 summaryLine(w+' closed',s)
 s=stateAt(w,4500)
 assert s.startswith('4500 pos=45,12 ') and 'door=17624@45,13 closed=False' in s and 'bench=17600@45,14' in s
 summaryLine(w+' out',s)
