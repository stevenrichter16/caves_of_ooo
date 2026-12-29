from verifyrope import *
source='../ScraperChoice20261215/spent'
def visit(w):
 start(w,source)
 try:
  watch(w);rows=look(w,'Numpad9','ash')
  if any('pour' in s.lower() for s in rows):n.pick(w,rows,'pour');print('choices',capturetext(w,'pour')[:622])
  game(w);pack(w);print([s for s in inventory_rows(w) if 'flask' in s or 'water' in s]);select(w,'liquid flask');print('flask options',itemopts(w)[:21]);game(w)
  rows=look(w,'A','west');game(w);n.archive(w,w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':visit(sys.argv[1])
