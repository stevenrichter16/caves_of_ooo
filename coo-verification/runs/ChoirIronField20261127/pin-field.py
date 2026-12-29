from routes import *
current('last-field',zone='Overworld.6.2.0',x=40,y=12,hp=27)
call('nearby-depth','nearby-depths')
keys('LeftShift+Comma')
r=current('field-search-end',zone='WorldMap',x=36,y=5,hp=27)
s=call('enhancement-state','field-search-gear')
assert s['weapon']=='2703' and s['slot']=='7' and s['bonus']==6 and s['ore']==[{'ID':'28404','n':1}],s
keys('F5')
archive('FieldSearch','start-forge-receipt')
call('restore-diagnostics')
call('stop','field-search-cleanup')
