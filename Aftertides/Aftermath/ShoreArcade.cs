using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.ShorePrint;
namespace Aftertides;

public sealed partial class ShoreHand
{
    internal ShoreYard Yard;
    void ReadFootsteps()
    {
        if(Main.dedServ||Player.whoAmI!=Main.myPlayer)return;
        int sound=ShoreBook.StepYard(this);
        if(sound==0)return;
        Soundboard.Chime(Player.Center,sound);
        if(!Yard.LastStep)return;
        // Only the owner gets a time. This is a personal comparison,
        // never a leaderboard or a packet that can grant a reward.
        int ticks=Yard.Difference;
        string length=$"{Yard.Elapsed/60f:0.00}s";
        string amount=$"{Abs(ticks)/60f:0.00}s";
        string place=ticks==0?Atlas.L("同刻","In step"):
            ticks<0?Atlas.L($"早 {amount}",$"{amount} early"):Atlas.L($"晚 {amount}",$"{amount} late");
        CombatText.NewText(Player.Hitbox,Abs(ticks)<=30?new Color(131,247,214):new Color(255,205,125),
            length+"  "+place);
    }
}

public sealed partial class ShoreBook
{
    // The nearest visible scene has the floor. Once a runner clocks in,
    // keep that lane through its far end; a long route may leave the
    // original 570 px viewing circle or go past other souvenirs.
    internal static int StepYard(ShoreHand h)
    {
        ref var yard=ref h.Yard;
        var p=h.Player;
        if(h.Page>=0||h.Finished||h.EchoTime!=0||!h.Undisturbed||!Alive(p)||
           !CanPlay(p.Center,yard)||Busy(p)){
            yard=default;return 0;
        }
        int index=yard.State!=ShoreYard.Act.Off?yard.Page:NearSite(p.Center,Main.GlobalTimeWrappedHourly,out _);
        if(index is not (5 or 6 or 12 or 13 or 19)||!Done(index)||sites[index].Root==0){
            yard=default;return 0;
        }
        var s=sites[index];
        if(index is 5 or 6 or 19&&!ShoreGround.Maintained(index,s)){yard=default;return 0;}
        // A signature is enough to recognise this passenger. Never read
        // tiles at the snow site from an unloaded, distant world section.
        bool snow=index==6&&HasSnowGuest;
        int drive=(p.controlRight?1:0)-(p.controlLeft?1:0);
        return yard.Step(index,s.A,s.B,s.Splits,s.Mood,ShoreGround.Motion(p),endings,p.controlJump||p.jump>0,
            p.controlDown,p.onTrack,drive,snow);
    }
    internal static int Delivered=>endings;
    internal static bool HasSnowGuest=>Done(5)&&sites[5].Root!=0;
    static bool NearWindow(Vector2 p)=>
        HasSnowGuest&&ShoreWalk.Close(p,sites[5].A,244)||
        Done(6)&&sites[6].Root!=0&&ShoreWalk.Close(p,sites[6].A,244);
    static bool NearPost(Vector2 p)=>sites[19].Root!=0&&endings>0&&Done(19)&&ShoreWalk.Close(p,sites[19].A,256);
    static bool CanPlay(Vector2 p,in ShoreYard yard)
    {
        if(yard.State!=ShoreYard.Act.Off)return true;
        return HasSnowGuest&&ShoreCalls.AtSnow(p-sites[5].A)||
               Done(6)&&sites[6].Root!=0&&ShoreWalk.Close(p,sites[6].A,182)||
               Done(12)&&sites[12].Splits.Recorded&&ShoreWalk.Close(p,sites[12].A,30)||
               Done(13)&&sites[13].Root!=0&&ShoreWalk.Close(p,sites[13].A,115)||
               NearPost(p)&&ShorePost.Station(p-sites[19].A)!=0;
    }
    static int HeldSite(out float opacity)
    {
        opacity=0;
        if(Local is not { } h||!h.Yard.Focus)return -1;
        var yard=h.Yard;
        var s=sites[yard.Page];
        if(!Done(yard.Page)||s.Root==0||!yard.At(yard.Page,s.A,s.B,s.Splits,s.Mood))return -1;
        if(yard.Page is 5 or 6&&(!ShoreGround.Maintained(yard.Page,s)||yard.Page==6&&yard.Calls.Fawn!=HasSnowGuest))return -1;
        if(yard.Page==19&&(yard.Post.Edition!=endings||!ShoreGround.Maintained(19,s)))return -1;
        opacity=.94f;return yard.Page;
    }
}

internal readonly partial struct ShoreInk
{
    void RaceAt(in ShoreSite site,Vector2 a,Vector2 z,Vector2 visitor)
    {
        var course=z-a;
        var compact=course;
        if(compact.LengthSquared()>181*181)compact*=181/compact.Length();
        var pair=site.Splits;
        int diff=pair.Recorded?pair.Repeat-pair.Outbound:site.Mood;
        var first=ShorePhrases.Run(t,compact,diff,false);
        var other=ShorePhrases.Run(t,compact,diff,true);
        var yard=ShoreBook.Local?.Yard??default;
        float ready=0;
        if(pair.Recorded&&yard.Focus&&yard.At(12,site.A,site.B,pair,site.Mood)){
            ready=yard.Tension;
            // Fade the far scene at its own gate instead of pulling a runner
            // back by hundreds of tiles when the visitor keeps travelling.
            float release=yard.State==ShoreYard.Act.Finish?
                Quint(Max((yard.Age-60)/36f,(Vector2.Distance(visitor,site.B)-129)/96)):0;
            if(release>0){
                if(release<1)new ShoreInk(b,12,t,alpha*(1-release)).ClockPair(a,z,course,
                    ShorePhrases.Pace(t,course,pair.Outbound,false,yard),
                    ShorePhrases.Pace(t,course,pair.Repeat,true,yard),1,yard);
                new ShoreInk(b,12,t,alpha*release).ClockPair(a,z,course,first,other,0,default);
                return;
            }
            first=ShorePhrases.Blend(first,ShorePhrases.Pace(t,course,pair.Outbound,false,yard),ready);
            other=ShorePhrases.Blend(other,ShorePhrases.Pace(t,course,pair.Repeat,true,yard),ready);
        }
        ClockPair(a,z,course,first,other,ready,yard);
    }
    void ClockPair(Vector2 a,Vector2 z,Vector2 course,ShorePhrases.Runner first,
        ShorePhrases.Runner other,float ready,in ShoreYard yard)
    {
        Pole(a+Y(21),Sea);
        if(ready>.01f){
            var flag=z+Y(21);
            Cel(SignalFlag,flag-X(12)-Y(18),1.84f,-.03f*Sin(t*3.4f),ready,true);
            Lamp(z-Y(16),Honey,14,.69f*ready);
            if(yard.State==ShoreYard.Act.Finish){
                int ticks=yard.Age;
                float flare=ticks<3?1:1-Quint((ticks-3)/16f);
                var c=Abs(yard.Difference)<=30?Green:yard.Difference<0?Honey:Cold;
                Lamp(flag-Y(36),c,25,flare);
                if(!quiet&&ticks<26){
                    var p=flag-Y(36);
                    float spread=Rise(ticks/18f);
                    Wash(Sigil.TornRing,p,24+65*spread,18+25*spread,.16f+t*.3f,c,.47f*flare,t*.55f,1-flare);
                    Wash(Sigil.SlashArc,p+Y(7*spread),39+45*spread,18+30*spread,-.31f-t*.4f,c,.34f*flare,t*.29f,1-flare);
                    for(int side=-1;side<=1;side+=2){
                        float angle=side*.51f-.82f;
                        var wing=p+new Vector2(side*spread*24,-18*spread+.021f*ticks*ticks);
                        Tissue(BranchLaw.Pinion,Sigil.Feather,wing,22,9,angle,c,.56f*flare,spread,1-flare,side<0);
                    }
                }
            }
        }
        var lead=a+first.At;var answer=a+other.At;
        Timepiece(lead,first.Hand,Honey);
        Lamp(lead+new Vector2(-3,-10),Honey,19,.84f*first.Strike);
        Cel(North,answer,.68f+.12f*other.Turn+.37f*ready,other.Hand*.72f,tint:Sea.Core);
        Lamp(answer,Sea,18,.47f+.46f*other.Strike);
        if(quiet)return;
        float bearing=Atan2(course.Y,course.X);
        var dir=D(bearing);
        Tissue(BranchLaw.Pinion,Sigil.Feather,lead-dir*(18*first.Air),
            33,17,bearing,Honey,.49f*Abs(first.Air),Abs(first.Air),.16f,first.Air<0);
        Tissue(BranchLaw.Pinion,Sigil.Feather,answer-dir*(11*other.Air),
            28,13,bearing,Sea,.53f*Abs(other.Air),Abs(other.Air),.11f,other.Air<0);
        Wash(Sigil.Foam,lead+Y(14),45,10,0,Honey,.51f*first.Turn,t*.9f,.16f);
        Wash(Sigil.Foam,answer+Y(6),29,8,0,Sea,.47f*other.Turn,t*.8f,.11f);
    }
    void SoundingSteps(in ShoreSite site,Vector2 a,Vector2 away)
    {
        var yard=ShoreBook.Local?.Yard??default;
        bool held=yard.Focus&&yard.At(13,site.A,site.B,site.Splits,site.Mood);
        float open=held?1:ShoreWalk.Ease((236-away.Length())/115);
        float gap=18+(ShoreYard.PitchGap-18)*open;
        for(int n=0;n<5;n++){
            int pitch=ShoreWalk.Tone(site.Mood,n);
            float x=(n-2)*gap;
            var anchor=a+new Vector2(x,-52-7*open+8*(1-pitch));
            var note=ShorePhrases.Strum(t,n);
            if(held){
                var pick=ShorePhrases.Pick(yard.NoteAge(n));
                if(yard.State==ShoreYard.Act.Waiting){
                    float f=yard.Tension;
                    float wind=yard.Key==n?f*f*f:0;
                    note=new ShorePhrases.Pluck(note.Raise*(1-f)-1.9f*wind,note.Energy*(1-f)+.23f*wind,
                        note.Flash*(1-f),note.Ring*(1-f),note.Lean*(1-f)+.08f*wind);
                }else note=pick;
            }
            Plucked(anchor,pitch,note);
            if(open<.02f)continue;
            // A foot or a jump articulates this fret. On return the five
            // pitches stay attached to their original world positions.
            float touched=held&&yard.Key==n?yard.Tension:0;
            var toe=a+new Vector2(x,13+3*touched-3*note.Energy);
            var ink=pitch==0?Cold:pitch==1?Sea:Honey;
            Cel(Clip,toe,.89f+.17f*touched,.04f*Sin(ShorePhrases.Round(t,700)+n),open*(.55f+.42f*touched),
                tint:Color.Lerp(ink.Body,ink.Core,touched));
            if(quiet)continue;
            var damp=held?note.Energy:0;
            if(damp>0){
                Wash(Sigil.Crest,toe,28+7*note.Ring,10,-.09f,ink,.71f*damp,t*.4f,1-note.Ring);
                float age=yard.NoteAge(n);
                if(age<=27){
                    float flight=Rise(age/28f);
                    var point=Vector2.Lerp(toe,anchor,flight)+X((n%2==0?-1:1)*7*Sin(PI*flight));
                    Tissue(BranchLaw.Pinion,Sigil.Feather,point,9+4*flight,18+7*damp,
                        (n%2==0?-.54f:.54f)*Cos(PI*flight),ink,.71f*damp*(1-Quint(age/26)),flight,1-note.Ring);
                }
            }
        }
    }
}
