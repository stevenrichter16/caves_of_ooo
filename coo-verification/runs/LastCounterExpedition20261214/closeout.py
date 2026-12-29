from settle import *
import json
def snapshot(path):
 a=read(path);p=a['pid'];det=a['field_ref'];env=next(k for k,(i,b,raw) in a['entries'].items() if b=='SaccharineEnvoy' and k in a['cells'])
 def listed(owner,bps):
  return [(i,b) for k,(i,b,raw) in a['entries'].items() if b in bps and det(raw,'InInventory')==owner]
 return dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],zone=a['metadata']['ActiveZoneID'],drams=det(a['player'],'Drams'),envoyGoods=sorted(listed(env,['Panacea','WardedCloak'])),packCloaks=sorted(listed(p,['Cloak','WardedCloak'])))
if __name__=='__main__':
 w='cloak-return';start(w,'cloaked');n.step(w,'tap I;wait 0.3')
 if 'inventory pane=0' not in state(w):n.step(w,'tap LeftShift Tab;wait 0.3')
 rows=n.snap(w,'armor-now');print('equipped',[x for x in state(w).splitlines() if x.startswith('slots:')],flush=True);print([x for x in rows if 'AV' in x or 'DV' in x],flush=True);capture(w,'cloak-after-continue');close(w);n.archive(w,'saved-cloak-again');n.step(w,'quit')
 out={x:snapshot(r/x) for x in ['with-supplies','back-at-counter','earned-pay','purchased','cloaked','saved-cloak-again']};assert out['cloaked']==out['saved-cloak-again'];(r/'expedition-results.json').write_text(json.dumps(out,indent=2)+'\n');print(out,flush=True)
