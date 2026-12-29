from playbench import *
w='limit'
rows=show(w,'gamepad-ready','rep 6 Down')
assert any('Leave the finished tool' in t for t in rows),rows
finish(w,'pad South;wait .32',True,w+'-save')
loaded('revisit','limit-save')
trial('departure','bench-stock',False)
trial('return','bench-stock',True)
