from make import *
def detail(w):
 n.step(w,'tap I;rep 4 Tab;tap P;wait 0.25')
 rows=n.snap(w,'recipe-categories');print(rows[8:37],flush=True)
def main():
 w='recipe-list';start(w,'at-still');detail(w)
if __name__=='__main__':main()
