from pathlib import Path
import shutil,json
r=Path(__file__).resolve().parent;d=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PeatBoxPayment20261213')
d.mkdir(exist_ok=True)
for f,n in [('before-field/box-menu.png','previous-box.png'),('verified-field/box-menu.png','collect-at-box.png'),('walk-for-pay/pay-from-ressa.png','collect-from-ressa.png')]:
 shutil.copyfile(r/f,d/n)
v={k:json.loads((r/f).read_text()) for k,f in [('field','verified-pay.json'),('alternatives','alternatives.json'),('saves','final-traveler.json')]}
(d/'outcomes.json').write_text(json.dumps(v,indent=2)+'\n')
