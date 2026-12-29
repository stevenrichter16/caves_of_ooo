from fan_flow import *
from runpy import run_path
import ast

# Reuse the already defined safe clear input without rerunning its natural search.
parts=ast.parse((ROOT/'clear-play.py').read_text())
definitions=ast.Module(body=[node for node in parts.body if isinstance(node,ast.FunctionDef)],type_ignores=[])
exec(compile(definitions,str(ROOT/'clear-play.py'),'exec'))

resume('AfterFan')
try:
    boot(archived_tick('AfterFan'))
    r=call('set-controlled-low-density','controlled-clear-density')
    s=note('clear-before')
    g=select(GAS,s)
    assert r['ID']==g['ID'] and g['Density']==5
    apply_clear(s,g)
finally:
    leave('clear-controlled')
