using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
using static Aftertides.ShorePrint;
using Turn=Aftertides.ShoreCalls.Action;
namespace Aftertides;

internal readonly partial struct ShoreInk
{
    static ShoreCalls GuestAt(int page,in ShoreSite site)
    {
        var yard=ShoreBook.Local?.Yard??default;
        return yard.State==ShoreYard.Act.Guest&&yard.At(page,site.A,site.B,site.Splits,site.Mood)
            ?yard.Calls:default;
    }

    // Opaque colour art. A wing pivots, a face closes its eyes, a paper
    // stub twists and the clapper runs behind its shell in this atlas.
    void GuestCel(int row,int pose,Vector2 p,float size,float angle,float pivot,
        bool reverse=false,int depth=64)
    {
        if(depth<=0)return;
        var cut=new Rectangle((pose&15)*64,row*64,64,Math.Min(64,depth));
        b.Draw(Ink.Art("Aftermath/TimeTable"),new Vector2(Round(p.X),Round(p.Y)),cut,
            Color.White*alpha,angle,new Vector2(32,pivot),size,
            reverse?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }

    void WinterLetter(in ShoreSite site,Vector2 point,Vector2 away,float attention)
    {
        var voice=GuestAt(5,site);
        var feet=point+new Vector2(ShoreCalls.DeerX,24);
        int dir=voice.Side==0?(away.X<ShoreCalls.DeerX?-1:1):voice.Side;
        float depth=voice.Head;
        float tilt=voice.Turn;
        bool singing=voice.Stage==Turn.Bow;
        bool answer=voice.Flying;
        int age=voice.StrikeAge;
        int pose=(int)Round(depth*15);
        float cold=ShorePhrases.Round(t,997);
        float breath=.71f+.29f*Sin(cold);
        Wash(Sigil.Foam,feet,48,11,.043f*dir,Cold,.64f,t*.21f,.26f);
        GuestCel(1,pose,feet,1,tilt,57);
        var tip=feet+ShoreCalls.Antler(dir,depth,tilt);
        float tension=voice.Stage==Turn.Hearing?depth*3:singing&&age<0?
            VFXEasing.EaseInCubic(Unit(1+age/(float)voice.Dip)):0;
        Lamp(tip,Cold,11+9*tension,.26f*attention*breath+.5f*tension);
        var perch=feet+voice.Perch();
        float flight=answer?Unit(voice.Age/(float)(singing?voice.Duration:26)):0;
        float soar=4*flight*(1-flight);
        if(!quiet&&answer&&voice.Age>1){
            Span<Vector2> arc=stackalloc Vector2[14];
            int n=Math.Min(arc.Length,voice.Age+1);
            for(int i=0;i<n;i++)arc[i]=feet+voice.Perch(i)-Y(6);
            TideFX.Trail(arc[..n],8,Cold,alpha*.49f*Glass.Flash,t*.67f,Quint((flight-.62f)/.38f));
        }
        int wing=answer?(int)(8+32*flight):8+(int)Round(1.4f*Sin(cold));
        int look=dir;
        float turn=.027f*Sin(cold)+.18f*look*soar*Cos(PI*flight);
        GuestCel(0,wing,perch-X(look*2),.46f,turn,52,look>0);
        if(!quiet&&answer){
            var plume=perch+new Vector2(-dir*9,-7);
            Tissue(BranchLaw.Pinion,Sigil.Feather,plume,26,9,dir*.31f,Cold,.65f*soar,flight,.73f*Quint(flight),dir>0);
        }
        if((uint)age>=20)return;
        float outward=Rise((age+1)/18f);
        float tear=Quint((age-5)/15f);
        if(age<3)TideFX.Flash(tip,19,Cold,age,.71f*alpha);
        if(quiet)return;
        var track=feet+X(dir*8);
        Wash(Sigil.SmokePuff,track+X(dir*5*outward),47*outward,19*outward,-dir*.16f,Cold,.56f*(1-tear),t*.31f,tear);
        Wash(Sigil.Crest,track+X(dir*14*outward),39*outward,11+6*outward,dir*-.11f,Cold,.83f*(1-tear),t*.74f,tear);
        Wash(Sigil.SlashArc,tip+X(dir*6*outward),27*outward,19*outward,.14f*dir+age*.018f,Honey,.53f*(1-tear),-t*.73f,tear);
        if(age<3)CustomParticleSystem.Ambient(0x5A240100+voice.Which,track,
            new Vector2(dir*1.51f,-1.9f),Sigil.Foam,Cold,4,1.62f,22,7,.129f);
    }

    void LittlePassenger(Vector2 house,in ShoreCalls visitor)
    {
        var sill=house+Y(24);
        float open=visitor.Opening;
        int age=visitor.StrikeAge;
        int dir=visitor.Side==0?1:visitor.Side;
        float sway=ShorePhrases.Round(t,969);
        bool dear=visitor.Stage==Turn.None?ShoreBook.HasSnowGuest:visitor.Fawn;
        // First draw the whole station, then clip the guest at the sill.
        // The counter stays level. Its guest actually peeks over the lip.
        b.Draw(Ink.Art("Aftermath/Waystation"),new Vector2(Round(house.X),Round(house.Y)),
            null,Color.White*alpha,0,new Vector2(64),1,SpriteEffects.None,0);
        float wake=age is >=-5 and <=29?Sin(PI*Unit((age+5)/34f)):0;
        if(dear){
            float scale=.501f;
            float height=4.4f+21*open+1.5f*Sin(sway);
            int rows=(int)(5+height/scale);
            var p=sill-Y(height)+X(1+dir*2*wake);
            GuestCel(1,(int)Round(13*wake),p,scale,-.046f*wake,5,false,rows);
        }else{
            float height=4+18*open+.91f*Sin(sway);
            float lift=11*wake;
            var p=sill-Y(height+lift)+X(2*wake*dir);
            GuestCel(0,(int)Round(8+1.5f*Sin(sway)+15*wake),p,.52f,.16f*wake,10,dir>0,(int)(10+(height+lift)/.52f));
        }
        // Cover the translated lower edge with the real counter strip.
        b.Draw(Ink.Art("Aftermath/Waystation"),new Vector2(Round(house.X)-37,Round(house.Y)+23),
            new Rectangle(27,87,74,9),Color.White*alpha);
    }

    void WaitingRoom(in ShoreSite site,Vector2 a,float day,float attention)
    {
        var visit=GuestAt(6,site);
        var house=a+new Vector2(-92,-20);
        LittlePassenger(house,visit);
        int age=visit.StrikeAge;
        float opening=visit.Opening;
        var clock=a-Y(72);
        var light=Terraria.Main.dayTime?Honey:Cold;
        float swing=ShorePhrases.Round(t,886);
        float gong=age is >=0 and <39?Sin(.365f*age)*(1-Quint((age-4)/35f)):0;
        // The clock, both bell hooks and the ticket clip stay with this
        // station, not the camera or moving cart.
        Pole(a+Y(28),Honey);
        Timepiece(clock,day,light);
        for(int sign=-1;sign<=1;sign+=2){
            var p=a+ShoreCalls.BellSocket(sign);
            var hue=sign<0?Honey:Sea;
            var eye=p-Y(11);
            Seam(clock+X(12*sign),eye,Y(6),hue,.77f,5);
            bool called=visit.Stage==Turn.Check&&visit.Side==sign;
            float strike=called?gong:0;
            float angle=.039f*Sin(swing+sign)-.39f*strike*sign;
            float charge=called&&age<0?VFXEasing.EaseInCubic(Unit(1+age/12f)):0;
            int frame=(int)Round(3.6f+2.1f*Sin(swing+sign)+strike*4);
            GuestCel(3,frame,eye,.52f,angle,9);
            Lamp(eye,hue,11+12*charge,.26f*attention+.37f*opening+.31f*charge);
        }
        if(opening<=.001f)return;
        if(age<=4){
            bool travel=visit.Stage==Turn.Check;
            int side=visit.Side;
            var p=a+visit.Ticket();
            var ink=side>0?Sea:Honey;
            if(!quiet&&travel&&visit.Age>1){
                Span<Vector2> tail=stackalloc Vector2[14];
                int n=Math.Min(tail.Length,visit.Age+1);
                for(int i=0;i<n;i++)tail[i]=a+visit.Ticket(i);
                TideFX.Trail(tail[..n],10,ink,.69f*alpha*Glass.Flash,t*.48f,Quint((age+2)/7f));
            }
            float f=travel?Unit(visit.Age/(float)visit.Stamp):0;
            float tilt=.067f*Sin(swing)+side*Sin(PI*f)*(visit.Returning?-.85f:.36f);
            int frame=(int)(ShorePhrases.Cycle(t,1569)*16)+ (int)(19*f);
            int clip=(int)(64*(travel?1-Quint((age+1)/6f):opening));
            GuestCel(2,frame,p,.54f,tilt,32,side<0,clip);
        }
        if((uint)age>=28)return;
        var lip=a+ShoreCalls.BellSocket(visit.Side);
        var c=visit.Side<0?Honey:Sea;
        float expand=Rise((age+1)/18f),loss=Quint((age-6)/22f);
        Wash(Sigil.SmokePuff,lip,32+7*expand,13+6*expand,.23f,c,.62f*(1-loss),t*.43f,loss);
        if(age<3)TideFX.Flash(lip,25,c,age,.72f*alpha);
        if(quiet)return;
        Wash(Sigil.TornRing,lip,55*expand,29*expand,.13f+age*.024f,c,.72f*(1-loss),t*.55f,loss,true);
        Wash(Sigil.SlashArc,lip+X(5*visit.Side),37*expand,27*expand,.29f-age*.015f,Honey,.44f*(1-loss),-t*.61f,loss);
        if(age<3)CustomParticleSystem.Ambient(0x5A240210+visit.Side,lip,
            new Vector2(visit.Side*1.5f,-1.07f),Sigil.Shard,c,4,2.07f,26,7,.119f);
    }
}
