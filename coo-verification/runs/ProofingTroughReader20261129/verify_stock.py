from play_helpers import *
from start import start
from wild import stop

if __name__=='__main__':
    try:
        start('fork-stock','stock-fork','Overworld.14.9.0')
        v=call('stock-state','stock-observed')
        assert v['actualStock']=='12515' and v['listedInStock'] and v['stockHolder']=='12510',v
        assert v['tick']==2100 and v['purse']==3 and v['merchantAt']==[20,7],v
        assert v['price']>v['purse'],v
        # A saved ordinary merchant and live pricing function, with no deal staged.
        print(json.dumps({k:v[k] for k in ('zone','merchant','merchantAt','actualStock','price','purse','tick','hp')}),flush=True)
    finally:
        stop()
