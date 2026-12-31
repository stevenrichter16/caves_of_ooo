"""Build the isolated scene checks on the normal Sodden recorder. Never time these takes."""
from pathlib import Path
from subprocess import check_call
import shutil, sys

if len(sys.argv)!=3: sys.exit("diagnose.py COMMIT DISPOSABLE_CLONE")
here=Path(__file__).resolve().parent
project=Path(sys.argv[2]).resolve()
check_call([sys.executable, "-B", here.parent/'stage.py', sys.argv[1],project])
src=project/'Assets/Scripts'
shutil.copyfile(here/'Diagnosis.cs',src/'SoddenDiagnosis.cs')
film=src/'BeatingFilm.cs'
s=film.read_text()

def change(old,new):
    global s
    if s.count(old)!=1: raise RuntimeError('Unexpected staging point '+old)
    s=s.replace(old,new)

change('PrepareSoddenWalk(zone,t);','PrepareSoddenWalk(zone,t); PrepareReview(zone,t);')
change("'_' or '-' or 'p'", "'n' or 'a' or 'b' or 'f' or '_' or '-' or 'p'")
change('if(due) Operate(key);','if(due && !ReviewCommand(t,key)) Operate(key);')
change('SoddenClock.Check(t.Name,i,length);','SoddenClock.Check(t.Name,i,length); ReviewFrame(t,zone,c,i,key,due);')
film.write_text(s)
