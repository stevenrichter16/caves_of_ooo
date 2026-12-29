from baseline import *
def check(src, locked, in_bag):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];lookup={i:(k,bp,b) for k,(i,bp,b) in a['entries'].items()}
 k,_,chest=lookup['55505'];bag,_,body=lookup['78577'];assert f(body,'InInventory')==pid
 field=a['string']('IsLocked');at=chest.index(field)+len(field);assert chest[at]==int(locked)
 assert f(lookup['11460'][2],'InInventory')==(bag if in_bag else pid)
 assert f(lookup['78578'][2],'InInventory')==bag
 summary=(a['metadata']['Turn'],a['metadata']['HPSummary'],f(a['player'],'Drams'),a['cells'][pid],a['cells'][k],sorted((i,bp) for i,bp,b in a['entries'].values() if f(b,'InInventory')==k))
 print(src,'locked=',locked,'key in bag=',in_bag,summary,flush=True);return summary
def verify():
 baseline=check('iron-box-doorstep',True,True)
 assert baseline==check('bag-key-attempt',True,True)==check('withdrawn-key-unlocked',False,False)
 w='key-direct';start(w,'iron-box-doorstep');menu=n.cm(w,'Numpad9','locked');assert 'unlock' in ' '.join(menu).lower();n.pick(w,menu,'unlock');assert 'You unlock the iron strongbox.' in state(w),state(w)[:600]
 game(w);n.archive(w,'stored-key-unlocked');assert check('stored-key-unlocked',False,True)==baseline
 menu=n.cm(w,'Numpad9','unlocked');print(menu,flush=True);assert not any(s.strip().lower()=='unlock' for s in menu);assert any('open' in s.lower() for s in menu)
 n.pick(w,menu,'open');print(n.snap(w,'open-box')[-30:],flush=True);capture(w,'open-strongbox');game(w);n.step(w,'quit')
 w='key-continued';start(w,'stored-key-unlocked');menu=n.cm(w,'Numpad9','unlocked-after-continue');assert 'open' in [s.strip().lower() for s in menu],menu;game(w)
 pack(w);choose_category(w,'Containers');select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents');print(inventory_rows(w),flush=True);assert any('spare iron key' in row for row in inventory_rows(w))
 capture(w,'key-in-satchel');game(w);n.archive(w,'stored-key-reloaded');assert check('stored-key-reloaded',False,True)==baseline;n.step(w,'quit')
if __name__=='__main__':verify()
