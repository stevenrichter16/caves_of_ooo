from porch import *
w='stay';openat(w,'inside-checkpoint')
log(w,'tap W');log(w,'tap Period');log(w,'tap S')
assert 'phase=Collecting' in (r/w/'order.txt').read_text().splitlines()[-1]
n.step(w,'scene matched-wait');rest(w,'still-inside')
w='opencheck';openat(w,'released');log(w)
assert 'payout=7' in (r/w/'order.txt').read_text().splitlines()[-1];rest(w,'after-delivery')
