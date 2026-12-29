from provision import *
def get():
 w='oil-trip';n.step(w,'tap Right;wait 0.2');print(n.snap(w,'two-lamp')[-9:],flush=True);n.step(w,'tap Y;wait 0.3');close(w)
 papers(w);n.archive(w,'got-recipe');rows=merchant(w,'52895');buy(w,'ward oil','prepared');n.archive(w,'paid-both');n.step(w,'quit')
if __name__=='__main__':get()
