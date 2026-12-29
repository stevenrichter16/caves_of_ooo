from equip import *
from readfield import *
from tactics import lob
def survey(w,name):
 a=snap_save(w,name);q=a['cells'][a['pid']];m=foes(a);show(a);return q,m
if __name__=='__main__':
 n.step('expedition-final','quit');w='held';start(w,'prepared-party');travel(w,1,0);q,m=survey(w,'grouped-approach');capture(w,'approaching-the-nest')
