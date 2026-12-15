using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

public sealed partial class ShoreHand
{
    internal int SplashTime,SplashPage=-1;
    internal Vector2 SplashPoint,SplashFlare;
    internal int SplashDirection;
    internal bool SplashFinal;
    // Capture the result's physical origin at acknowledgement time, even if
    // its owner moves away before the visual or a multiplayer snapshot lands.
    void MarkMoment(ShoreBeat result,int i)
    {
        WakeCount=0;
        if(result is ShoreBeat.Fold or ShoreBeat.Discarded or ShoreBeat.Away or ShoreBeat.Open){SplashTime=0;return;}
        if(result is not (ShoreBeat.Win or ShoreBeat.Step or ShoreBeat.Mark or ShoreBeat.Recall or ShoreBeat.Note or ShoreBeat.Turn))return;
        var w=Record;
        var hands=Player.Center+HandOffset-new Vector2(0,2);
        bool signed=result==ShoreBeat.Win;
        Vector2 at=i switch{
            0=>ShoreGround.Swash(w.A)-new Vector2(0,20),
            1=>signed?w.C:w.Step==2?w.B:w.A,
            2=>signed?w.C:hands,
            3=>w.Step<2?w.A:w.B-new Vector2(0,43),
            4=>signed?w.B:hands,
            5=>w.A-new Vector2(29,w.Step*9),
            6=>Player.Center-new Vector2(0,37),
            7=>signed?w.C:w.Step==2?w.B:w.A,
            8=>Player.Center-new Vector2(0,31),
            9=>signed?w.Plane:hands,
            10=>signed?w.A:w.Step==2?w.B:w.Step==3?w.C:w.Step==4?w.LastWing:w.A,
            11=>w.Step==1||signed?w.A:w.Step==2?w.B:w.C,
            12=>signed||w.Step==2?w.B:w.A,
            13=>w.A+new Vector2((System.Math.Clamp(w.Count-1,0,4)-2)*32,-79),
            14=>w.A,
            15=>w.Step==1?w.A:w.Step==2?w.C:w.B,
            16=>signed?Player.Center:w.Step==1?w.A:w.Step==2?w.B:w.C,
            17=>w.Step<2?w.A:signed||w.Step>2?new Vector2(w.B.X+w.LensX(Player.Center),w.A.Y):w.B,
            18=>w.A+new Vector2(signed||result==ShoreBeat.Step?0:System.Math.Sign(Player.Center.X-w.A.X)*51,-86),
            19=>signed?w.A-new Vector2(0,34):hands,
            _=>hands
        };
        SplashPage=i;SplashFinal=signed;SplashTime=42;
        SplashPoint=ShoreWalk.Found(at)?at:hands;
        var offset=SplashPoint-Player.Center;
        SplashFlare=Abs(offset.X)<18&&Abs(offset.Y)<26
            ? new Vector2(SplashPoint.X,Player.Center.Y-36):SplashPoint;
        SplashDirection=Player.direction;
        if(signed)StartWake(i);
    }
}

internal readonly partial struct ShoreInk
{
    // Separate emissions give the release, a strike against actual material,
    // and the last signature different silhouettes, drift and apparent mass.
    readonly record struct Accent(Sigil relief,Sigil pieces,float size,float slope,float speed,float weight,int count);
    static Accent Style(int page)=>page switch {
        0=>new(Sigil.Foam,Sigil.Foam,49,.48f,2.7f,.14f,5),
        1=>new(Sigil.Crest,Sigil.Shard,55,.61f,1.9f,.08f,6),
        2=>new(Sigil.SlashArc,Sigil.Feather,53,.67f,2.7f,-.04f,4),
        3=>new(Sigil.RuneCircle,Sigil.Shard,43,.75f,2.6f,.14f,5),
        4=>new(Sigil.SmokePuff,Sigil.Foam,57,.58f,2.1f,-.06f,6),
        5=>new(Sigil.Crest,Sigil.Shard,45,.69f,2.3f,.15f,5),
        6=>new(Sigil.SlashArc,Sigil.SharpSpark,42,.81f,3.2f,.05f,4),
        7=>new(Sigil.Crest,Sigil.Petal,49,.66f,1.7f,.035f,6),
        8=>new(Sigil.RuneCircle,Sigil.Shard,59,.94f,1.8f,-.04f,4),
        9=>new(Sigil.SlashArc,Sigil.Feather,51,.49f,2.8f,.045f,4),
        10=>new(Sigil.Foam,Sigil.Foam,51,.57f,2.3f,-.07f,6),
        11=>new(Sigil.SmokePuff,Sigil.SharpSpark,45,.8f,1.7f,-.07f,5),
        12=>new(Sigil.SlashArc,Sigil.SharpSpark,54,.51f,3.6f,.025f,5),
        13=>new(Sigil.Crest,Sigil.Feather,39,.77f,2.1f,-.05f,4),
        14=>new(Sigil.RuneCircle,Sigil.Petal,64,.85f,2.8f,.06f,6),
        15=>new(Sigil.Crest,Sigil.Petal,45,.6f,1.65f,-.04f,5),
        16=>new(Sigil.Crest,Sigil.Shard,58,.89f,3.3f,.105f,6),
        17=>new(Sigil.Foam,Sigil.Foam,62,.43f,2.6f,.18f,6),
        18=>new(Sigil.RuneCircle,Sigil.Shard,54,.81f,2.3f,.14f,5),
        _=>new(Sigil.Crest,Sigil.Feather,68,.82f,2.9f,.055f,6)
    };
    internal void Afterglow(ShoreHand h,Vector2 camera)
    {
        int i=h.SplashPage,age=42-h.SplashTime;
        var at=h.SplashPoint-camera;
        var motif=Style(i);
        float scale=h.SplashFinal?1:.72f;
        float diameter=motif.size*scale;
        float strike=Rise((age+1)/15f);
        float erosion=Quint((age-13)/29f);
        float fade=1-erosion;
        Spectrum c=i==4&&h.SplashFinal?Sea:tone;
        Spectrum second=i is 5 or 9 or 13 or 17?Cold:i is 0 or 4 or 7 or 14?Sea:Honey;
        // Plate held under every impact, even when the held object is an
        // unlit brass flag or piece of paper. Its axis follows the drift.
        var bed=i is 0 or 10 or 17?Sigil.Foam:i is 3 or 5 or 6 or 18?Sigil.Fissure:Sigil.SmokePuff;
        float baseScale=.73f+.44f*strike;
        Wash(bed,at+Y(4),diameter*baseScale,diameter*motif.slope*.66f*baseScale,
            -.18f+age*.004f,c,.54f*fade,-t*.21f,erosion);
        Wash(motif.relief,at,diameter*strike,diameter*strike*motif.slope,.08f+age*.018f,
            c,.77f*fade,t*.33f,erosion);
        // L3: four game ticks, not four render callbacks.
        // Keep the bed and wake attached to the sample. A sample inside
        // the actor's silhouette sends its spark up into the open instead.
        var flare=h.SplashFlare-camera;
        if(flare!=at&&age<13)Cord(flare,at,c,2,7,.65f*(1-Quint(age/13f)));
        if(age<4)TideFX.Flash(flare,diameter*.85f,c,age,alpha*.89f);
        // L4: two slightly out-of-phase wakes, not a scaled outline.
        Wash(Sigil.TornRing,at,diameter*1.36f*strike,diameter*motif.slope*1.20f*strike,
            -.21f+age*.009f,second,.55f*fade,t*.47f,erosion,true);
        Refrain(h,camera,at,flare,age,diameter);
        // L5: one emission keyed by player and activity. The shared pool
        // de-duplicates a flash spanning multiple raster frames.
        if(age<4){
            int key=0x5A120000+(h.Player.whoAmI<<6)+i;
            var drift=i switch{
                2 or 9=>new Vector2(-h.SplashDirection*.86f,-.34f),
                12=>new Vector2(h.SplashDirection*1.4f,-.23f),
                0 or 4 or 5 or 17=>new Vector2(0,-1.62f),
                _=>new Vector2(0,-.64f)
            };
            CustomParticleSystem.Ambient(key,flare,drift,motif.pieces,c,motif.count,motif.speed*scale,31,11*scale,motif.weight);
        }
    }
}
