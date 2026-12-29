from pathlib import Path
import sys,runpy,json
r=Path(__file__).resolve().parent;sys.argv=['','oldwindow'];h=runpy.run_path(str(r/'counter-shift.py'));t=h['t'];ore=h['ore'];moss=h['moss'];keys=h['keys'];src=r/'prior-standing-before'
(t/ore).rename(r/'oldwindow-ore-slot')
try:
 w='oldwindow';h['start'](w,src);keys(w,'rep 2 Period;wait 0.35');h['archive'](w,'oldwindow-7520');v=h['read'](r/'oldwindow-7520');keys(w,'quit')
 assert v['tick']==7520 and v['generation']==0 and any(a[0]=='30805' and a[3]==3 for a in v['rows']),v
 print(v);(r/'oldwindow-proof.json').write_text(json.dumps(v,indent=2)+'\n')
finally:
 if (t/moss).exists():(t/moss).rename(r/'oldwindow-moss-slot')
 (r/'oldwindow-ore-slot').rename(t/ore)
