from verify_proofing import *

if __name__=='__main__':
    try:
        start('fork-proofed','unpick-fork',ZONE)
        before=call('proofing-state','unpick-before')
        assert before['tick']==2370 and before['cap']==CAP and before['proof']=={'Kind':'cold','Amount':25}
        assert item(before,FLASK)['volume']==0 and item(before,CLAY)['count']==24
        cmd='UnpickGarment|'+CAP
        menu=aims(work(39,10),TROUGH,cmd)
        assert menu['target']==TROUGH and any(r['Command']==cmd and not r['IsDisabled'] for r in menu['rows']),menu
        keys('X')
        view=call('read-ui','unpick-overview')
        use=section(view,'How to use')['Text']
        assert 'Right now you can: unpick a proofing' in use and 'Not now: proof a garment' in use,use
        keys('Tab')
        detail=call('read-ui','unpick-details')
        notes=section(detail,'Use notes')
        assert notes['DetailsOnly'] and 'get no materials back' in notes['Text'] and 'contents and fuel' not in notes['Text']
        snap('02-trough-details')
        keys('Escape')
        assert call('read-ui','unpick-restored')==view
        back_out()
        assert call('proofing-state')==before,"Reading must leave the workshop untouched"
        menu=aims(work(39,10),TROUGH,cmd)
        acted=choose(menu,cmd)
        assert 'nothing is returned' in acted['Hint'],acted
        back_out()
        after=call('proofing-state','unpick-after')
        assert after['tick']==2380 and after['cap']==CAP and after['proof'] is None
        assert after['cold']==before['cold']-25 and item(after,FLASK)==item(before,FLASK)
        assert item(after,CLAY)==item(before,CLAY) and item(after,LICHEN)==item(before,LICHEN)
        print('Unpicking removed only lasting cold proofing and refunded nothing.',flush=True)
    finally:
        stop()
