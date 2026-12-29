set -eu
python3 -u passage.py east-cut world >east-cut.log 2>&1
python3 -u passage.py pack-cut pack >pack-cut.log 2>&1
python3 -u passage.py second-cut finish east-cut-saved >second-cut.log 2>&1
python3 -u passage.py stepped-in through second-cut-saved >stepped-in.log 2>&1
python3 -u passage.py backed-out cancel >backed-out.log 2>&1
python3 -u choices.py lit-vines fire >lit-vines.log 2>&1
python3 -u -c "from bump import bump;bump('forced')" >forced.log 2>&1
python3 -u release-copy.py >copy.log 2>&1
