from play_helpers import *
rec=Path('/Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window')
out=ROOT/'haft-window.mp4'
process=subprocess.Popen([str(rec),'record','88302','1379',str(out),'12','24'],text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
try:
    for line in process.stdout:
        print(line.strip(),flush=True)
        if 'RECORDING_STARTED' in line: break
    else: raise RuntimeError('Recording did not start')
    time.sleep(1.1)
    keys('Enter')
    a=call('recipes-view','haft-after')
    assert a['tick']==4200 and any(x['bp']=='FieldHaftComponent' for x in a['items'])
    assert not any(x['id']=='15311' for x in a['items'])
    time.sleep(1.3)
    keys('I','Tab')
    call('capture')
    for _ in range(35):
        if (ROOT/'screens/current.png').is_file():
            time.sleep(.2)
            (ROOT/'screens/current.png').replace(ROOT/'screens/03-haft-in-inventory.png')
            break
        time.sleep(.15)
    print('Confirmed one earned board became one rough field haft at 4200.',flush=True)
finally:
    print(process.communicate(timeout=22)[0],flush=True)
    assert process.returncode==0
