from onsets import *
for i in range(2,7):
 label='survivor-'+str(i)
 exec(open('onsets.py').read().split("if __name__")[0].replace("'survivor'",repr(label)))
 living()
 if (r/label/'living-wound.png').exists():break
