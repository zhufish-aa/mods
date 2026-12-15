using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    Vector2 grandTier,upperBox;
    Vector2 Theatre(int ahead)=>P+X(Math.Clamp(V.X*ahead,-273,273),Math.Clamp(V.Y*7,-87,87));
    partial void MasqueChandelier(MasqueTime m);
    void SingGallery(MasqueTime m)
    {
        MasqueChandelier(m);
        if(Index==13)Antiphon(m);
        else if(Index==14&&m.Act!=2)CourtSilk(m);
        else if(Index==15)Calyx(m);
    }

    // #14. A manual at each end of the nave. Two deep reeds on one
    // manual, three short on the other, then the two desks exchange.
    // The near player gets the keyboard solo; the far player gets the
    // migrating high notes, not a safe ledge behind the instrument.
    void Antiphon(MasqueTime m)
    {
        int c=m.Climax,t=m.Age,s=m.Flow;
        int breath=c+(m.Act switch{1=>11,2=>22,_=>8});
        if(t==breath-41)grandTier=Theatre(m.Act is 0 or 1?9:32);
        int n=m.Phase==0?11:m.Phase==1?14:16;
        for(int manual=-1;manual<=1;manual+=2){
            for(int j=0;j<n;j++){
                int beat=breath+2*j+3*(j/5)+(j%5>=2?3:0)+(manual==s?0:5);
                if(t!=beat-41)continue;
                int rank=j%5;
                bool high=rank>=2;
                int voice=high?-manual:manual;
                float u=j/(n-1f);
                float x=manual*(570-274*u+35*Cos(rank*1.19f));
                float y=voice*(286-16*rank-36*u);
                float arc=m.Act switch{
                    0=>-manual*(69+31*Cos(j)),
                    1=>manual*(109-209*u),
                    2=>-s*(117+163*u),
                    _=>manual*(88-316*u)
                };
                if(m.Act==1&&SoloCard.Won(13)&&u>.82f)continue;
                var embouchure=grandTier+X(x,y);
                var phrase=X(arc,-voice*(254+251*u));
                Inlay(m,embouchure,phrase,high?Stitch.Treble:Stitch.Wrist,beat,41,73);
            }
        }

        // Horizontal pedals are staggered up from the feet; their
        // answer enters in descending groups from both organ galleries.
        int low=m.Rest-105;
        if(t==low-39)upperBox=Theatre(m.Act==0?9:34);
        int voices=m.Phase==2?15:12;
        for(int pedal=0;pedal<voices;pedal++){
            int note=low+pedal*2+4*(pedal/4);
            int side=(pedal%2==0?1:-1)*s;
            float u=pedal/(voices-1f);
            for(int row=0;row<2;row++){
                int beat=note+row*7;
                if(t!=beat-39)continue;
                int direction=row==0?1:-1;
                if(m.Act==1&&SoloCard.Won(13)&&u>.74f)continue;
                var mouth=upperBox+X(side*(562-243*u),direction*(284-194*u));
                var travel=X(-side*(m.Act==0?102:197+147*Sin(PI*u)),direction*(-37+119*Cos(u*3.4f)));
                Inlay(m,mouth,travel,row==0?Stitch.Undertone:Stitch.AnswerPipe,beat,39,73);
            }
        }
    }

    // #15. A plaited train with a taffeta lining. Endpoints overlap,
    // but the curved selvedges travel in opposite directions; one
    // curtain is stitched to the player's earlier footfall on a choice.
    void CourtSilk(MasqueTime m)
    {
        int c=m.Climax,t=m.Age,s=m.Flow;
        int lift=c+(m.Act==1?11:4);
        if(t==lift-43)grandTier=Theatre(m.Act==1?19:36);
        int pleats=m.Phase switch{0=>14,1=>16,_=>19};
        for(int skirt=0;skirt<2;skirt++){
            int side=skirt==0?s:-s;
            for(int i=0;i<pleats;i++){
                int beat=lift+2*i+(m.Phase==1?i/4*3:i/3*2)+5*skirt;
                if(t!=beat-43)continue;
                float u=i/(pleats-1f);
                int fold=i%2==0?1:-1;
                var veil=grandTier;
                if(m.Act==1&&i%3==1){
                    var offset=SoloCard.First-grandTier;
                    if(offset.LengthSquared()>109*109)offset=To(offset,109);
                    veil+=offset;
                }
                if(m.Act==1&&SoloCard.Won(14)&&i>=pleats-4)continue;
                float x=side*(602-282*u+19*Sin(11*u));
                float y=fold*(284-127*u*u)+side*33*Cos(u*7);
                var slip=veil+X(x,y);
                var brocade=m.Act switch{
                    0=>X(-side*(247+225*u),-fold*(196+157*Cos(u*4))),
                    1=>X(-side*(168+249*Sin(u*PI)),-fold*283+side*76),
                    _=>X(-side*(343+182*u),fold*(31-163*Sin(u*4)))
                };
                Inlay(m,slip,brocade,side*fold>0?Stitch.Underfold:Stitch.Flounce,beat,43,81);
            }
        }

        // The reverse lining takes the released pins, one at a time,
        // and throws them through the old ballroom in a rising bouquet.
        int open=m.Rest-103;
        if(t==open-41)upperBox=Theatre(36);
        int row=m.Phase==2?16:13;
        for(int j=0;j<row;j++){
            int hand=j%2==0?s:-s;
            float q=j/(row-1f);
            int knot=open+j*2+4*(j/4);
            for(int train=-1;train<=1;train+=2){
                int beat=knot+(train<0?0:7);
                if(t!=beat-41)continue;
                if(m.Act==1&&SoloCard.Won(14)&&q>.8f)continue;
                float hemX=hand*(583-317*q);
                float hemY=train*(239+58*Sin(3*PI*q));
                var thread=upperBox+X(hemX,hemY);
                var aim=X(-hand*(109+352*q),-train*(189+182*q));
                Inlay(m,thread,aim,hand==train?Stitch.Baste:Stitch.Dart,beat,41,70);
            }
        }
    }

    // #16. First an upturned pond, then the cupped leaves that catch it.
    // The two answer beads are the ONLY beads eligible for a graze.
    // Holding the cup open leaves the central channel empty all the
    // way through the far petals' return, not only at their emission.
    void Calyx(MasqueTime m)
    {
        int c=m.Climax,t=m.Age,s=m.Flow;
        int rise=c+(m.Act switch{0=>13,1=>14,2=>19,_=>31});
        if(t==rise-39)grandTier=m.Act==1?SoloCard.Origin:Theatre(32);
        int wings=m.Phase==0?13:m.Phase==1?16:18;
        for(int leaf=-1;leaf<=1;leaf+=2){
            for(int j=0;j<wings;j++){
                int bloom=rise+2*j+3*(j/3)+(leaf==s?0:7);
                if(t!=bloom-39)continue;
                float u=j/(wings-1f);
                int lip=(j%3==1?-1:1)*leaf;
                float x=leaf*(564-292*u+28*Cos(u*PI*4));
                float y=lip*(276-75*Sin(PI*u*1.6f));
                var petiole=grandTier+X(x,y);
                var arc=m.Act switch{
                    0=>X(-leaf*(189+96*Cos(u*8)),-lip*(401-101*u)),
                    1=>X(leaf*(122-224*u),-lip*(286+72*Sin(u*8))),
                    2=>X(-leaf*(81+342*u),-lip*(145+306*u)),
                    _=>X(-leaf*(79+325*Sin(PI*u)),-lip*(221+89*Cos(u*9)))
                };
                Inlay(m,petiole,arc,leaf==s?Stitch.Floodbud:Stitch.Ebbbud,bloom,39,75);
            }
        }

        // Broken reflections form a second, shallower bloom. Its outside
        // drips fall DOWN through the first upward sweep three at a time.
        int pond=m.Act==1?Math.Max(m.Rest-113,m.Seal+37):m.Rest-113;
        bool replied=m.Act==1&&SoloCard.Won(15);
        if(t==pond-37)upperBox=m.Act==1?SoloCard.Origin:Theatre(31);
        int drops=m.Phase==2?16:13;
        for(int bank=-1;bank<=1;bank+=2){
            for(int i=0;i<drops;i++){
                int toss=pond+2*i+i/3*4+(bank==s?0:9);
                if(t!=toss-37)continue;
                float u=i/(drops-1f);
                if(replied&&u>.80f)continue;
                int side=i%2==0?bank:-bank;
                var bead=upperBox+X(side*(550-286*u),bank*(268-28*Sin(7*u)));
                float surge=replied?43-88*u:-(207+173*u);
                var down=X(side*surge,-bank*(299+185*Sin(PI*u)));
                Inlay(m,bead,down,side==bank?Stitch.Evert:Stitch.Involute,toss,37,73);
            }
        }
    }
}
