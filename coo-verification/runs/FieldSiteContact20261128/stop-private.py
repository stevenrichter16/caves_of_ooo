from play_helpers import *
print(call('stop',sys.argv[1]))
await_ready(lambda s:not s['playing'] and s['root'] is None,45)
