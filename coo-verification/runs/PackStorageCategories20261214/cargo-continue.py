from final_hollin import *
w='vault-proof';start(w,'both-stones');n.archive(w,'vault-resaved');n.step(w,'quit')
def receipt(s):
 a=read(r/s)
 return sorted((i,bp) for i,bp,b in a['entries'].values() if bp in ('MemoryMarble','MuteStone') and a['field_ref'](b,'InInventory')==a['pid'])
assert receipt('vault-resaved')==receipt('both-stones') and len(receipt('vault-resaved'))==2
print('Final Continue and resave',receipt('vault-resaved'),read(r/'vault-resaved')['metadata']['Turn'])
