from replay import *
def begin(run,source='water-box'):
 start(run,'../CampChestCooking20261216/'+source)
 n.step(run,'pantry')
def see(run,name,commands=''):
 if commands:n.step(run,commands+';wait .28;pantry')
 lines=n.snap(run,name)
 (r/run/(name+'.txt')).write_text(state(run))
 print(name,oset(run),water(run),[l for l in lines if any(word in l.lower() for word in ['fill','transfer','water','turn.'])][:6],flush=True)
 return lines
def oset(run):
 return next((s for s in state(run).splitlines() if s.startswith('zone=')),'?')
def water(run):
 return [s.split(' ',1)[1].strip() for s in (r/run/'liquids.txt').read_text().strip().splitlines()[-2:]]
if __name__=='__main__':
 w='first-c'
 begin(w)
 see(w,'west','pantry full;tap C;tap A')
