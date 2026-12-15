using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Aftertides.ShorePrint;
using static System.MathF;

namespace Aftertides;

// Four mobile branches carry five real leaf marks each. A blank socket
// is a page not yet signed. The six replies live under the envelope, not
// on the book UI, and a visitor sees only the ones this world has earned.
internal readonly partial struct ShoreInk
{
    static Spectrum RegionInk(int bit)=>bit switch{1=>Sea,2=>Green,4=>Honey,_=>Cold};
    static int BranchOf(int page)=>Landfall.Region(page) switch{2=>0,3=>1,1=>2,_=>3};
    static ShorePrint SouvenirOf(int page)=>page switch {
        0=>Hermit,1=>GateLantern,2=>Kite,3=>Jar,4=>Bowl,
        5=>Fawn,6=>SignalFlag,7=>Twig,8=>ShorePrint.Corona,9=>Fold,
        10=>Globule,11=>CampLantern,12=>Pocket,13=>HighNote,14=>ShorePrint.Rose,
        15=>Nest,16=>ShorePrint.Compass,17=>Tower,18=>Sundial,_=>Envelope
    };

    // Water in the shell, a leaf sail, fish fins, the crack in the seed
    // and its saplings, a rising paper moon, the folded blue note, etc.
    // each have their own 16 registered cels, not a shared sine scale.
    void PostCel(int row,Vector2 p,float size,float turn,float light=1,bool tag=false,int rows=64,bool mirror=false)
    {
        if(size<=.01f||light<.01f||rows<=0)return;
        int speed=tag?row switch{0=>2272,1=>1853,2=>1941,_=>2055}:
            row switch{0=>2160,1=>2771,2=>2423,3=>1788,4=>1944,5=>1719,6=>2905,_=>1589};
        int frame=(int)(ShorePhrases.Cycle(t,speed,row*.119f)*16)&15;
        var sheet=Ink.Art(tag?"Aftermath/PostMarks":"Aftermath/PostFolds");
        b.Draw(sheet,new Vector2(Round(p.X),Round(p.Y)),new Rectangle(64*frame,64*row,64,Math.Min(rows,64)),
            Color.White*(alpha*Unit(light)),turn,new Vector2(32),size,mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }

    static Vector2 Sprig(Vector2 tip,int branch,float f,float time)
    {
        float phase=ShorePhrases.Round(time,954,branch*.31f);
        float flex=Sin(phase+f*3)*1.7f;
        float side=branch<2?-1:1;
        return tip+new Vector2(f*30*side, -30+flex+8*f*f-3*f);
    }
    void Listings(Vector2 desk,Vector2 mouth,in ShorePost courier,int catalogue,float attention)
    {
        float reset=courier.Second!=0?Quint((courier.Age-ShorePost.Linger)/(float)(ShorePost.Rest-ShorePost.Linger)):
            Quint((courier.Age-(ShorePost.Timeout-24))/24f);
        float closed=courier.Second==0?0:ShoreWalk.Ease(courier.Age/15f);
        float decide=courier.First==0?0:(1-reset)*(courier.Second!=0?1:ShoreWalk.Ease(courier.Age/15f));
        Span<int> ordinal=stackalloc int[4];
        ordinal.Clear();
        Span<Vector2> silk=stackalloc Vector2[23];
        for(int row=0;row<4;row++){
            int bit=1<<row;
            // The printed tag becomes the flying tag on release. The
            // cut-out beneath it takes its time to regain its shadow.
            bool picked=bit==courier.First||bit==courier.Second;
            bool departing=bit==courier.Leaf;
            bool available=ShorePost.Accepts(catalogue,0,bit);
            bool option=courier.First!=0&&ShorePost.Accepts(catalogue,courier.First,bit);
            float open=available?1-decide:0;
            if(option)open+=decide*(1-closed);
            float loose=departing?1-ShoreWalk.Ease(courier.Age/12f):0;
            float pressure=courier.Raised==bit?courier.Pressure:loose;
            float glint=departing?0:pressure;
            var color=RegionInk(bit);
            var hinge=ShorePost.Charm(desk,row,t);
            var sign=hinge+Y(8*pressure);
            var outer=Sprig(hinge,row,1.22f,t);
            var inner=Sprig(hinge,row,-1.17f,t);
            float side=row<=1?-1:1;
            // The inner strands cleave behind the carrier; the outer ones
            // drop a little towards the sheltered corner of the next.
            if(row is 1 or 2){
                Seam(inner,mouth+X(side*13),new Vector2(3*side,6),Honey,.60f,5);
            }else{
                var neighbour=ShorePost.Charm(desk,row==0?1:2,t);
                Seam(inner,Sprig(neighbour,row==0?1:2,1.17f,t),Y(5),Sea,.56f,6);
            }
            for(int k=0;k<silk.Length;k++)
                silk[k]=Sprig(hinge,row,1.22f-k*(2.41f/22),t);
            TideFX.Trail(silk,6,color,alpha*.51f*Glass.Flash,t*.27f);
            float swing=.094f*Sin(ShorePhrases.Round(t,1301,.17f*row));
            float chosen=picked?decide*(bit==courier.First?1:closed):0;
            float strength=(.25f+.70f*open+.19f*chosen)*(1-loose);
            float scale=.56f+.047f*attention+.086f*pressure;
            Seam(Sprig(hinge,row,0,t),sign-Y(21*scale),X(2*side),color,.7f,4);
            if(row is 0 or 3)
                PostCel(6,outer-Y(5),.45f,swing*.67f,.97f,false,64,row==3);
            PostCel(row,sign,scale,swing-.12f*side*pressure,strength,true);
            if(open>.01f){
                float sheen=.40f+.29f*attention;
                sheen+=.13f*decide*Sin(ShorePhrases.Round(t,2699)-row*1.55f);
                Wash(Sigil.Crest,sign+Y(16),33+8*pressure,9+3*pressure,.04f*side,
                    color,sheen*open,t*.42f,.15f);
            }
            if(glint>0){
                var tip=sign-Y(16+4*pressure);
                Lamp(tip,Honey,19,.82f*glint);
                if(!quiet)Tissue(BranchLaw.Pinion,Sigil.Feather,sign+X(19*side)-Y(6),
                    11,21,side*.48f,color,.79f*pressure,pressure,.09f,side<0);
            }
        }
        for(int i=0;i<20;i++){
            int row=BranchOf(i);
            float x=(ordinal[row]++-2)*.442f;
            var stem=ShorePost.Charm(desk,row,t);
            var p=Sprig(stem,row,x,t)-Y(5);
            float rock=.13f*Sin(ShorePhrases.Round(t,1379,.06f*i));
            if(ShoreBook.Done(i)){
                var print=SouvenirOf(i);
                float s=print switch{HighNote=>.94f,Fold or Bowl=>.47f,_=>.54f};
                Cel(print,p,s,rock,.89f);
            }else Cel(Rest,p,.66f,rock,.41f);
        }
    }

    void Transport(Vector2 desk,in ShorePost state)
    {
        if(!state.Catch)return;
        int bit=state.Leaf;
        int row=bit switch{1=>0,2=>1,4=>2,_=>3};
        int age=state.Age;
        float side=bit<4?1:-1;
        var dye=RegionInk(bit);
        bool first=state.Second==0;
        var point=ShorePost.PostArc(desk,bit,t,age,first);
        float recoil=Rise(age/10f);
        float sink=Quint((age-19)/14f);
        if(!quiet&&age>1){
            Span<Vector2> trace=stackalloc Vector2[19];
            int count=Math.Min(19,age+1);
            for(int j=0;j<count;j++)trace[j]=ShorePost.PostArc(desk,bit,t-j/60f,age-j,first);
            TideFX.Trail(trace[..count],12,dye,alpha*.74f*Glass.Flash,t*.63f,sink*.72f);
        }
        float bend=.094f*Sin(ShorePhrases.Round(t,1301,.17f*row))+.12f*side;
        PostCel(row,point,.67f+.02f*recoil-(first?.30f:.43f)*sink,
            bend*(1-recoil)+side*(.21f*Sin(PI*age/ShorePost.Flight)-.23f*sink),1,true);
        if(age<3)TideFX.Flash(point,21,dye,age,.62f*alpha);
    }

    void Folio(int story,Vector2 mouth,float open,float big,int age)
    {
        if((uint)story>=6||!ShoreBook.Signed(story)||open<=.002f)return;
        float drift=ShorePhrases.Round(t,977,.112f*story);
        float pitch=Sin(drift);
        float wind=ShorePhrases.Round(t,1644,.177f*story);
        float release=age<0?0:Sin(.34f*age)*(1-Quint((age-12)/24f));
        float scale=.75f+.37f*big;
        float rise=(23+scale*31)*open;
        float lift=23-rise;
        var p=mouth+Y(lift-3*release);
        float angle=0;
        switch(story){
            case 0: // Tilt about the waterline, not the geometric centre.
                angle=.092f*pitch+.046f*Sin(wind);
                p+=X(17*scale*angle)-Y(2*Cos(wind));break;
            case 1: // A single downbeat in the wings, then a longer glide.
                p+=new Vector2(-3*Cos(drift),3*Sin(wind)+.8f*Sin(2*wind));
                angle=.094f*Cos(wind)-.04f;break;
            case 2:break; // This shell is heavy, only the water moves.
            case 3: // The cloud rocks a branch rooted at its left foot.
                angle=.055f*pitch+.018f*Cos(wind);
                p+=new Vector2(19*angle,17*angle);break;
            case 4: // The two halves settle first, the saplings follow.
                p-=Y(release*3);angle=.087f*release;break;
            case 5:break; // Even a rising moon does not rock the well.
        }
        int rows=(int)Math.Clamp(32+(mouth.Y-p.Y)/scale,0,64);
        PostCel(story,p,scale,angle,1,false,rows);
        if(quiet||open<=.45f)return;
        float energy=ShoreWalk.Ease((open-.45f)/.55f);
        float swell=energy*(.41f+.49f*big);
        switch(story){
            case 0:{
                var hull=p+Y(18*scale);
                Tissue(BranchLaw.Fin,Sigil.Crest,hull+X(4),65*scale,13*scale,angle,Sea,swell,.45f+.27f*pitch);
                Wash(Sigil.Foam,hull+X(8+7*Sin(wind)),22,8,.1f,Sea,swell,t*.63f);break;
            }
            case 1:{
                var fin=p+X(17*scale);
                Tissue(BranchLaw.Pinion,Sigil.Feather,fin+new Vector2(9,-6),33,16,
                    -.52f+.14f*Cos(wind),Honey,swell,.42f+.4f*Sin(wind));
                Wash(Sigil.Crest,fin+new Vector2(9,6),28,11,.22f,Cold,.62f*swell,-t*.49f);break;
            }
            case 2:{
                var spring=p+new Vector2(11,4)*scale;
                var pool=spring+new Vector2(4,17)*scale;
                Seam(spring,pool,X(Cos(wind)),Cold,swell,7.37f*scale);
                Wash(Sigil.Foam,pool,30*scale,9,.08f,Sea,.8f*swell,t*.69f);
                Lamp(p+new Vector2(-9,-1)*scale,Honey,12,.47f*swell*(.5f+.5f*pitch));
                break;
            }
            case 3:{
                float fall=ShorePhrases.Cycle(t,1497);
                var petal=p+new Vector2(15+16*fall+5*Sin(fall*Tau),-9+39*fall*fall)*scale;
                Tissue(BranchLaw.Petal,Sigil.Petal,petal,10,15,fall*4.91f,Coral,
                    swell*Sin(PI*fall),.5f+.37f*Sin(PI*fall));break;
            }
            case 4:{
                var gnat=p+new Vector2(24*Sin(drift),-12+9*Sin(2*drift))*scale;
                Life(11,Cell(11),gnat,.27f,.18f*Cos(wind),energy,Cos(drift)>0);
                Lamp(gnat,Green,10,.69f*swell);break;
            }
            case 5:{
                var water=p+new Vector2(-4,-4)*scale;
                Wash(Sigil.TornRing,water,34*scale,10*scale,.067f*pitch,Cold,.69f*swell,t*.35f,.22f,true);
                Wash(Sigil.Crest,water+Y(2),27*scale,8*scale,-.08f,Sea,.49f*swell,-t*.58f);
                Lamp(p+new Vector2(4,-19)*scale,Honey,13,swell*(.48f+.18f*Cos(wind)));break;
            }
        }
    }

    // A one-off snap at the actual meeting of the seals. A fond memory
    // has a small accent and a couple of splinters, never a screen flash.
    void Unseal(Vector2 mouth,int story,int age)
    {
        if((uint)age>=29||(uint)story>=6)return;
        var ink=story switch{0 or 2=>Sea,1 or 5=>Honey,3=>Coral,_=>Green};
        float outwards=Rise((age+1)/16f);
        float erosion=Quint((age-6)/24f);
        float gain=1-erosion;
        Wash(Sigil.SmokePuff,mouth,32+15*outwards,14+6*outwards,-.12f,ink,.73f*gain,t*.31f,erosion);
        if(age<3)TideFX.Flash(mouth,32,ink,age,.78f*alpha);
        if(quiet)return;
        Wash(Sigil.TornRing,mouth,67*outwards,27*outwards,-.21f+age*.012f,ink,.65f*gain,t*.46f,erosion,true);
        Wash(Sigil.SlashArc,mouth-X(4),52*outwards,31*outwards,.26f-age*.019f,Honey,.57f*gain,-t*.43f,erosion);
        if(age<3){
            var shape=story switch{0 or 2=>Sigil.Foam,1=>Sigil.Feather,3=>Sigil.Petal,4=>Sigil.Shard,_=>Sigil.SharpSpark};
            CustomParticleSystem.Ambient(0x5A230100+story,mouth,new Vector2(0,-1.53f),shape,ink,4,2.31f,23,7,.117f);
        }
    }
    void ReadLetters(in ShoreSite site,Vector2 desk,float attention)
    {
        var yard=ShoreBook.Local?.Yard??default;
        int catalogue=ShoreBook.Delivered;
        var courier=yard.State==ShoreYard.Act.Correspondence&&yard.Post.Edition==catalogue&&
            yard.At(19,site.A,site.B,site.Splits,site.Mood)?yard.Post:default;
        var packet=desk-Y(66+3*attention);
        var mouth=packet-Y(9);
        Listings(desk,mouth,courier,catalogue,attention);
        // The latest reply folds back into the slot before the first tag
        // arrives. The reveal uses an edge mask, not opacity on a decal.
        int age=courier.OpenAge;
        int recent=ShoreWalk.Ending(site.Mood);
        int selected=courier.Reply;
        float flat=courier.First==0?1:courier.Second==0
            ?1-Quint(courier.Age/27f)+Quint((courier.Age-(ShorePost.Timeout-24))/24f)
            :Quint((courier.Age-ShorePost.Linger)/(float)(ShorePost.Rest-ShorePost.Linger));
        PostCel(7,packet,.77f,.017f*Sin(ShorePhrases.Round(t,867)));
        if(ShoreBook.Signed(recent))Folio(recent,mouth,flat,0,-1);
        if(age>=0){
            // The mouth receives three full ticks of light. Start the
            // folding paper with zero velocity, then flick it open.
            float sweep=age<4?age*age*.125f:age-2;
            float open=Rise(sweep/22f)*(1-Quint((age-91)/24f));
            Folio(selected,mouth,open,1,age);
            Unseal(mouth,selected,age);
        }
        Transport(desk,courier);
        if(courier.First!=0&&(courier.Second!=0||!courier.Catch)){
            int row=courier.First switch{1=>0,2=>1,4=>2,_=>3};
            float merge=courier.Second==0?flat:Quint((age+5)/10f);
            var lip=Vector2.Lerp(ShorePost.Seat(desk,courier.First),mouth,merge);
            PostCel(row,lip,.39f,row<2?-.23f:.23f,1-merge,true);
        }
        // Only collected letters are waxed. Where the centre is empty,
        // the kiss of light follows the selected pair, not a timer loop.
        for(int k=0;k<6;k++){
            float x=(k-2.5f)*12;
            var seal=packet+new Vector2(x,25-.003f*x*x);
            bool present=ShoreBook.Signed(k);
            bool hold=present&&courier.First!=0&&(ShoreWalk.LetterCode(k)&courier.First)!=0;
            bool latest=flat>.01f&&k==recent;
            float up=k==selected&&age>=0?(1-flat)*Rise((age+1)/11f):latest?flat:0;
            if(present){
                var p=seal-Y(3*up);
                Cel(Seal,p,.76f+.21f*up,.17f*Sin(ShorePhrases.Round(t,809,k/6f)),hold||latest?.99f:.64f);
                if(up>.01f)Lamp(p,Honey,12,.49f*up);
            }else Cel(Rest,seal,.71f,strength:.47f);
        }
    }
}
