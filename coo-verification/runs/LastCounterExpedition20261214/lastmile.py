from tactics import *
from equip import *
w='delivery-return';n.step('held','quit');start(w,'back-at-counter')
a=read(n.cur);q=a['cells'][a['pid']]
# Walk to the north side of the settlement and approach Darret from north of the well.
n.walk(w,'back-at-counter',28,3,'north-of-well');show(read(n.cur));log(w)
