from two import *
prior='../TallySeedAccount20261214/'
who='place:Wellmeet.KeepersSent:0:0'
def readlines(w,tag):
 for i in range(20):
  rows=n.snap(w,tag)
  if not any('Finish text' in x for x in rows):return rows
  n.step(w,'wait 0.35')
 raise RuntimeError(rows)
def converse(w,ident,tag):
 d=approach(w,ident);rows=n.cm(w,d,tag+'-choices')
 if not any(s=='chat' for s in rows):raise RuntimeError(rows)
 n.pick(w,rows,'chat');return readlines(w,tag)
def pickline(w,rows,words,tag):
 n.pick(w,rows,words);return readlines(w,tag)
def summary(w,tag):
 a=snap_save(w,tag);receipt(tag)
 print('hosts',entities(a,'TentRightHost'),'xp',a['metadata']['PlayerLevel'],flush=True);return a
def keeper_then_host():
 w='keeper-and-host';start(w,prior+'at-unmarked-keeper')
 rows=converse(w,who,'keeper-intro');print('older-return',rows,flush=True)
 assert 'oath-keeper from the First Tent' in rows[0] and not any("it's done" in x.lower() for x in rows) and any('I sit' in x for x in rows)
 rows=pickline(w,rows,"guest's word",'hearing');print('heard',rows,flush=True)
 assert any('First Tent' in t for t in rows);capture(w,'keeper-hears-both');close(w)
 rows=converse(w,'95028','local-host');print('original host',rows,flush=True)
 assert 'Varrik' in rows[0] and not any("guest's word" in t for t in rows)
 rows=pickline(w,rows,"It's done",'report');print('thanks',rows,flush=True);assert 'First Tent' in ' '.join(rows)
 capture(w,'report-to-varrik')
 rows=pickline(w,rows,'Collect reward','paid');close(w);summary(w,'reported-to-varrik');n.step(w,'quit')
 w='continued-court';start(w,'reported-to-varrik');rows=converse(w,'95028','after-report');assert not any("it's done" in t.lower() for t in rows);close(w)
 rows=converse(w,who,'after-continue');assert any("guest's word" in t for t in rows)
 close(w);summary(w,'court-continued');n.step(w,'quit')
def named_return():
 w='first-tent-word';start(w,prior+'first-tent-arrival');rows=converse(w,'97439','dovrek')
 rows=pickline(w,rows,'From a host at Wellmeet','delivered')
 print('new direction',rows,flush=True);assert 'Varrik Clothward' in ' '.join(rows) and 'before the third day is out' not in ' '.join(rows)
 capture(w,'addressed-receipt');close(w);summary(w,'letter-received');n.step(w,'quit')
if __name__=='__main__':keeper_then_host();named_return()
