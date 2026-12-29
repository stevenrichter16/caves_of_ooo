from verify import *
def compare(w,src,kind):
 beside(w,src,kind,True)
 text=(r/w/'warning.labels.txt').read_text()
 assert 'standing' not in text
 assert receipt(w+'-beside')==receipt(w+'-back')
 assert receipt(w+'-paid')[1]==receipt(w+'-beside')[1] and len(receipt(w+'-paid')[-1])<len(receipt(w+'-beside')[-1])
if __name__=='__main__':compare('underground','../StumpFoundingTrust20261214/ascent-one','GlowQuartzVein')
