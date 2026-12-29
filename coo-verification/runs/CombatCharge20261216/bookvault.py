from proofs import *
with session('history-view','live-strike-save') as j:
 before=act(j,'wait .18;vault','before')
 assert 'at=41,12 tick=3840 hp=26' in before
 log=act(j,'tap F2;wait .33','history')
 assert mode(log)=='LogHistoryOpen'
 capture(j,'landing')
 assert 'You land but cannot strike' in (r/j/'landing.labels.txt').read_text()
 after=act(j,'tap Escape;wait .21;vault','back')
 assert mode(after)=='Normal' and frame(before)==frame(after)
 assert len(set((r/j/'vault.txt').read_text().splitlines()))==1
