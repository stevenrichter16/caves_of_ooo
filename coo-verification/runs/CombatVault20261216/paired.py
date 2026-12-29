from contact import *
def play(prefix,k):
 spec={'hands':('auto','Handwear'), 'other':('cancel','Handwear'), 'feet':('frog','Feet'), 'left':('manual','Hand'), 'fist':('pack','Handwear')}
 base,target=spec[k]
 key='padstep 1 0' if k=='other' else 'tap Numpad6'
 w=prefix+'-'+k
 z=hit(w,base,'contact-seed '+target+';wait .26;'+key,True)
 print((r/w/'roll.txt').read_text(),flush=True)
 assert mode(z)=='Normal',mode(z)
if __name__=='__main__':
 prefix=sys.argv[1];ks=sys.argv[2:]
 for k in ks:play(prefix,k)
