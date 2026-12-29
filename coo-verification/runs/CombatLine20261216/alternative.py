from ref import *
def compare(w):
 start(w,caught)
 try:
  shot(w,'tap Digit2;wait 0.2;tap Escape','cancel')
  st=shot(w,'tap Digit2;wait 0.22;tap W;wait 0.64','ability')
  print(rows(st))
  if st.startswith('input=Normal\n') and 'hp=0 ' not in st:n.archive(w,w+'-end')
 finally:n.step(w,'quit')
if __name__=='__main__':compare('skill')
