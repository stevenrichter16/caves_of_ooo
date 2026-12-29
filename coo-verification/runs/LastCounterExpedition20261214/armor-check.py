from closeout import *
def gear(w):
 n.step(w,'tap I;wait 0.3')
 for i in range(8):
  if 'inventory pane=0 ' in state(w):break
  n.step(w,'tap Tab;wait 0.25')
 rows=n.snap(w,'equipped-armor');print(w,[x for x in rows if 'AV' in x or 'DV' in x],[x for x in state(w).splitlines() if x.startswith('slots:')],flush=True);capture(w,'cloak-comparison');close(w);return rows
if __name__=='__main__':
 w='original-armor';start(w,'purchased');gear(w);n.step(w,'quit');w='worn-armor';start(w,'reported-cloak');gear(w);a=snap_save(w,'worn-after-continue');n.step(w,'quit')
 keys=['with-supplies','back-at-counter','envoy-after-road','earned-pay','purchased','cloaked','reported-cloak','worn-after-continue'];out={x:snapshot(r/x) for x in keys};assert out[keys[-1]]==out[keys[-2]]
 assert out['purchased']['drams']==578 and out['reported-cloak']['drams']==638
 (r/'expedition-results.json').write_text(json.dumps(out,indent=2)+'\n');print(out[keys[-1]],flush=True)
