import shutil
N='/Users/steven/coo-verification/clone'; S='/private/tmp/claude-501/-Users-steven-caves-of-ooo/25f5aada-b900-417a-98cd-2a1d350c09e5/scratchpad/d1/src'
for f in ('PlayerGrammar.cs','PlayerGrammar.cs.meta'): shutil.copy(f'{S}/{f}', f'{N}/Assets/Scripts/Gameplay/Events/{f}')
p=f'{N}/Assets/Scripts/Gameplay/Events/MessageLog.cs'; s=open(p).read()
old='''        public static void Add(string message)
        {
            Messages.Add(message);'''
assert s.count(old)==1
s=s.replace(old,'''        public static void Add(string message)
        {
            // D.1 (Docs/DAY-TO-DAY.md): a message about the player reads in the second person.
            message = PlayerGrammar.Normalize(message);
            Messages.Add(message);''')
open(p,'w').write(s); print('D.1 applied')
