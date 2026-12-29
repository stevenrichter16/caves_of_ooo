from routes import *
result=call('controlled-blade','controlled-equipped-dagger')
assert result['bonus']==6,result
print(result,flush=True)
call('combat-diagnostics')
