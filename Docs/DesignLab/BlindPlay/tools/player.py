#!/usr/bin/env python3
"""Give a player one ordinary key and frame at a time. Never open a game save."""
import argparse
from datetime import datetime, timezone
from pathlib import Path
import re
import fcntl
import os
import subprocess
import sys

parser=argparse.ArgumentParser()
parser.add_argument('attempt')
parser.add_argument('command',choices=['see','press','note','notebook'])
parser.add_argument('args',nargs='*')
parser.add_argument('--before',help='A short first-person observation or prediction to append before the input')
parser.add_argument('--keep',help='A short label for a screenshot to retain')
parser.add_argument('--from-frame', help='Apply one selected chord only if this is still the latest observed game frame')
options=parser.parse_args()
if not re.fullmatch(r'[0-9]{4,8}',options.attempt):parser.error('Use the current attempt ID.')
tools_dir=Path(__file__).resolve().parent
work=Path('/Users/steven/coo-verification/blind-level20')/'attempts'/options.attempt
binding=work/'publication-folder.txt'
run=Path(binding.read_text().strip()).resolve()
if 'Docs/DesignLab/BlindPlay/runs/' not in run.as_posix() or not (run/'JOURNAL.txt').is_file():raise ValueError('Unknown journal folder')
stamp=datetime.now(timezone.utc)
def write_line(file,body):
 with (run/file).open('a',encoding='utf-8') as f:f.write('\n'+stamp.strftime('%Y-%m-%d %H:%M:%S UTC')+' | '+body.strip()+'\n')
if options.command in ('note','notebook'):
 if not options.args:parser.error('Supply your field note.')
 write_line('NOTEBOOK.txt' if options.command=='notebook' else 'JOURNAL.txt',' '.join(options.args))
 print('Recorded.');sys.exit()
# A second client cannot queue a choice behind one whose result it has never seen.
guard = (work / 'player-input.lock').open('a')
try:
 fcntl.flock(guard, fcntl.LOCK_EX | fcntl.LOCK_NB)
except BlockingIOError:
 raise SystemExit('A game input is in flight. Wait for its resulting frame.')
ledger = work / 'player-inputs.tsv'
uncertain = work / 'inspect-before-input'
if options.command == 'press':
 if uncertain.exists():
  raise SystemExit('Inspect the current game with see before selecting another input.')
 if options.from_frame:
  rows = ledger.read_text().splitlines() if ledger.exists() else []
  if not rows or rows[-1].split('\t')[-1] != options.from_frame:
   raise SystemExit('That frame has been superseded. Inspect the current view before choosing.')
 modifiers = {'LeftShift', 'RightShift', 'LeftControl', 'RightControl', 'LeftAlt', 'RightAlt'}
 if not 1 <= len(options.args) <= 3 or not all(key in modifiers for key in options.args[:-1]):
  parser.error('Choose one game key with optional modifiers.')
 uncertain.touch()
if options.before:write_line('JOURNAL.txt',options.before)
args=[sys.executable,str(tools_dir/'drive.py'),'press' if options.command=='press' else 'frame',options.attempt]+options.args
s=subprocess.run(args,text=True,capture_output=True)
if s.returncode:
 # drive distinguishes an unclaimed request it withdrew from one Unity already claimed.
 print(s.stderr.strip(), file=sys.stderr)
 raise SystemExit('No new frame was confirmed. Use see and inspect the result before choosing again.')
img=Path(s.stdout.strip()).resolve()
if img.parent!=work/'frames' or img.suffix!='.png':raise ValueError('Unexpected frame location.')
with (work/'player-inputs.tsv').open('a') as f:f.write(stamp.isoformat()+'\t'+options.command+'\t'+'+'.join(options.args)+'\t'+img.name+'\n')
uncertain.unlink(missing_ok=True)
if options.keep:
 slug=re.sub(r'[^a-z0-9-]+','-',options.keep.lower()).strip('-')[:48]
 if not slug:raise ValueError('Screenshot label is empty')
 name=stamp.strftime('%H%M%S-%f')+'-'+slug+'.png'
 (run/'media'/name).write_bytes(img.read_bytes())
 write_line('MEDIA.txt','media/'+name+' | '+options.keep)
print(img)
