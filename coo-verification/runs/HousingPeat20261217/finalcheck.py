from finished import *
from worktest import summary
def warning():
 w='spares';openat(w,'mixed')
 openplan(w,how='key');a=outcome(w,'warning')
 assert any("loaded box" in i for i in a),a[-15:]
 a=outcome(w,'spare','tap Tab')
 assert not any("loaded box" in i for i in a)
 leave(w);rest(w,'spare-bags')
def check():
 w='receipts';openat(w,'bought-pair')
 openplan(w,how='key');a=outcome(w,'bought')
 assert any('My sketch' in i for i in a),a[-15:]
 leave(w);rest(w,'lots-checked')
 x=summary('lots-checked'); assert x==summary('bought-pair')
 assert x['player']['drams']==158 and x['seller']['drams']==663
 assert {i for i,item in x['player']['held'].items() if item[0]=='CampBox'}=={'17713','17689'}
 assert x['seller']['held']['17690'][0]=='CampBox'
 assert summary('sill-no-buy')==summary('counter')
 print('Shop stock, purchased goods and money matched across Continue.')
if __name__=='__main__':warning();check()
