from helpers import *
w='before'
launch(w,'old-v8')
step(w,'rep 2 A;rep 2 Numpad1')
assert 'at=36,6 ' in (r/w/'state.txt').read_text()
archive(w,'at-forge')
st=open_food(w,'glow-quartz')
print(st[-2800:],flush=True)
t=snap(w,'quartz-choices')
print(t,flush=True)
