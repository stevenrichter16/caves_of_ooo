using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // Oilskin, chalk thread, goat hair, peat-stained linen.
            int Flax(int tone)
            {
                if(dusk)return tone switch
                {
                    0=>0x121427,1=>0x1a2032,2=>0x252d42,3=>0x333e56,4=>0x434e61,
                    5=>0x546079,6=>0x69778c,7=>0x8498ad,8=>0xabbfc9,_=>0xd6dfd7
                };
                return tone switch
                {
                    0=>0x1a151b,1=>0x302322,2=>0x473231,3=>0x614738,4=>0x836345,
                    5=>0xa5805a,6=>0xc6a273,7=>0xddc191,8=>0xefd9a8,_=>0xffefc3
                };
            }

            int RedTag(int i) => dusk
                ? i switch {0=>0x361c2b,1=>0x692937,2=>0xa0443e,_=>0xe07952}
                : i switch {0=>0x521d24,1=>0x963329,2=>0xc1472b,_=>0xf58643};

            // A resting profile has one flat lower edge. The head, knuckles
            // and upturned shoe interrupt the upper edge at different heights.
            // All three lie on their own pale square of waxed linen.
            void WaxSheet(int n)
            {
                Start(Archive.Ticket+n,44330+n);
                int cloth=Flax(7),edge=Flax(5);
                int clothLight=Flax(8),skin=dusk?0xbf9884:0xd49b65;
                int coat=n==1?(dusk?0x584453:0x6c483b):
                    n==2?(dusk?0x405063:0x51424a):(dusk?0x455269:0x405352);
                int highlight=Stipple(coat,Flax(8),9);
                Span(1,20,14,Ink,117);
                // Light catches the folds and drops off the ends. Do not
                // enclose the silhouette in a frame that reads as a box.
                Rect(0,7,16,11,Ink);Span(1,6,9,Ink);
                Rect(0,8,16,9,cloth);Rect(1,7,14,9,clothLight);
                Span(1,16,14,edge);Span(0,15,16,cloth);
                Span(4,17,9,edge);Span(4,18,6,Flax(3));
                Span(7,18,3,Flax(5));Span(3,16,3,Flax(9));Span(1,7,5,Flax(9));
                // Three foreshortenings. Even in profile leave air between
                // the rounded skull, folded arms and raised toes.
                string body=n switch
                {
                    0=>"..###..........."+
                       ".#ssh#..##......"+
                       "#rssbs##ss#...##"+
                       "#r#ss#hagsh###b#"+
                       "#rrbs#gaagbbbbb#"+
                       ".#rr#gaagbbbbbr#"+
                       "..###gbbs#gggbr#"+
                       "....############",
                    1=>"..##............"+
                       ".#ss#..##.....#."+
                       "#s#ss##ss#....##"+
                       "#rbsb#aggb####b#"+
                       "#rrr#ggbbbggbbb#"+
                       ".###.###########"+
                       "................",
                    _=>".##............."+
                       "#ss#.....###...."+
                       "#bss#..##sss#..#"+
                       "#rrbb##agggg###r"+
                       ".###gghabbbbbbbr"+
                       "...##gggggggggg#"+
                       ".....###########"
                };
                for(int i=0;i<body.Length;i++)
                {
                    char mark=body[i];
                    if(mark=='.')continue;
                    int color=mark switch
                    {
                        's'=>skin,'g'=>coat,'h'=>Flax(7),'a'=>highlight,
                        'b'=>Flax(2),'r'=>Flax(1),_=>Ink
                    };
                    Dot(i%16,7+(n==1?1:0)+i/16,color);
                }
                // A single thread matches the tags on the strapped cases.
                Rect(10,16,4,5,Flax(0));Rect(11,16,2,4,Flax(8));
                Span(11,18,2,RedTag(2));Dot(10,15,Flax(5));
            }

            void FolioDesk()
            {
                Start(Archive.Reading,44352);
                Shadow();
                Rect(1,10,3,11,Ink);Rect(12,10,3,11,Ink);
                Rect(2,15,1,4,Flax(4));Rect(13,15,1,4,Flax(4));
                Rect(0,7,16,9,Ink);Rect(1,8,14,7,Flax(3));
                Rect(1,8,14,4,Flax(6));Span(0,12,16,Flax(7));
                Span(1,14,14,Flax(5));Span(5,17,6,Flax(2));
                for(int x=3;x<14;x+=8)
                {
                    Rect(x,12,2,4,Flax(1));Dot(x,13,Flax(6));
                }
                Rect(1,3,13,9,Ink);Rect(2,2,5,11,Flax(1));Rect(8,2,5,11,Flax(1));
                for(int leaf=0;leaf<2;leaf++)
                {
                    int u=2+6*leaf;
                    Rect(u,4,5,7,Flax(7));Span(u,3,5,Flax(8));
                    Span(u+1,4,3,RedTag(1));Span(u+1,6,3,Flax(4));
                    Span(u+1,8,2+leaf,Flax(5));
                    Span(u,10,5,Flax(9));
                }
                Span(7,4,1,Flax(4));Rect(8,10,1,6,RedTag(2));Dot(8,15,RedTag(3));
                Rect(12,8,4,5,Ink);Rect(13,9,2,2,0x2d4541);Dot(13,9,0x96b7a0);
                Stroke(13,8,15,3,Ink);Stroke(14,6,15,2,Flax(9));
            }

            void DigStake(int n)
            {
                Start(Archive.Staff+n,44357+n);
                Span(5,22,7,Ink,157);
                Rect(5,3,5,20,Ink);Rect(6,3,3,18,Flax(4));Rect(6,3,1,17,Flax(7));
                Span(6,3,3,Flax(8));Rect(6,8,3,2,RedTag(1));Dot(6,8,RedTag(3));
                for(int i=0;i<2+n;i++)Span(7,12+2*i,2,Flax(1));
                Rect(8,4,6,5,Ink);Rect(9,5,4,3,Flax(6));
                for(int i=0;i<n+1;i++)Dot(9+i,6,Flax(2));
                Dot(8,20,Wattle(4));Span(5,21,5,Flax(2));
            }

            void LeadString(int condition)
            {
                Start(Archive.Line+condition,44361);
                for(int i=0;i<2;i++)
                {
                    int x=i==0?1:11,y=condition==0 && i==1?11:4;
                    Rect(x,y,4,23-y,Ink);Rect(x+1,y+1,2,20-y,Flax(4));
                    Rect(x+1,y+1,1,19-y,Flax(7));Rect(x+1,y+2,2,3,RedTag(2));
                    Span(x+1,y+2,2,RedTag(3));Span(x-1,21,5,Flax(2));
                }
                for(int u=0;u<12;u++)
                {
                    int yy=condition==0?18-(u<6?(6-u)*(6-u)/4:(u-6)*(u-6)/10):
                        condition==1?11-(u-5)*(u-5)/11:8;
                    Dot(u+2,yy+1,Ink);Dot(u+2,yy,Flax(condition==0?5:8));
                    if(condition==1 && u>3 && u<7)Dot(u+2,yy+1,RedTag(2));
                }
                if(condition==2)
                {
                    Rect(6,9,4,5,Ink);Rect(7,9,2,4,Flax(7));Dot(7,10,RedTag(1));
                }
            }
        }
    }
}
