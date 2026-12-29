from itertools import product
def cut(*inputs):
 n=0
 for (x,y,z),(u,v,w) in zip(inputs,inputs[1:]):
  length=u-x
  assert length>0
  for i in range(length):
   f=lambda a,b: (a*(length-i)+b*i+length//2)//length
   n+=f(z,w)-f(y,v)+1
 return n+w-v+1
for i in range(5):
 west=7+i
 east=66-i
 l1=[cut((west,6,7), (west+2,4,8),(west+3,4,8),(h,3,9), (h+2,3,9), (19,5,7), (21,6,7),(b,5,9),(b+2,lip,9),(c,lip,8),(33,5,7),(35,6,7)) for h,b,lip,c in product(range(west+4,west+6),range(23,26),[3,4],range(29,32))]
 l2=[cut((30,21,22), (31,21,22), (33,18,22),(d,17,21), (d+2,17,20), (39,19,20)) for d in [34,35]]
 l3=[cut((41,19,20),(r,18,22),(47,17,22),(h,17,21),(52,18,19),(53,18,19),(s,19,22),(s+1,19,22),(59,17,21),(east-2,17,21),(east,19,20)) for r,h,s in product(range(43,46),range(49,51),range(55,58))]
 print(i,[(min(a),max(a)) for a in [l1,l2,l3]],sum(map(min,[l1,l2,l3])),sum(map(max,[l1,l2,l3])))
