using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    // The far parts are real instruments, not extra highlights on the
    // principal. Every position is fixed when a particular phrase unlocks.
    // These centres are host-only; each individual Echo transmits its OWN
    // curve and clock. The first and second marks can coexist in mid-air.
    Vector2 apron,balcony;
    Vector2 SoundShelf(int lead)
        =>P+X(Math.Clamp(V.X*lead,-252,252),Math.Clamp(V.Y*6,-73,73));

    partial void HighChandelier(HighTime m);
    void UpperTide(HighTime m)
    {
        switch(Index){
            case 5:WinterRack(m);break;
            case 6:Escapement(m);break;
            case 7:AerialGarden(m);break;
            case 8:Photosphere(m);HighChandelier(m);break;
            case 9:FlyingBridges(m);break;
        }
    }

    // #06 Frost forks. The root sweeps outward by branch, then the
    // following tine grows back down its other side. At the second leap
    // the low root is dropped, so the hooves still own the centre.
    void WinterRack(HighTime m)
    {
        int t=m.Age,s=m.Flow;
        int fork=m.Climax+(m.Act switch{0=>17,1=>7,2=>21,_=>3});
        int count=m.Act==2?6:m.Late?9:8;
        if(t==fork-36)apron=SoundShelf(m.Act==1?15:34);
        for(int wing=-1;wing<=1;wing+=2){
            for(int i=0;i<count;i++){
                int go=fork+i*4+(wing==s?0:6);
                if(t!=go-36)continue;
                bool high=(i&1)==0;
                int rise=high?-1:1;
                if(m.Act==3)rise*=s;
                float bow=(i>>1)*.89f;
                var tine=apron+X(wing*(537-96*(i>>1)+31*Cos(bow)),rise*(237+55*Sin(bow)));
                if(m.Act==1&&StepReply.Won&&i>=count-2)continue;
                var slide=X(wing*(-153+31*i),-rise*(127+58*Cos(.78f*i)));
                ScoreShot(m,tine,slide,high?Figure.Backtine:Figure.Fork,go,36,63,.97f);
            }
        }
        // One continuous sweep of the antler is cut into pairs of
        // unequal barbs. Crossing from branch to branch reverses the
        // direction in the inversion. No extra body on the falling arc.
        int end=m.Rest-97;
        if(t==end-35)balcony=SoundShelf(38);
        int density=m.Late?7:6;
        for(int j=0;j<=density;j++){
            int beat=end+5*j;
            int side=m.Act==0?s:m.Act==3?-s:j%2==0?1:-1;
            float u=j/(float)density;
            for(int leaf=0;leaf<2;leaf++){
                int fire=beat+leaf*3;
                if(t!=fire-35)continue;
                int hand=leaf==0?-side:side;
                var knot=balcony+X(hand*(137+406*u),side*(257-515*u)+hand*38*Cos(PI*u));
                var growth=X(-hand*(239-151*u),hand*(133+156*Sin(PI*u)));
                ScoreShot(m,knot,growth,hand<0?Figure.Fork:Figure.Backtine,fire,35,66,.97f);
            }
        }
    }

    // #07 A true counter-rotating rim. Each part is free to move
    // tangentially, unlike the contracting teeth on the eccentric hub.
    // The slot through the rim and the missing teeth at the hub coincide.
    void Escapement(HighTime m)
    {
        int t=m.Age,s=m.Flow;
        int crank=m.Climax+(m.Act switch{2=>13,3=>1,_=>6});
        if(t==crank-46)apron=SoundShelf(m.Act==1?23:39);
        bool answered=m.Act==1&&StepReply.Won;
        float gate=m.Act switch{
            0=>s<0?2.91f:.23f,
            1=>StepReply.Side>0?PI:0,
            2=>s*1.21f,_=>s*1.93f
        };
        int teeth=m.Act==1?(m.Late?11:9):m.Late?14:11;
        for(int hand=-1;hand<=1;hand+=2){
            for(int tooth=0;tooth<teeth;tooth++){
                if(answered&&tooth<2)continue;
                int offset=2*tooth+3*(tooth/5)+(tooth%5>(m.Late?1:2)?2:0);
                int release=crank+offset+(hand==s?0:7);
                if(t!=release-46)continue;
                int spoke=m.Act==3?(tooth*5)%teeth:tooth;
                float u=(spoke+.5f)/teeth;
                int h=m.Act==1?-s:s;
                float turn=gate+hand*(.47f+2.54f*u);
                float next=turn+h*(.51f+.16f*Cos(u*Tau));
                float x=510+42*Cos(turn*3),y=297+23*Cos(turn*2);
                var start=X(x*Cos(turn),y*Sin(turn));
                var finish=X((x+24)*Cos(next),(y+11)*Sin(next));
                ScoreShot(m,apron+start,finish-start,h==hand?Figure.Slip:Figure.Rack,
                    release,46,m.Act==1?62:72,.97f);
            }
        }

        // When the pinion is loaded, the flanks of its four bearing
        // blocks close before it slips free. Each opposed pair is keyed
        // to the same mark; the centre cannot follow a new player input.
        if(m.Act is 0 or 1){
            int jaw=crank+(m.Act==1?48:73);
            for(int spring=-1;spring<=1;spring+=2){
                int strike=jaw+(spring==s?0:9);
                if(t!=strike-39)continue;
                Vector2 pivot=SoundShelf(34);
                for(int end=-1;end<=1;end+=2){
                    int n=m.Late?6:5;
                    for(int j=0;j<n;j++){
                        if(answered&&j>=n-2)continue;
                        int side=spring*end;
                        int pick=3*j+((j+1)%3==0?3:0)+(end<0?4:0);
                        int step=j%3;
                        float reach=607-68*j;
                        float rim=step switch{0=>259,1=>121,_=>303};
                        var stud=pivot+X(side*reach,end*rim);
                        var turn=X(side*(step==0?-196:step==1?-107:181),
                            end*(step==0?-58:step==1?185:-162));
                        ScoreShot(m,stud,turn,end==s?Figure.Rack:Figure.Slip,
                            strike+pick,39+pick,79,.96f);
                    }
                }
            }
        }

        // The second assembly is a swinging pallet, not another circle:
        // the two arms exchange the upper and lower rails in 3+2 groups.
        int kick=m.Rest-104;
        if(t==kick-41)balcony=SoundShelf(35);
        for(int wing=-1;wing<=1;wing+=2){
            for(int i=0;i<10;i++){
                int j=wing==s?i:9-i;
                int strike=kick+3*i+4*(i/5)+(i%5>=(m.Late?2:3)?3:0)+(wing==s?0:5);
                if(t!=strike-41)continue;
                int stop=(j%5<2?1:-1)*(j<5?1:-1);
                if(m.Act==1&&answered&&Math.Abs(j*2-9)<3)continue;
                float x=(j-4.5f)*116;
                var anvil=balcony+X(x,wing*(278-11*Abs(j*2-9)));
                var beat=X(s*(39+34*Cos(j)),wing*(stop>0?-344:-126));
                ScoreShot(m,anvil,beat,stop>0?Figure.Rack:Figure.Slip,strike,41,70,.95f);
            }
        }
    }

    // #08 Two opposed crowns. Creeping roots run across the ceiling
    // while the main roots grow up from the bed. Seed/CurlSeed are
    // reserved for real mature pods; none are invented by this layer.
    void AerialGarden(HighTime m)
    {
        int t=m.Age,s=m.Flow;
        int loom=m.Climax+(m.Act==3?18:11);
        if(t==loom-40)apron=SoundShelf(m.Act==1?17:39);
        int cut=m.Act==1?StepReply.Answer:0;
        int knots=m.Late?12:10;
        for(int bank=-1;bank<=1;bank+=2){
            for(int j=0;j<knots;j++){
                int lift=loom+3*j+j/4*3+(bank==s?0:8);
                if(t!=lift-40)continue;
                int side=j%2==0?bank:-bank;
                float u=j/(knots-1f);
                float x=side*(549-173*u-64*Sin(u*5));
                float y=bank*(270+32*Cos(PI*u*3)-35*u);
                if(cut==side&&u>.72f)continue;
                var node=apron+X(x,y);
                var tendril=X(-side*(141+183*u),bank*(-17+104*Sin(PI*u)-113*u*u));
                ScoreShot(m,node,tendril,bank==s?Figure.Cleft:Figure.Root,lift,40,74,.96f);
            }
        }

        // Late movement: aerial runners leave the rim, then curve back
        // in alternate banks. The planted scar is carried through the arc.
        int bud=m.Rest-103;
        if(t==bud-38)balcony=SoundShelf(38);
        for(int rank=0;rank<2;rank++){
            int hand=rank==0?s:-s;
            for(int i=0;i<8;i++){
                int go=bud+i*4+rank*11;
                if(t!=go-38)continue;
                int side=i<4?-hand:hand;
                int j=i%4;
                if(side==cut&&j>1)continue;
                var root=balcony+X(side*(576-73*j),hand*(118+j*51));
                var fall=X(-side*(124+47*j),-hand*(392-42*j));
                ScoreShot(m,root,fall,side<0?Figure.Cleft:Figure.Root,go,38,68);
            }
        }
    }

    // #09 The sun does not emit a second pile of convergent fans.
    // Two horns rise from or below the horizon. They continue rolling
    // out on the eclipse plane just as its inner petals turn back.
    void Photosphere(HighTime m)
    {
        int s=m.Flow,t=m.Age;
        int transit=m.Climax+(m.Act==1?9:m.Act==2?14:7);
        if(t==transit-38)apron=SoundShelf(m.Act==1?15:38);
        int count=m.Act==3?12:m.Late?10:9;
        for(int pole=-1;pole<=1;pole+=2){
            for(int i=0;i<count;i++){
                int release=transit+3*i+(pole==s?0:9);
                if(t!=release-38)continue;
                float u=i/(count-1f);
                int side=i%2==0?pole:-pole;
                float bend=1.29f*u+.24f;
                float x=141+428*Sin(bend);
                float y=257-135*u*u+49*Sin(PI*u);
                if(m.Act==1&&StepReply.Won&&i<2)continue;
                var tip=apron+X(side*x,pole*y);
                float fall=70+235*u;
                var trace=X(side*(208-343*u),-pole*fall);
                ScoreShot(m,tip,trace,pole==side?Figure.Corona:Figure.Flare,release,38,66);
            }
        }

        int corona=m.Rest-93;
        if(t==corona-37)balcony=SoundShelf(37);
        int outer=m.Act==3?11:8;
        for(int arc=-1;arc<=1;arc+=2){
            int hand=arc*s;
            for(int i=0;i<outer;i++){
                int go=corona+3*i+(hand<0?6:0);
                if(t!=go-37)continue;
                float u=i/(outer-1f);
                var root=balcony+X(hand*(277+307*Cos(PI*u*.5f)),arc*(-303+538*u));
                var flight=X(-hand*(254+108*Sin(PI*u)),arc*(191-232*u));
                ScoreShot(m,root,flight,arc<0?Figure.Corona:Figure.Flare,go,37,65);
            }
        }
    }

    // #10 Whale city: a wave breaks under the arches, the spray runs
    // horizontally over the roofs, then a second elevated pier comes
    // down in successive storeys. The central stairways still move by
    // one street after a successful arch crossing.
    void FlyingBridges(HighTime m)
    {
        int t=m.Age,s=m.Flow;
        int breach=m.Climax+(m.Act==2?19:8);
        if(t==breach-41)apron=SoundShelf(m.Act==1?19:40);
        int bays=m.Late?14:12;
        for(int tier=0;tier<2;tier++){
            for(int j=0;j<bays;j++){
                int i=tier==0?j:bays-1-j;
                int fire=breach+3*j+4*(j/4)+tier*8;
                if(t!=fire-41)continue;
                int side=i%2==0?s:-s;
                float u=i/(bays-1f);
                float x=side*(574-353*u);
                if(m.Act==1&&StepReply.Won&&u>.69f)continue;
                if(tier==0){
                    var scum=apron+X(x,255+36*Sin(u*Tau)-58*u);
                    ScoreShot(m,scum,X(-side*(249-199*u),-179+135*Cos(PI*u)),
                        Figure.Wake,fire,41,77,.97f);
                }else{
                    var street=apron+X(x,-278+48*Sin(3*PI*u));
                    ScoreShot(m,street,X(-side*(379-256*u),87-132*Sin(PI*u)),
                        Figure.Foam,fire,41,81,.97f);
                }
            }
        }

        // The returning bore peels through the old locks in small
        // groups before the upper buildings descend. No new aim mid-fall.
        int fall=m.Rest-117;
        if(t==fall-40)balcony=SoundShelf(40);
        int steps=m.Late?13:11;
        for(int i=0;i<steps;i++){
            int j=(i%2==0?1:-1)*s;
            int story=fall+4*i+i/3*3;
            int flight=story+13;
            if(t!=story-40&&t!=flight-40)continue;
            float u=i/(steps-1f);
            var block=balcony+X(j*(608-389*u),-265+47*Cos(u*11));
            ScoreShot(m,block,X(-j*(27+112*u),496),Figure.Rain,story,40,75,.95f);
            var lip=balcony+X(-j*(553-296*u),230+34*Cos(u*8));
            ScoreShot(m,lip,X(j*(172-94*u),-335),Figure.Wake,flight,40,66);
        }
    }
}
