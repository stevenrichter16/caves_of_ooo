#!/bin/bash
set -eu
r=$(dirname "$0")
ulimit -n 16384
DYLD_INSERT_LIBRARIES=/Users/steven/caves-of-ooo/Tools/PlayHarness/nohid.dylib /Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testFilter "$2" -testResults "$r/$1.xml" -logFile "$r/$1.log" >/dev/null 2>&1 || :
python3 Tools/CloneVerification/summarize.py "$r/$1.xml"
