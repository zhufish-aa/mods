using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

internal readonly record struct Playbill(int Age,int Climax,int Hold,int Rest,int Length,int Accent)
{
    internal bool Declared=>Climax>=Hold&&Hold is >=15 and <=30&&Rest>Climax&&Length-Rest is >=0 and <=90&&Age>=0&&Age<Length;
    internal int ToBeat=>Climax-Age;
    internal bool Arrest=>Declared&&ToBeat>0&&ToBeat<=Hold;
    internal bool Open=>Declared&&Age>=Rest;
}

public abstract partial class TideLord
{
    internal Playbill Bill {get;private set;}
    sbyte curtainSide=1;
    int breathedAt=-1100,punchedAt=-1100;
    internal float LampGain{
        get{
            if(escaping!=0)return 0;
            if(Tick<0)return Phase>0?House17.Intensity(Tick,20):0;
            return Bill.Declared?House17.Intensity(Bill.Age-Bill.Climax,Bill.Hold,false):0;
        }
    }
    internal void NoteSide(sbyte side){if(!Authority&&side is 1 or -1)curtainSide=side;}
    // A fixed side is chosen by the host once. Never chase a change of
    // facing across the player's head or turn this non-contact pose into a hit.
    void EnterScene(){
        curtainSide=(sbyte)(C.X<P.X?-1:1);
        breathedAt=punchedAt=-1100;
    }
    void TakeStage(){
        float q=Unit((60+Tick)/59f),s=curtainSide;
        var goal=Index switch{
            0=>X(144*s,-112),1=>X(-170*s,-162),2=>X(226*s,-147),3=>X(115*s,-161),4=>X(196*s,-86),
            5=>X(-264,-132),6=>X(244,-112),7=>X(0,-210),8=>X(185,-222),9=>X(-278,-92),
            10=>X(-54,-188),11=>X(-168*s,-165),12=>X(238*s,-127),13=>X(0,-206),14=>X(208*s,-163),
            15=>X(-89*s,-183),16=>X(192*s,-156),17=>X(-162*s,-110),18=>X(0,-211),
            _=>Phase switch{1=>X(-248,-171),2=>X(214,-164),_=>X(-158,-205)}
        };
        float rest=EaseInOutQuint((q-.39f)/.34f);
        var delta=P+goal+X(0,(1-rest)*-27*Sin(PI*q))-C;
        float limit=18+(1-rest)*7+MathHelper.Clamp((delta.Length()-301)*.032f,0,27);
        NPC.velocity=Vector2.Lerp(NPC.velocity,To(delta,Min(limit,delta.Length()*.145f)),.174f+.08f*rest);
        NPC.spriteDirection=goal.X<0||Index==7?1:-1;
        float lift=Sin(PI*Unit(q*1.21f)),outro=Sin(PI*Unit((q-.58f)/.42f));
        float angle=Index switch{
            0=>s*(.10f*lift-.085f*outro),1=>-.13f*s*lift,2=>s*(.22f*lift-.07f*outro),3=>-.035f*s*outro,
            4=>s*(-.16f*lift+.12f*outro),5=>-.23f*lift,6=>.28f*lift,7=>0,8=>-.33f*lift,9=>-.14f*lift,
            10=>.105f*Sin(q*Tau),11=>s*.096f*Sin(q*Tau),12=>s*(-.27f*lift+.20f*outro),13=>.028f*lift,
            14=>s*(.18f*lift-.12f*outro),15=>s*-.087f*lift,16=>s*(.37f*lift-.21f*outro),
            17=>s*-.10f*lift,18=>.316f*Sin(q*Tau),_=>-.07f*lift+.032f*outro
        };
        NPC.rotation=MathHelper.Lerp(NPC.rotation,angle,.21f);
    }
    void FollowScore(){
        if(Main.dedServ||Main.gameMenu||!Main.LocalPlayer.active||Main.LocalPlayer.dead)return;
        bool curtain=Tick<0&&Phase!=0;
        if(!curtain&&!Bill.Declared)return;
        int key=Phase*1000000+(curtain?-22:Tick+Bill.ToBeat);
        int to=curtain?-22-Tick:Bill.ToBeat,hold=curtain?20:Bill.Hold;
        if(to>=hold-2&&to<=hold&&breathedAt!=key){
            breathedAt=key;
            SoundEngine.PlaySound(House17.Signal(Index) with{Pitch=curtain?-.11f:0,Volume=curtain?.51f:.36f},C);
        }
        if(to==0&&punchedAt!=key){
            punchedAt=key;
            if(Glass.Quiet||Glass.Flash<.7f||Delta.LengthSquared()>1050*1050)return;
            Vector2 dir=To(C-Main.LocalPlayer.Center);
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(C,dir,curtain?1.26f:Index>=14?1.04f:.71f,5.7f,8,1152,"Aftertides.Refrain"));
        }
    }
    protected void SetPiece(int localTick,int climax,int hold,int rest,int length,int accent=0)
        =>Bill=new(localTick,climax,hold,rest,length,accent);
    public (int age,int point,int hold,int rest,int length,int phrase) ReadStage()
        =>Bill.Declared?(Bill.Age,Bill.Climax,Bill.Hold,Bill.Rest,Bill.Length,Bill.Accent):(-1,-1,0,0,0,-1);
    internal void SetLights(Vector2 camera)
    {
        if(escaping!=0||Index==17)return;
        if(Tick<0&&Phase>0)House17.Submit(Index,C,camera,Tick,0,20,60,120,Phase);
        else if(Bill.Declared)House17.Submit(Index,C,camera,Bill.Age,Bill.Climax,Bill.Hold,Bill.Rest,Bill.Length,Bill.Accent);
    }
}

internal static class House17
{
    static readonly SoundStyle?[] breaths=new SoundStyle?[20];
    internal static SoundStyle Signal(int theme)=>breaths[theme]??=new SoundStyle("Aftertides/Sounds/Breathe"+(theme+1).ToString("00"))
        { MaxInstances=2,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest };
    internal static float Intensity(int moment,int hold,bool change=true)
    {
        if(change)return EaseInOutQuint((moment+60)/21f)*(1-EaseInOutQuint((moment+22)/22f));
        return EaseInOutQuint(1+moment/(float)hold)*(1-EaseInOutQuint(moment/15f));
    }
    internal static float Dim(int theme){
        float shade=0;
        foreach(var n in Main.ActiveNPCs)
            if(n.ModNPC is TideLord boss&&boss.Index==theme)shade=Max(shade,boss.LampGain);
        return shade*(Glass.Quiet?.68f:1f);
    }
    internal static void Submit(int theme,Vector2 focus,Vector2 camera,int age,int climax,int hold,int rest,int length,int accent=0)
    {
        if((uint)theme>20||!PrimitiveTrail.Finite(focus)||hold<1)return;
        var ink=theme==20?new Color(6,31,48):Color.Lerp(new Color(6,9,25),Atlas.Data[theme].Pearl,.06f);
        var shadow=new Spectrum(ink,ink,ink);
        int moment=age-climax;
        bool change=age<0;
        float fade=Intensity(moment,hold,change)*(Glass.Quiet?.76f:1f);
        if(fade<=.003f)return;
        Vector2 q=focus-camera;
        TideFX.Stamp(Sigil.SmokePuff,q,new Vector2(890,630),.08f*Sin(age*.034f),shadow,.34f*fade,age*.006f);
        TideFX.Stamp(Sigil.SmokePuff,q+new Vector2(16,27),new Vector2( 764,560),PI+.15f*Cos(age*.031f),shadow,.23f*fade,-age*.005f);
    }
}
