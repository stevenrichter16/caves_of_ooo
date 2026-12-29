from field import *
for b in entities(read(Path(sys.argv[1])), 'Provisioner'):print(b[0],b[2],b[1])
