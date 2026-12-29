from pathlib import Path
import sys
t,u=map(Path,sys.argv[1:])
s=t.read_text();a='''        public Entity ProcessUntilPlayerTurn()
        {
            using (PerformanceMarkers.Turns.ProcessUntilPlayerTurn.Auto())'''
b='''        public Entity ProcessUntilPlayerTurn() => ProcessUntilInput(out _);

        // Damage at Begin can wake the player before a veto. Let the input
        // boundary know whether a blocked player turn actually ended.
        internal Entity ProcessUntilInput(out bool spentBlockedTurn)
        {
            spentBlockedTurn = false;
            using (PerformanceMarkers.Turns.ProcessUntilPlayerTurn.Auto())'''
assert s.count(a)==1 and s.count('                            playerAlreadyBlocked = true;')==1
t.write_text(s.replace(a,b).replace('                            playerAlreadyBlocked = true;', '''                            playerAlreadyBlocked = true;
                            spentBlockedTurn = true;'''))
s=u.read_text()
a='''                paidTurns?.ProcessUntilPlayerTurn();'''
b='''                if (resumeBlocked)
                {
                    paidTurns.ProcessUntilInput(out bool spentBlockedTurn);
                    if (!spentBlockedTurn) return healthy;
                }
                else paidTurns?.ProcessUntilPlayerTurn();'''
assert s.count(a)==1
u.write_text(s.replace(a,b))
