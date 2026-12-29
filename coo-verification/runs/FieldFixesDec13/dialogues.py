import json,re
from pathlib import Path
def form(x):return json.dumps(x,ensure_ascii=False,separators=(', ',': '))
# Index exact JSON token spans so untouched dialogue keeps its original formatting.
class Document:
 def __init__(self,file):
  self.p=Path('Assets/Resources/Content/Conversations/'+file+'.json')
  self.s=self.p.read_text(); self.d=json.loads(self.s); self.sp={};self.mods=[]
  self.parse((),0);self.lookup={}
  for i,c in enumerate(self.d['Conversations']):
   for j,n in enumerate(c['Nodes']):
    self.lookup[c['ID'],n['ID']]=('Conversations',i,'Nodes',j)
 def ws(self,i):return re.compile(r'\s*').match(self.s,i).end()
 def parse(self,k,i):
  i=self.ws(i); start=i; ch=self.s[i]
  if ch in '[{':
   i=self.ws(i+1);n=0
   while self.s[i] not in '}]':
    name=n
    if ch=='{':
     name,i=json.JSONDecoder().raw_decode(self.s,i); i=self.ws(i)+1
    i=self.ws(self.parse(k+(name,),i));n+=1
    if self.s[i]==',':i=self.ws(i+1)
   i+=1
  else:_,i=json.JSONDecoder().raw_decode(self.s,i)
  self.sp[k]=(start,i);return i
 def get(self,k):
  a,b=self.sp[k];return json.loads(self.s[a:b])
 def set(self,k,v):
  self.mods.append((*self.sp[k],form(v)))
 def facts(self,c,n,*topics):
  k=self.lookup[c,n]+('Text',);a=self.sp[k][0];a=self.s.rindex('"Text"',0,a);indent=self.s[self.s.rfind('\n',0,a)+1:a]
  self.mods.append((a,a,'"Reveals": '+form(topics)+', '+('' if indent.strip() else '\n'+indent)))
 def choices(self,c,n):
  k=self.lookup[c,n]+('Choices',); return [(k+(i,),q) for i,q in enumerate(self.get(k))]
 def row(self,c,n,t,topic=None,new=None):
  matches=[(k,q) for k,q in self.choices(c,n) if q['Text']==t or q.get('Target')==t]; assert len(matches)==1,(n,t)
  k,q=matches[0]
  if new:self.set(k+('Text',),new)
  if topic:self.gate(k,q,topic)
 def gate(self,k,q,topics):
  if isinstance(topics,str):topics=[topics]
  pred=[{'Key':'IfListenerKnows','Value':t+':3'} for t in topics]
  if 'Predicates' in q:
   a=self.sp[k+('Predicates',)][1]-1
   self.mods.append((a,a,(', ' if q['Predicates'] else '')+', '.join(map(form,pred))))
  else:
   a=self.sp[k+('Target',)][1]; self.mods.append((a,a,', "Predicates": '+form(pred)))
 def write(self):
  self.mods.sort(reverse=True);s=self.s;end=len(s)+1
  for a,b,v in self.mods:
   assert b<=end;s=s[:a]+v+s[b:];end=a
  json.loads(s); self.p.write_text(s)
V=Document('HouseVex');th,ny,ke,sa=[c['ID'] for c in V.d['Conversations']]
ref='vex.theron.sent-to-sael'; trade='vex.kess.contract'; proof='vex.sael.war-camps';offer='vex.valdris.offer';letter='vex.vorus.letter';lyra='vex.lyra.accident'
for c,n,f in [(th,'PressTheron',ref),(ny,'KessView',trade),(th,'KessDemand',trade),(sa,'Breaks',proof),(sa,'After',offer),(th,'LetterShared',letter),(th,'LyraSecret',lyra)]:V.facts(c,n,f)
V.row(th,'Start','LyraGrief',new='Why do you label each bottle twice?')
k=V.lookup[th,'LyraGrief']+('Text',);V.set(k,V.get(k).replace("My granddaughter.","My granddaughter Lyra."))
V.row(th,'LyraGrief','LyraSecret',new='Does the rest of the family know what happened?')
V.row(ny,'Start','LyraTruth',lyra)
V.row(ny,'Start','KessView',new='Who buys most of your stock?')
k=V.lookup[ny,'KessView']+('Text',);V.set(k,V.get(k).replace('Our best customer.','Kess Ballow. Our best customer.'))
V.row(ny,'Start','Sideshift',trade)
V.row(sa,'Start','Opening',ref,'Theron told me to ask you where the crates go.')
V.row(sa,'Opening','Theron is one honest answer away from acting. Your silence isn\'t protecting the house — it\'s protecting Kess.',ref)
V.row(ke,'Business',"Theron doesn't seem to find it wholesome.",ref)
for (c,n) in V.lookup:
 for k,q in V.choices(c,n):
  facts=[]
  for p in q.get('Predicates',[]):
   tail=p['Value'].split(':')[-1]
   if tail in ['poisons_reach_warlords','competing_merchant_valdris','LetterUncovered']:
    facts.append({'poisons_reach_warlords':proof,'competing_merchant_valdris':offer,'LetterUncovered':letter}[tail])
  if facts:V.gate(k,q,facts)
# An older save can revisit a previously opened letter without repeating its quest reward.
k=V.lookup[th,'VorusLegacy']+('Choices',);a=V.sp[k][0]+1
V.mods.append((a,a,'\n            '+form({'Text':'May I hear the letter again?','Target':'LetterShared','Predicates':[{'Key':'IfPathTaken','Value':'Vex:FounderLetter:LetterUncovered'}]})+','))
V.write()
T=Document('HouseThresker');co,pe,ma,ho=[c['ID'] for c in T.d['Conversations']]
pet='thresker.petra.at-loom';sen='thresker.senna';cor='thresker.corvin.doubts';salt='thresker.holt.salt-sales'
for c,n,f in [(pe,'Start',pet),(pe,'AldricClue',sen),(co,'PressCorvin',cor),(ho,'HoltBreaks',salt)]:T.facts(c,n,f)
T.row(co,'Start','PetraHope',pet,'I saw Petra working at the loom. Is she learning the craft?')
T.row(ma,'Start','MarenSenna',sen)
T.row(ho,'Start','HoltOpening',cor,'I asked Corvin about the shortage. Even he seemed doubtful.')
T.row(ho,'Start','HoltDeflects',new='What do you keep in the storehouse?')
T.row(ho,'HoltOpening','Corvin already suspects Maren. If he asks you directly, your silence is already broken — you\'re just deciding who you protect.',cor,'Corvin could hardly look at me when we talked about the salt. What is he missing?')
# The player actually heard a witness. Don't conjure a physical ledger from testimony.
T.row(co,'Start','LedgerReveal',new='Holt told me where the salt has been going.')
k=T.lookup[co,'LedgerReveal']+('Text',);T.set(k,"Corvin lays the knot aside. 'Full crates behind the grain? Holt works that cellar. He would know.' He looks toward the door. 'How long has Maren been selling them?'")
# Even in an old save where the ledger path is complete, the player can cite what Holt said.
T.row(ma,'MarenConfronted','The ledger is very clear.',new='The crates are behind the grain. You can check them yourself.')
for (c,n) in T.lookup:
 for k,q in T.choices(c,n):
  if any(p['Key']=='IfWitnessKnows' and p['Value'].endswith(':salt_stores_intact') for p in q.get('Predicates',[])):T.gate(k,q,salt)
T.write()
M=Document('Morrowfast'); M.facts('Morrowfast_Nemm','Bell','morrowfast.nemm.reserve-coil');M.row('Morrowfast_Orrit','Start','Cord','morrowfast.nemm.reserve-coil');M.write()
I=Document('Innkeeper');I.facts('Innkeeper_1','GossipSeed','inn.pale-merchant');I.row('Innkeeper_1','Start','GossipDeep','inn.pale-merchant','Have you heard anything else about the pale merchant?');I.write()
F=Document('FriendlyNPCs');F.row('CurationJuniorIndexer_1','Start','Subjects',new='Who were the two people whose labels got switched?');F.write()
