from cart_helpers import *
for _ in range(40):
    s=call('compile-state')
    if s['ready'] and not s['compiling'] and not s['playing']: break
    time.sleep(.5)
else: raise RuntimeError('Editor source refresh did not settle')
fork_saved('ColdHarness')
try:
    before=state('cue-ready-state')
    cart=owned_cart(before)
    assert cart['cut'] is False and cart['charred'] is False
    loose=call('cart-paint','paint-loose-harness')
    snap('01-loose-harness')
    m=cart_menu(cart)
    cmd=next(r['Command'] for r in m['rows'] if r['Display']=='Cut one leather offcut')
    snap('02-cut-option')
    choose(m,cmd)
    after=state('cue-cut-state')
    assert owned_cart(after)['cut'] and after['tick']==before['tick']+10
    snap('03-trimmed-harness')
    cut=call('cart-paint','paint-trimmed-harness')
    print('Native paint',loose,cut,flush=True)
    assert loose['tile'] and cut['tile']==loose['tile'] and loose['color']!=cut['color'],(loose,cut)
finally:
    stop('cue')
call('final-environment','final-editor')
subprocess.run([sys.executable,str(ROOT/'guard-files.py'),'check'],check=True)
