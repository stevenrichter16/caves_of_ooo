namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // The direction of abrasion is shared across the family. Rotate
        // the planes and fracture line, not the direction of sunlight.
        // Keep the dry root visible between low tufts. Broad straw and
        // a few short barbs carry the hot light without a crown of sparks.
        void Blade(int root,int elbow,int y,int tip,int end,bool light)
        {
            Line(root,20,elbow,y,Iron);
            Line(elbow,y,tip,end,Iron);
            Line(root-1,20,elbow-1,y,light?0xc77836:0x985135);
            Line(elbow-1,y,tip-1,end,light?0xf3ae4b:0xd4883f);
            if(light)
            {
                Line(elbow-1,y-1,tip-1,end-1,0xffd77d);
                P(tip,end-1,0xffea9a);
                P(elbow-2,y-2,0xeaa445);
            }
        }

        void Fan(int pose)
        {
            int root=pose switch { 1=>8,3=>4,6=>5,7=>9,9=>5,10=>8,11=>7,_=>6 };
            Row(root-3,21,8,0x783d3b);
            Row(root-1,20,6,Basalt);
            switch(pose)
            {
                case 1:
                case 6:
                    // Tall brush has a bare kink before the trailing tuft.
                    if (pose==1)
                    {
                        Blade(root,7,17,4,13,true);
                        Blade(root+2,11,13,13,12,false);
                        Blade(root+1,10,12,9,8,true);
                        Line(10,16,14,13,Flame);
                        P(13,12,Flax);
                        break;
                    }
                    Blade(root,5,15,3,14,false);
                    Blade(root,8,11,6,4,true);
                    Blade(root+2,10,10,13,8,false);
                    Blade(root+2,12,16,15,16,true);
                    Blade(root,5,12,3,10,true);
                    Row(7,9,3,Tallow);P(6,7,Flax);
                    Blade(6,8,10,11,4,true);
                    break;
                case 3:
                case 10:
                    // Prostrate, with a pale fan blown over to one side.
                    Blade(root+1,5,17,2,16,false);
                    Blade(root+2,10,15,14,13,true);
                    Blade(root+1,9,17,15,16,false);
                    Blade(root,6,15,9,13,pose==3);
                    Blade(root,3,16,3,14,true);
                    if(pose==10) Blade(root,10,12,11,9,false);
                    break;
                case 4:
                case 7:
                case 11:
                    // Swept in a long, curved pennant with two broken
                    // awns. Root offset and remaining tips vary by clump.
                    if (pose==4)
                    {
                        Blade(root+2,10,15,12,15,false);
                        Blade(root+1,6,13,3,11,true);
                        Blade(root,5,17,2,16,false);
                        Line(5,19,2,17,Tallow);
                        break;
                    }
                    Blade(root+1,7,11,3,8,false);
                    Blade(root,4,14,2,13,true);
                    Blade(root+2,11,14,12,10,false);
                    Blade(root+3,11,12,9,7,true);
                    Blade(root+1,7,14,4,10,true);
                    if(pose==11) Blade(root,6,12,3,5,true);
                    break;
                default:
                    Blade(root+1,6,14,5,10,false);
                    Blade(root,7,15,10,11,true);
                    Blade(root+2,11,16,14,16,false);
                    Blade(root,6,17,2,15,true);
                    break;
            }
            Line(root+1,21,root-3,18,0xab5533); P(root-3,17,Flame);
            Line(root,21,root+4,19,0x7d3f34);
            Row(root+4,18,3,0xdd8e42);P(root+6,18,Flax);
            P(root,19,0xcf8040);
            P(root+2,20,Basalt);P(root,21,Basalt);
        }

        void Knuckle()
        {
            Plane(Basalt,0,19,1,14,5,9,10,7,14,8,15,13,13,20,7,22,2,21);
            Plane(Iron,1,19,3,13,10,9,14,9,14,13,11,17,11,19,5,20);
            Plane(Rust,1,17,3,13,7,11,13,9,14,11,9,15,6,16,3,19);
            Plane(Sun,1,14,5,9,10,7,13,8,9,11,5,12);
            Line(2,13,5,9,Flame);
            Line(5,9,10,7,Rim);
            Row(6,10,4,Flame);
            Line(7,16,13,13,Basalt);
            Line(8,15,12,13,Sun);
            Row(3,19,3,Iron);
            Row(12,20,3,Iron);
            P(13,19,Flame);
        }

        void WindTable()
        {
            Plane(Basalt,0,20,3,17,5,17,6,13,2,13,0,11,4,7,11,5,15,6,14,11,10,13,9,17,14,18,15,20,10,22,3,22);
            Plane(Iron,1,11,3,9,10,7,14,6,13,10,8,13,4,12);
            Plane(Rust,2,11,7,8,13,7,11,10,5,12);
            Plane(Sun,1,10,5,7,10,5,14,6,9,8,5,8);
            Line(1,10,4,7,Flame);Line(4,7,10,5,Rim);
            Row(4,9,4,Flame); P(12,6,Flame);
            Line(4,12,12,9,Iron);P(11,9,Basalt);
            Line(7,13,5,18,Iron);Line(6,15,4,18,Rust);
            Plane(Iron,1,20,5,17,8,18,10,17,13,19,9,20,7,19,4,21);
            Line(1,20,5,17,Sun);Row(5,18,3,Rust);
            Row(9,18,3,Sun);
            P(10,17,Flame); P(14,21,Iron);
        }

        void Lamina()
        {
            Plane(Basalt,0,17,2,13,6,11,15,9,12,14,8,16,14,15,15,18,11,21,1,22);
            Plane(Iron,1,17,5,15,13,11,10,15,5,18,2,19);
            Plane(Rust,1,16,4,12,14,10,10,13,3,16);
            Plane(Sun,1,15,5,11,12,10,10,11,5,13);
            Line(1,15,5,11,Flame);Line(5,11,13,9,Rim);
            Line(3,17,8,14,Iron);
            Plane(Rust,4,20,8,17,14,16,11,19);
            Line(4,20,9,17,Sun);Line(9,17,14,16,Flame);
            Row(1,21,3,Iron);P(2,20,Rust);P(12,21,Sun);
        }

        void Notch()
        {
            Plane(Basalt,0,19,1,15,5,6,7,4,9,5,7,12,13,10,15,12,14,17,11,21,2,21);
            Plane(Iron,1,19,5,8,8,6,5,14,8,14,13,11,10,16,6,19);
            Plane(Rust,1,18,5,7,8,6,5,13);
            Line(2,14,5,7,Sun);Line(5,7,7,4,Flame);
            Line(1,15,4,8,Flame);P(6,5,Rim);
            Plane(Rust,5,19,8,14,13,11,14,13,11,16);
            Line(5,18,9,14,Sun);Line(9,14,13,11,Flame);
            Line(8,18,14,15,Iron);Row(1,20,5,Iron);
            P(2,19,Sun);P(10,20,Rust);P(11,19,Flame);
        }

        void SplitFin()
        {
            Plane(Basalt,0,20,2,14,4,13,5,6,9,2,11,3,10,11,14,7,15,8,15,13,12,19,8,21,4,22);
            Plane(Iron,1,20,4,14,8,6,10,4,8,13,5,19,2,20);
            Plane(Rust,4,14,6,7,10,4,8,9);
            Plane(Sun,5,11,5,6,9,3,8,6);
            Line(5,8,6,5,Flame);Line(6,5,9,2,Rim);
            Line(5,11,7,9,Sun);P(6,10,Flame);
            Line(1,19,4,14,Sun);P(3,15,Flame);
            Plane(Iron,7,19,11,13,14,10,13,15,10,18);
            Plane(Rust,6,19,9,13,14,9,10,15);
            Line(7,16,11,11,Sun);Line(11,11,14,8,Flame);
            Row(10,20,5,Iron);Row(12,19,3,Sun);P(14,18,Rim);
            Row(2,21,3,Iron);P(4,20,Rust);
        }

        void Plough()
        {
            Plane(Basalt,0,20,1,17,4,14,2,10,5,6,11,4,15,4,14,10,11,13,12,17,14,20,9,22,3,21);
            Plane(Iron,1,19,5,13,3,10,10,8,14,6,12,11,8,14,10,18,6,20);
            Plane(Rust,4,15,6,9,14,5,12,10,8,12);
            Plane(Sun,3,10,6,6,12,4,14,5,10,7,5,11);
            Line(3,9,6,6,Flame);Line(6,6,13,4,Rim);P(14,5,Flame);
            Line(5,12,13,7,Iron);
            Line(6,14,12,10,Sun);
            Line(1,19,6,15,Rust);Line(3,17,6,14,Flame);
            Line(8,18,11,17,Basalt);Row(10,19,2,Iron);
            Row(1,20,4,Iron);P(1,19,Rust);P(14,20,Sun);
        }
    }
}
