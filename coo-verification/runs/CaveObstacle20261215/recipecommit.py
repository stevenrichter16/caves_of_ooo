from pressfield import *
import sys
w=sys.argv[1];src='original-recipes-learned'
start(w,src)
try:
 before=contents(src)
 pack(w);n.step(w,'rep 3 Tab;wait 0.25;tap P;wait 0.35;rep 4 Down;tap Enter;wait 0.43;rep 75 Down;wait 0.44')
 rows=n.snap(w,'marked');print(rows)
 if any('Press into liquid flask [Cyan mark]' in t for t in rows):n.step(w,'tap Down;wait 0.25;tap Up;wait 0.3')
 elif any('Press into liquid flask [Garden water]' in t for t in rows):n.step(w,'tap Up;wait 0.3')
 rows=n.snap(w,'picked');print(rows)
 assert 'Press into liquid flask [Cyan mark]' in ' '.join(rows) and 'Spends one ember-fruit' in ' '.join(rows)
 capture(w,'recipe');n.step(w,'tap Enter;wait 0.7');watch(w);print(n.snap(w,'result'));game(w);n.archive(w,w+'-after')
 now=contents(w+'-after');assert now[0][0]==3650 and now[1]==7 and now[2]['2735']==(1,4,False,True,False) and now[2]['2734']==before[2]['2734'] and now[3]==before[3]
 assert [i for i in now[2] if now[2][i]!=before[2][i]]==['2735']
finally:n.step(w,'quit')
