from yards import *
kind=sys.argv[1]
w='before-'+kind
with session(w,pre+kind+'-save') as j:
 a=act(j,'wait .13','before',False)
 assert 'tick=507' in a
 z=act(j,'tap Period;wait .65','impact',True)
 print(w,recent(a,z),flush=True)
 assert 'tick=517' in z
 n.archive(j,w+'-save')
