from tactics import *
w='retained-final';start(w,'healthy-east')
a=snap_save(w,'retained-encounter');old=read(r/'healthy-east')
assert sorted(foes(a))==sorted(foes(old))
assert a['metadata']['Turn']==old['metadata']['Turn'] and a['metadata']['HPSummary']==old['metadata']['HPSummary']
n.step(w,'quit')
