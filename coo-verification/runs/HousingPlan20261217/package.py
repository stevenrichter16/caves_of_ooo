from game import *
def evidence(w,tag,keys='wait .12',shot=False):
 tag=('proof-' if shot else '')+tag
 labels=show(w,keys,tag)
 return '\n'.join(labels)
def source(src):
 a=read(r/src)
 person=next(k for k,(name,bp,b) in a['entries'].items() if k in a['cells'] and bp=='Provisioner')
 own=lambda k,bp:[name for name,t,b in a['entries'].values() if t==bp and a['field_ref'](b,'InInventory')==k]
 me=a['pid']
 report={}
 for label,id_ in [('actor',me),('merchant',person)]:
  report[label]=[a['field_ref'](a['entries'][id_][2],'Drams'),own(id_,'TrailHutPlan'),own(id_,'Emberwheat'),own(id_,'TimberWallPanel')]
 print(src,report,flush=True);return report
def readplan(w,shot=False):
 menu=evidence(w,'menu','tap I;wait .36;tap Tab;wait .23;tap End;wait .17;tap Enter')
 assert 'a) read plan' in menu,menu[-250:]
 text=evidence(w,'reader','tap Enter;wait .36',shot)
 assert 'Timber wall panels   4 of 11' in text and 'Missing from pack  37 lb' in text,text[:600]
 assert 'already placed' in text
 return text
def purchase(w,src='shop'):
 s=merchant(w,startAt=src)
 mark(w,s)
 q=evidence(w,'quote','tap F1;wait .3',True)
 print(q[:630],flush=True)
 assert 'Plan only' in q and '37 lb' in q and '5 drams' in q,q
 f=evidence(w,'price','tap Escape;wait .36;tap Enter;wait .22',True)
 assert 'Short by 3 drams' in f and 'Payment unavailable' in f
 f=evidence(w,'offer','tap Y;wait .2;tap Escape;wait .24;tap Tab;rep 5 Down;tap Enter')
 assert 'emberwheat sheaf' in f[-170:] and '4 drams' in f[-170:]
 f=evidence(w,'funded','tap Y;wait .46;tap Tab;wait .18;tap Enter',True)
 assert 'trail hut plan' in f[-170:] and '1 dram' in f[-170:]
 f=evidence(w,'bought','tap Y;wait .35')
 assert f.count("trail hut plan")==1 and 'trail hut plan' not in f.split('Sell from your pack')[0]
 show(w,'tap Escape;wait .3')
 n.archive(w,w+'-purchase')
 t=readplan(w)
 print('reading',t,flush=True)
 finish(w)
def retained(w,src):
 launch(w,src)
 t=readplan(w,True)
 assert t==(r/w.split('-')[0]/'reader.labels.txt').read_text().strip()
 print(t,flush=True)
 show(w,'tap Escape;wait .3;tap Escape;wait .35','return')
 assert 'input=Normal' in state(w)
 n.archive(w,w+'-again')
 finish(w)
def match(w):
 a=source('shop');b=source(w+'-purchase');c=source(w+'-return-again')
 assert b==c and len(b['actor'][1])==1 and not b['merchant'][1]
 assert b['actor'][0]==1 and a['actor'][0]==2 and b['merchant'][0]==a['merchant'][0]+1
 assert b['actor'][3]==a['actor'][3]
if __name__=='__main__':
 w=sys.argv[1]
 purchase(w)
 time.sleep(1)
 retained(w+'-return',w+'-purchase')
 match(w)
