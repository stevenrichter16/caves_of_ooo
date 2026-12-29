from pathlib import Path
import re,sys,subprocess,time
t=Path(__file__).resolve().parent
q=t/'terms-play.py'
def run(*args):
    return subprocess.run([sys.executable,str(q),*args],check=True,stdout=subprocess.PIPE,text=True).stdout
def keys(name,seq):
    run('keys',name,seq)
    return (t/name/'state.txt').read_text()
def labels(name,what):
    return (t/name/(what+'.labels.txt')).read_text().splitlines()
def pick(name,page,choice):
    lines=labels(name,page)
    hits=[lines[i-1] for i,row in enumerate(lines) if row==choice and i>0 and re.fullmatch('[a-z]',lines[i-1])]
    assert len(hits)==1,(page,choice,lines)
    return hits[0].upper()

for who,save in [('final-gap','gapped-at-inn'),('final-fixed','repaired-at-inn')]:
    if who=='final-fixed':
        run('start',who,save)
        state=keys(who,'wait 0.65;tap C;wait 1;tap C;tap D;wait 0.3;labels contact')
        state=keys(who,'tap '+pick(who,'contact','chat')+';wait 2;labels greeting')
        if 'Finish text' in '\n'.join(labels(who,'greeting')):
            state=keys(who,'tap Enter;wait 0.3;labels greeting-finished')
            assert 'input=DialogueOpen' in state,(who,state[:500])
        state=keys(who,'tap '+pick(who,'greeting','Trade')+';wait 0.35;labels trade-open')
        assert 'input=TradeOpen' in state,state[:500]
    if True:
        state=keys(who,'tap Tab;rep 10 Down;wait 0.3;labels selected')
        assert 'input=TradeOpen' in state and 'lake perch\n1 item' in '\n'.join(labels(who,'selected')),state[:700]
        state=keys(who,'tap Enter;wait 0.3;labels price')
        rows=labels(who,'price')
        price=5 if who=='final-gap' else 2
        assert 'Sell item' in rows and 'Yes, confirm   [Y]' in rows and f'{price} drams' in rows,rows
        state=keys(who,'tap Y;wait 0.35;tap Escape;tap F5;wait 0.5;quit')
        assert 'You sell lake perch for '+str(price)+' drams.' in state,state[:600]
        run('archive',who+'-sold')
        ret=who+'-return'
        run('start',ret,who+'-sold')
        state=keys(ret,'wait 0.6;tap C;wait 1;tap F5;wait 0.4;quit')
        assert 'You sell lake perch for '+str(price)+' drams.' in state,state[:600]
        run('archive',who+'-continued')
    print(who,'verified',flush=True)
