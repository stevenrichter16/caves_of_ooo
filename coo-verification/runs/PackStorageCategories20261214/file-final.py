from final_hollin import *
w='index-final';start(w,'vault-before');d=approach(w,'stillleaf-archive:indexer')
q='Why does every entry in your ledger end the same way?'
rows=intro(w,d,'teodra',q);assert 'How do I look up a file?' in rows and not any("keeper's file" in x for x in rows)
rows=n.choose(w,rows,'How do I look up a file?','index-rules')
assert 'file the preserved by their last words' in ' '.join(rows) and not any('Keeping is not the same' in x for x in rows)
rows=n.choose(w,rows,'Back.','returned')
rows=n.choose(w,rows,q,'stone');capture(w,'ledger-explanation');assert 'does not heal' in ' '.join(rows)
n.choose(w,rows,"I'll carry it.",'received');n.archive(w,'both-stones');assert checked(w,'both-stones','Teodra','MuteStone')==1
n.step(w,'quit');w='index-continued';start(w,'both-stones');d=approach(w,'stillleaf-archive:indexer')
rows=n.chat(w,d,'saved');assert q not in rows and any('[Release]' in x for x in rows)
assert checked(w,'both-stones','Hollin','MemoryMarble')==1;assert checked(w,'both-stones','Teodra','MuteStone')==1
n.step(w,'quit')
