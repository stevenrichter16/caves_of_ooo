from browse import *
def meet(w,src):
 start(w,src)
 a=read(n.cur);s='stillleaf-archive:searcher'
 print('location',a['metadata']['ActiveZoneID'],'knowledge',[(k,k.encode() in a['player']) for k in ['KnowsThreeEndings','KeepMemoryMarbleGiven','CurationBriefing']],flush=True)
 d=approach(w,s);n.archive(w,w+'-door');rows=n.chat(w,d,'hollin')
 print(rows,flush=True);capture(w,'first-greeting');n.step(w,'tap Escape;wait 0.2;quit')
if __name__=='__main__':meet('prior-hollin','../QuillholdNoteDose20261213/dose-isolated-save')
