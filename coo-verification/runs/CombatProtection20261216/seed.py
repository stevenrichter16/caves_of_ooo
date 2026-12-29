def rolls(seed):
 m=2147483647
 x=[0]*56
 v=161803398-seed;x[55]=v;u=1
 for j in range(1,55):
  o=(21*j)%55;x[o]=u;u=(v-u)%m;v=x[o]
 for _ in range(4):
  for i in range(1,56):x[i]=(x[i]-x[1+(i+30)%55])%m
 for k in range(400):
  i=k%55+1;x[i]=(x[i]-x[(k+21)%55+1])%m;yield x[i]/m
def predict(seed,av):
 r=rolls(seed);hit=1+int(next(r)*20);at=int(next(r)*80)
 if not (14<=hit<=19):return None
 p=0;b=1
 while True:
  s=0
  for k in range(3):
   roll=int(next(r)*10)-1;acc=roll
   while roll==8:roll=int(next(r)*10)-1;acc+=roll
   if acc+b>av:s+=1
  if s:p+=1
  if s<3:break
  b-=2
 return hit,at,p
print('reference', predict(6,1),predict(6,0),predict(8,0))
for seed in range(1,500):
 a=predict(seed,0);b=predict(seed,1)
 if a and 45<=a[1]<50 and a[2]!=b[2]:print(seed,a,b)
