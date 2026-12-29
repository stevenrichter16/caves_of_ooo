set -eu
python3 -u after.py surface-c c film > surface-c.log 2>&1
python3 -u after.py surface-pack pack film > surface-pack.log 2>&1
python3 -u after.py body-c c deep > body-c.log 2>&1
python3 -u seep-resume.py surface-next surface-pack-after > surface-next.log 2>&1
python3 -u seep-resume.py deep-next body-c-after > deep-next.log 2>&1
python3 -u seep-resume.py leave-tar walk-tar-beside > leave-tar.log 2>&1
python3 -u release-copy.py >copy.log 2>&1
