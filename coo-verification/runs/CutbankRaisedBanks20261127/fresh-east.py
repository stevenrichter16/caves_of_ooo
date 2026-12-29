from routes import *
start('start-east')
original=json.loads((ROOT/'dry-east-fork.json').read_text())['data']['result']
r=current('fresh-east',zone=original['zone'],tick=original['tick'],x=60,y=12,hp=original['hp'],effects=original['effects'])
assert r['contents']==original['contents'],r
call('stop','fresh-cleanup')
