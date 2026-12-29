from natural import *
def trial(w,model,src='firstwalk-approach'):
 start(w,src)
 try:
  a=shot(w,'setup','ceiling '+model+';wait .28')
  assert 'at=21,3 ' in a
  b=shot(w,'first','tap W;wait .43;observe-ceiling')
  assert 'at=21,2 ' in b
  print((r/w/'ceiling.txt').read_text(),flush=True)
  if b.startswith('input=Normal'):
   n.archive(w,w+'-first')
   shot(w,'reply','tap F2;wait .29')
   capture(w,'report')
 finally:n.step(w,'quit')
if __name__=='__main__':
 for m in sys.argv[2:]:trial(sys.argv[1]+'-'+m,m)
