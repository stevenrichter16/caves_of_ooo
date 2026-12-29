from steps import *
def view(w):return state(w).splitlines()[0]
def last(w):return (r/w/'pantry.txt').read_text().splitlines()[-1]
def checked(w,label):
 s=last(w)
 print(label, view(w), state(w).splitlines()[1],s.split(' box=')[-1],flush=True)
 return s
def perform(w,items):play(w,items)
def full(w):
 perform(w,['start=stocked','heavy=pantry full','look=D,fire','select=fire,cook,choices'])
 start1=checked(w,'before')
 assert '20/20' in start1 and 'LakePerchx2' in start1
 capture(w,'full-choices')
 perform(w,['cancel=tap Escape'])
 assert last(w)==start1
 if view(w)=='input=WorldActionMenuOpen':
  perform(w,['back=tap Escape'])
 assert view(w)=='input=Normal' and last(w)==start1
 perform(w,['look=D,again','select=again,cook,selected','cooked=pad South'])
 s=checked(w,'paid')
 assert s.startswith('4300 ') and s.split(' holds=')[0].split(' pos=')[-1]==start1.split(' holds=')[0].split(' pos=')[-1]
 assert s.endswith('holds=17598-LakePerchx1,17599-RoastedLakePerchx1'),s
 perform(w,['save='+w+'-done','look=A,atbox','inside=pad South'])
 capture(w,'after-cook')
 perform(w,['quit'])
def nextone(w,src):
 perform(w,['start='+src,'present=wait .2','look=A,west','select=west,open,found'])
 s=checked(w,'continued')
 assert s.startswith('4300 ') and s.endswith('holds=17598-LakePerchx1,17599-RoastedLakePerchx1')
 perform(w,['out=tap Escape','look=A,revisit','focus=tap Down'])
 capture(w,'from-box')
 perform(w,['repeat=cook-click cook [lake perch'])
 s=checked(w,'second')
 assert s.startswith('4310 ') and s.endswith('holds=17599-RoastedLakePerchx2')
 perform(w,['save='+w+'-done','quit'])
def checkmerge(w,src):
 perform(w,['start='+src,'present=wait .25','look=A,west','select=west,open,found'])
 s=checked(w,'merged after continue')
 assert s.startswith('4310 ') and s.endswith('holds=17599-RoastedLakePerchx2')
 capture(w,'reloaded-stack')
 perform(w,['quit'])
def split(w):
 perform(w,['start=split-fish','stand=wait .2','look=D,fire','select=fire,cook,options'])
 capture(w,'carried-or-stored')
 labels=(r/w/'options.labels.txt').read_text()
 assert 'camp box' in labels and 'lake perch\nx1 · pack' in labels,labels
 perform(w,['own=tap C'])
 s=checked(w,'carried')
 assert s.startswith('4310 ') and 'RoastedLakePerchx1 box=' in s and s.endswith('holds=17598-LakePerchx1')
 perform(w,['save='+w+'-done','quit'])
def walk(w):
 perform(w,['start=all-stored','stride=tap S','look=Numpad9,hearth'])
 checked(w,'moved')
if __name__=='__main__':
 tag=sys.argv[1]
 full(tag)
 nextone(tag+'2',tag+'-done')
 checkmerge(tag+'3',tag+'2-done')
 split(tag+'4')
 walk(tag+'5')
