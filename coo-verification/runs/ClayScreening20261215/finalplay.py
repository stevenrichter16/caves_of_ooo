from compare import *
def wetcopy(w,src,item,mesh):
 start(w,src)
 try:
  denied(w,item,src,'requirements',mesh)
  if mesh:
   pack(w);select(w,item);paidkeys(w,'examine');print('reader',capturetext(w,'detail')[-1104:],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for w,src,item,mesh in [('new-wet','before-wet-gathered','rain-loosened',False),('new-dry','before-dry-gathered','dry clay spoil',False),('new-equipped','lighter-gathered','rain-loosened',True)]:
  wetcopy(w,src,item,mesh)
 use('new-screen','fresh-mesh-returned')
 shelf('new-load','new-screen-sorted')
