from actions import *
import time
def journal(w,index,frame):
    step(w,'tap Q;tap L;rep 8 Up;rep '+str(index)+' Down;labels '+frame+';tap Escape')
    return (r/w/(frame+'.labels.txt')).read_text()
def start(w,save):
    print(cmd(r/'play.py','start',w,save).strip(), flush=True)
    step(w,'wait 0.4;tap C;wait 1.25')
def stop(w): step(w,'quit');time.sleep(.6)
w='porter-run'
archive(w,'surface-with-clay')
assert 'small lining clay box' in journal(w,6,'pack-which-box')
choices=cm(w,'D','pile')
pick(w,choices,'everything here')
pick(w,snap(w,'boxes'),'small lining clay box')
pick(w,snap(w,'open-box'),'open')
step(w,'tap Right;tap Enter;wait 0.2;tap Escape')
text=journal(w,6,'fare');print(text.split('NEXT STEP')[-1].strip(),flush=True)
assert '8 drams' in text
choices=cm(w,'D','ready-pile');pick(w,choices,'everything here')
pick(w,snap(w,'packed-boxes'),'clay loading marker')
pick(w,snap(w,'quote'),'hire porter (')
assert 'district' in journal(w,6,'in-flight')
step(w,'rep 36 Period')
assert 'Hauling   ·   Completed' in journal(w,6,'delivered')
stop(w)
print('Both ordinary actions completed; the private save provided the progress.',flush=True)
