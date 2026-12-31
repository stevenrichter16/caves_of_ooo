"""Stage a film of the real six-zone trek. Never use this player for timing."""
from pathlib import Path
from subprocess import check_call
import sys

if len(sys.argv)!=3:
    sys.exit("continuous.py COMMIT DISPOSABLE_CLONE")
project=Path(sys.argv[2]).resolve()
check_call([sys.executable, '-B', Path(__file__).with_name('stage.py'),sys.argv[1],project])
src=project/'Assets/Scripts'
film=src/'BeatingFilm.cs'
trek=src/'BeatingTrek.cs'


def edit(file, before, after, count=1):
    text=file.read_text()
    if text.count(before)!=count:
        raise ValueError(f'Unexpected staged source in {file} at {before}')
    file.write_text(text.replace(before,after))


# Keep the seam audit and the normal one-room camera unchanged. This extra
# player adds a separate entry point for a filmed trek. Sample each frame,
# including a bump, drink, hit stop or a notification at an address change.
edit(film,'                if(Option("TREK")=="1")','''                if(Option("CROSSING")=="1")
                {
                    if(!film || rate!=60 || !Survey || all || takes.Count!=1 ||
                       Option("TREK")=="1" || t.Spacing*rate%Fps!=0 || t.Hold*rate%Fps!=0)
                        throw new InvalidOperationException("A crossing needs one full-sight film at 60 Hz");
                    yield return Crossing(t,rate);
                }
                else if(Option("TREK")=="1")''')
text=trek.read_text()
source=text[text.index('    IEnumerator Trek('):text.rindex('}')].rstrip()
trek.write_text(text[:text.rindex('}')]+ '\n'+source.replace(
    'IEnumerator Trek(BeatingRun.Take t)','IEnumerator Crossing(BeatingRun.Take t,int rate)')+'\n}\n')

# Derive from the installed trek, so the actual loadout, collisions, supply
# rules, controls and synchronization follow the exact ordinary audit.
original, journey=trek.read_text().split('    IEnumerator Crossing(')
def insert(before,after,count=1):
    global journey
    if journey.count(before)!=count:
        raise ValueError(before)
    journey=journey.replace(before,after)

insert('        int frame=0;',r'''        int frame=0, shown=0;
        int hold=t.Hold*rate/Fps, spacing=t.Spacing*rate/Fps;
        using var movie=new Recording(FileAt(t.Name),rate);
        using var frames=new StreamWriter(FileAt(t.Name+"-movie.tsv"));
        frames.WriteLine("frame\tcommand\tzone\tx\ty\tlevel\ttick\tseason\train\tcamera\txWorld\tyWorld\tscreen\thp\taction\tfacing\tequipped");
        void Expose(char key,int action,bool last=false)
        {
            VerifyArtView(input.CurrentZone,t.Name);
            SoddenClock.Check(t.Name,shown,last?shown+1:-1);
            frames.WriteLine($"{shown}\t{key}\t{BeatingRun.CameraMark(input)}\t{hp.Value}\t{action}\t{SoddenCell.Traveler(player)}");
            movie.Frame(null);
            shown++;
        }''')
insert('for (int i=0;i<t.Hold;i++)','for (int i=0;i<hold;i++)',2)
intro='''            Press(i==2?Key.F5:Key.None);
            yield return null;'''
if journey.count(intro)!=2:
    raise ValueError('Expected an opening and closing checkpoint')
journey=journey.replace(intro,intro+'''
            yield return end;
            Expose(i==2?'[':'-',-1);''',1)
end=journey.rindex(intro)+len(intro)
journey=journey[:end]+'''
            yield return end;
            Expose(i==2?'[':'-',t.Keys.Length,i+1==hold);'''+journey[end:]
insert('            if (held>0) yield return new WaitForSecondsRealtime(.20f);','''            if (held>0)
                for(int wait=0;wait<rate/5;wait++)
                {
                    Press(Key.None);
                    yield return null;
                    yield return end;
                    Expose('-',i);
                }''')
insert('for(int k=0;k<t.Spacing;k++)','for(int k=0;k<spacing;k++)')
insert('                if(Survey) VerifyArtView(zone,t.Name);\n','')
anchor='                if (zone!=place && k==0) BeatingRun.Synchronize(input);'
insert(anchor,anchor+'''
                Expose(k==0?action:'-',i);''')
trek.write_text(original+'    IEnumerator Crossing('+journey)
