from compare import archive, production, state, start, stop

try:
    start('fork-covered','covered-fork','Overworld.19.7.0')
    clay,oils=production('covered')
    print('Matching production checkpoint',clay,oils,state()['tick'],flush=True)
finally:
    stop()
