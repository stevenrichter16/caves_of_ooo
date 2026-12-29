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
for i in range(300):
    if (t/'final-terms-build.log').exists() and 'COO_BUILD_RESULT: Succeeded' in (t/'final-terms-build.log').read_text(): break
    time.sleep(1)
else: raise RuntimeError('no final build')
for who,save in [('final-first','at-elder'),('final-active','working-concern'),('final-gap','gapped-at-inn'),('final-fixed','repaired-at-inn')]:
    run('start',who,save)
    state=keys(who,'wait 0.65;tap C;wait 1')
    assert 'input=Normal\n' in state and 'zone=Overworld.13.7.0' in state,(who,state[:500])
    elder=who in ('final-first','final-active')
    state=keys(who,'tap C;tap '+('A' if elder else 'D')+';wait 0.3;labels contact')
    rows=labels(who,'contact')
    if 'chat' not in rows and 'Responses' not in rows:
        raise RuntimeError((who,rows))
    if 'chat' in rows:
        state=keys(who,'tap '+pick(who,'contact','chat')+';wait 2;labels greeting')
        page='greeting'
    else: page='contact'
    if elder:
        target='[Is something wrong here?]' if who=='final-first' else '[About the gapped weir...]'
        state=keys(who,'tap '+pick(who,page,target)+';wait 6;labels explanation')
        body=' '.join(labels(who,'explanation'))
        assert 'fresh lake or cutlass perch' in body and 'usual price while the weir holds' in body,(who,body)
        if who=='final-active':
            book=pick(who,'explanation','[Book Concord (45 drams, one day)]')
            state=keys(who,'tap '+book+';wait 0.5;tap Escape;tap F5;wait 0.4;quit')
            assert 'drams=3\n' in state and 'Concord repair booked' in state, state[:500]
            run('archive','final-booked')
        else:keys(who,'tap Escape;quit')
    else:
        state=keys(who,'tap '+pick(who,page,'Trade')+';wait 0.3;tap Tab;rep 10 Down;wait 0.3;labels selected')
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
