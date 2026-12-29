python3 -u passage.py backed-out cancel >backed-out.log 2>&1
python3 -u choices.py lit-vines fire >lit-vines.log 2>&1
python3 -u -c "from bump import bump;bump('forced')" >forced.log 2>&1
python3 -u release-copy.py >copy.log 2>&1
