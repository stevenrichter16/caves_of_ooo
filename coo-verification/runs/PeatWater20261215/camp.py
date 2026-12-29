from wet import *
bank='../SplitRinse20261215/release-kept-bank'
def items(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];c=a['cells'][pid];cells=a['cells']
 q=sorted((i,bp,'carried' if f(b,'InInventory')==pid else cells.get(token)) for token,(i,bp,b) in a['entries'].items() if (b'PackableFixturePart' in b or 'Camp' in bp or 'Pump' in bp or 'Awning' in bp) and (f(b,'InInventory')==pid or token in cells and max(abs(c[0]-cells[token][0]),abs(c[1]-cells[token][1]))<6))
 print(src,a['metadata']['Turn'],c,q,flush=True);return (a['metadata']['Turn'],c,q)
def trycamp(w,src):
 items(src);start(w,src)
 try:
  rows=n.cm(w,'Period','menu');row(w,rows,'make camp','preview');n.pick(w,rows,'make camp');game(w);log(w);capturetext(w,'result');n.archive(w,w+'-placed');items(w+'-placed')
 finally:n.step(w,'quit')
if __name__=='__main__':trycamp('initial',bank)
