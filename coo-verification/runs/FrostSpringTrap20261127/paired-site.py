from play import *

def site():
    p=call('current')
    g=call('grid')
    for dx,dy,key in DIRECTIONS[:4]:
        x,y=p['x']+dx,p['y']+dy
        if x<0 or y<0 or y>=len(g['rows']) or x>=len(g['rows'][0]) or g['rows'][y][x]!='.':
            continue
        d=probe(x,y,'dry-candidate-'+key)
        tile=d['target']
        if not tile['visible'] or not tile['passable'] or len(tile['contents'])!=1 or tile['ice'] or tile['water']:
            continue
        result={'x':x,'y':y,'key':key,'zone':p['zone'],'fromX':p['x'],'fromY':p['y']}
        (ROOT/'paired-site.json').write_text(json.dumps(result)+'\n')
        return result
    raise RuntimeError('No empty visible uncoated tile beside the field position')
if __name__=='__main__': print(site(),flush=True)
