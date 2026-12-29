from quiet import *
from helpers import open_food
from stairs import take
def main():
 w='shallow-cache';start(w,'paid-both');open_food(w,'healing tonic');n.cmd(r/'play.py','pick',w,'drink');close(w);log(w)
 travel(w,1,5);n.archive(w,'shallow-surface');take(w,False,'Overworld.11.15.1','upper-ore')
 d=approach(w,'45841');rows=n.cm(w,d,'ore-cache');print('cache',rows,flush=True)
if __name__=='__main__':main()
