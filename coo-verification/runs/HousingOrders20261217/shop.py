from game import *
def first(w='real',space=18,src='../HousingPlan20261217/shop'):
 launch(w,src)
 show(w,'budget 500 '+str(space))
 s=merchant(w,startAt=None)
 print(s[46:78])
 k=index(s,'hinged timber door')
 print(k)
 rows=show(w,'tap D;rep %d Down;tap Enter;tap Down;tap Enter;tap Down;tap Enter;tap O'%k,'proof-all')
 print(rows[-14:])
if __name__=='__main__':first(sys.argv[1],int(sys.argv[2]))
