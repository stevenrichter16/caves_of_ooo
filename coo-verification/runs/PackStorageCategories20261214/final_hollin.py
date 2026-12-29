from browse import *
import sys
def checked(w,src,who,bp):
 a=read(r/src); pack=[b for _,b,raw in a['entries'].values() if a['field_ref'](raw,'InInventory')==a['pid']]
 flags=[s for s in ('KnowsThreeEndings','KeepMemoryMarbleGiven','KeepMuteStoneGiven') if s.encode() in a['player']]
 print(w,who,src,a['metadata']['Turn'],bp,pack.count(bp),flags,flush=True)
 return pack.count(bp)
def intro(w,d,actor,question):
 rows=n.chat(w,d,'meet-'+actor);print('GREETING',actor,rows,flush=True)
 assert not any(s in ' '.join(rows) for s in ['You said you had work','the sealing?','I need it for the sealing'])
 assert question in rows
 return rows
def branch():
 w='hollin-final';src='prior-hollin-door';start(w,src);d=approach(w,'stillleaf-archive:searcher');q='How do you keep a map from being lost?'
 assert checked(w,src,'Hollin','MemoryMarble')==0
 rows=intro(w,d,'hollin',q);capture(w,'ask-about-map')
 rows=n.choose(w,rows,'Do you have work','hear-work');assert 'I will carry the words.' in rows;rows=n.choose(w,rows,'Not now.','work-declined')
 rows=n.choose(w,rows,q,'stone');print('EXPLANATION',rows,flush=True)
 assert 'seal the Root' in ' '.join(rows) and 'a kept world heals nothing' in ' '.join(rows)
 rows=n.choose(w,rows,'Not from me.','declined');n.step(w,'tap Escape;wait 0.20')
 n.archive(w,'hollin-no');assert checked(w,'hollin-no','Hollin','MemoryMarble')==0
 rows=intro(w,d,'hollin-return',q);rows=n.choose(w,rows,q,'offered');n.choose(w,rows,"I'll carry it.",'gift')
 n.archive(w,'hollin-gift');assert checked(w,'hollin-gift','Hollin','MemoryMarble')==1;n.step(w,'quit')
def vault():
 w='vault-final';start(w,'hollin-gift');d=approach(w,'stillleaf-archive:searcher')
 rows=n.chat(w,d,'remembered');assert not any('keep a map' in s for s in rows) and any('[Release]' in s for s in rows),rows
 n.step(w,'tap Escape;wait .25;tap LeftShift Comma;wait .6')
 st=state(w);print(st[:160],flush=True)
 n.step(w,'rep 6 S;tap D;wait .32;tap LeftShift Period;wait 1.0')
 st=state(w);print(st[:150],flush=True);assert 'zone=Overworld.15.15.0' in st
 d=approach(w,'stillleaf-archive:indexer');n.archive(w,'vault-before')
 rows=intro(w,d,'teodra','Why does every entry in your ledger end the same way?')
 rows=n.choose(w,rows,'Why does every entry','ledger');print('EXPLANATION',rows,flush=True)
 assert 'seal the Root' in ' '.join(rows) and 'A kept world does not heal' in ' '.join(rows)
 capture(w,'ledger-explanation');n.choose(w,rows,"I'll carry it.",'received')
 n.archive(w,'vault-gift');assert checked(w,'vault-gift','Teodra','MuteStone')==1;assert checked(w,'vault-gift','Hollin','MemoryMarble')==1;n.step(w,'quit')
if __name__=='__main__':branch();vault()
