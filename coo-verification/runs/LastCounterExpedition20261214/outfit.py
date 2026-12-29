from counter import *
def travel(w,dx,dy):
 keys=['tap LeftShift Comma','wait 0.35']+[f'rep {abs(n)} {pos if n>0 else neg}' for n,pos,neg in [(dx,'D','A'),(dy,'S','W')] if n]+['tap LeftShift Period','wait 0.95'];n.step(w,';'.join(keys));log(w)
def merchant(w,who):
 d=approach(w,who);rows=n.chat(w,d,'shopkeeper');return choose(w,'Trade','shop')
if __name__=='__main__':
 w='outfit';start(w,'accepted-before-east');travel(w,-8,-8);a=snap_save(w,'sill-shopping');rows=merchant(w,'52799');print(rows,flush=True)
