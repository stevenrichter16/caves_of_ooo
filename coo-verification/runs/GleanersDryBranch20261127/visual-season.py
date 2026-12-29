from branch_flow import *

fork('BoughtHatchet')
try:
    s=note('visual-branch-start')
    assert s['zone']=='Overworld.13.7.0' and s['tick']==380 and s['drams']==22
    travel_map(41,13,'visual-return')
    walk(43,9,'visual-approach')
    a=note('visual-dry-first',Raining=False)
    candidate=call('visual-marker','visual-dry-first-paint')
    assert candidate['visible'] and candidate['glyph']=='=',candidate
    snap('dry-world-marker')
    wait_to(1190)
    if call('visual-marker','visual-dry-boundary-paint')['visible']:
        snap('dry-world-marker')
    wait_to(1200)
    r=note('visual-rain',Raining=True)
    final=call('visual-marker','visual-rain-paint')
    assert final['visible'] and final['glyph']=='_' and final['source']==candidate['source'],final
    snap('rain-world-marker')
finally:
    leave('visual-branch')
