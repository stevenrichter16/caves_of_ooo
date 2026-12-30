namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // A single bed of lighter rock crosses an old fracture. The cut is
        // at x=16, never through either outline. Both halves stand alone.
        internal void Fracture(bool standing)
        {
            Clear();
            if (!standing)
            {
                Plane(Basalt,0,20,3,15,11,10,15,10,14,15,11,18,14,20,11,22,3,22,0,21);
                Plane(Iron,1,20,4,15,14,11,13,15,6,21);
                Plane(Rust,2,18,5,15,14,11,13,13,4,18);
                Plane(Sun,3,16,11,10,14,11,9,14);
                Line(3,15,11,10,Flame);Row(10,10,5,Rim);
                Line(4,19,12,14,Sun);Line(5,18,12,14,Flame);
                Row(11,14,3,Rim);
                Line(6,20,11,17,Iron);P(5,19,Basalt);
                Plane(Iron,7,21,11,18,13,20,11,21);
                Row(10,19,3,Sun); P(8,20,Rust);
                P(2,20,Flame);P(1,20,Rust);
                return;
            }
            Plane(Basalt,0,20,3,14,6,5,13,1,15,1,14,7,12,10,9,13,10,17,15,19,15,21,6,22,1,21);
            Plane(Iron,1,20,6,6,14,2,12,9,7,13,8,17);
            Plane(Rust,2,17,6,6,14,2,12,7,5,14);
            Plane(Sun,3,14,6,5,14,2,9,8);
            Line(6,6,13,2,Flame); Line(6,5,13,1,Rim);P(14,1,Flame);
            Line(5,8,4,12,Flame);Line(9,8,13,5,Rust);
            Line(4,14,12,9,Basalt);
            Line(3,13,12,8,Flame);Line(4,12,8,10,Rim);
            Line(6,15,12,10,Iron);Line(1,19,6,16,Rust);
            Plane(Iron,4,21,9,17,14,20,11,21);
            Line(5,20,9,17,Rust);Row(7,18,3,Sun);
            Row(12,20,3,Rust);P(12,19,Sun);P(2,20,Iron);
        }
    }
}
