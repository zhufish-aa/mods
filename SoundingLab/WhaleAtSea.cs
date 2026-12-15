using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// SoundingLab only. Active exclusively inside the guarded DriftglassPace fixture.
// Never put this interpreter (or its input flags) in the shipping mod.
public sealed class WhaleAtSeaInput : ModPlayer
{
    public override bool PreItemCheck()
    {
        WhaleManifest.Active?.Interpret(Player);
        return true;
    }
    public override void OnHitByNPC(NPC n,Player.HurtInfo hit)
    {
        if(Player.whoAmI==0)WhaleManifest.Active?.Struck(n,null,hit.Damage);
    }
    public override void OnHitByProjectile(Projectile q,Player.HurtInfo hit)
    {
        if(Player.whoAmI==0)WhaleManifest.Active?.Struck(null,q,hit.Damage);
    }
    public override void OnHurt(Player.HurtInfo hit)
    {
        if(Player.whoAmI==0)WhaleManifest.Active?.Hurt(hit.Damage);
    }
}
public sealed class WhaleAtSeaContact : GlobalNPC
{
    public override void OnHitByProjectile(NPC n,Projectile p,NPC.HitInfo hit,int amount)
        =>WhaleManifest.Active?.Strike(n,p,amount);
}

// Probe only. The actor-centred screen and 80 px masks match ConductorLog.
// Test every cell through the *production* narrow phase. No NPC, warning,
// trail or friendly projectile is allowed into the occupancy mask.
internal sealed class WhaleField : IDisposable
{
    readonly StreamWriter grid,shots,casts;
    readonly Dictionary<ModProjectile,int> birth=new();
    static StreamWriter New(string path)=>new(new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
    internal WhaleField(string stem)
    {
        grid=New(stem+".field.csv");
        shots=New(stem+".notes.tsv");
        casts=New(stem+".birth.tsv");
        grid.WriteLine("t,hot,on,marked,open,row0,row1,row2,row3,row4,row5,row6,row7,row8");
        shots.WriteLine("tick\tserial\tage\tx256\ty256\thot\ton\tcx\tcy");
        casts.WriteLine("serial\ttick\ttype\tid\tfirstLive\tdamage\tact\tage\tstage\twire");
    }
    static bool Touch(Projectile q,Rectangle rect)=>q.ModProjectile.Colliding(q.Hitbox,rect)==true;
    internal void Sample(int k,Player player,Whalebinder boss)
    {
        var eye=new Rectangle((int)player.Center.X-640,(int)player.Center.Y-360,1280,720);
        Span<int> rows=stackalloc int[9];rows.Clear();
        int hot=0,on=0;
        foreach(var q in T.ActiveProjectiles)
        {
            if(!q.hostile||q.damage<=0||q.ModProjectile is not (WhalebinderNote or WhalebinderQuill))continue;
            var note=q.ModProjectile as WhalebinderNote;
            var quill=q.ModProjectile as WhalebinderQuill;
            int age=note?.BeatIndex??quill.Beat;
            if(!birth.TryGetValue(q.ModProjectile,out int serial))
            {
                serial=birth.Count;birth.Add(q.ModProjectile,serial);
                using var bytes=new MemoryStream();
                using var wire=new BinaryWriter(bytes);
                q.ModProjectile.SendExtraAI(wire);wire.Flush();
                int first=note!=null?note.Warning+1:quill.ArmsAt;
                string form=note?.Form??"Quill";
                casts.WriteLine($"{serial}\t{k}\t{form}\t{q.identity}\t{first}\t{q.damage}\t{boss.ActionName}\t{boss.ActionTick}\t{boss.Movement}\t{Convert.ToBase64String(bytes.ToArray())}");
            }
            bool active=q.ModProjectile.CanDamage()==true;
            bool inside=active&&Touch(q,eye);
            int dx=(int)MathF.Round((q.Center.X-eye.X)*256),dy=(int)MathF.Round((q.Center.Y-eye.Y)*256);
            shots.WriteLine($"{k}\t{serial}\t{age}\t{dx}\t{dy}\t{(active?1:0)}\t{(inside?1:0)}\t{eye.X}\t{eye.Y}");
            if(!active)continue;
            hot++;
            if(!inside)continue;
            on++;
            for(int y=0;y<9;y++)
            {
                if(rows[y]==65535||!Touch(q,new Rectangle(eye.X,eye.Y+80*y,1280,80)))continue;
                for(int x=0;x<16;x++)
                    if((rows[y]&(1<<x))==0&&Touch(q,new Rectangle(eye.X+80*x,eye.Y+80*y,80,80)))
                        rows[y]|=1<<x;
            }
        }
        int used=0;
        foreach(int row in rows)used+=System.Numerics.BitOperations.PopCount((uint)row);
        grid.WriteLine($"{k},{hot},{on},{used},{144-used},{rows[0]},{rows[1]},{rows[2]},{rows[3]},{rows[4]},{rows[5]},{rows[6]},{rows[7]},{rows[8]}");
    }
    public void Dispose(){grid.Dispose();shots.Dispose();casts.Dispose();}
}

internal sealed class WhaleManifest
{
    internal static WhaleManifest Active;
    internal readonly Player Pilot;
    internal readonly NPC Head;
    internal readonly Whalebinder Rope;
    internal readonly Vector2 Home;
    internal readonly int School,Kit,Lane;
    readonly Action<Player> native;
    readonly NPC[] body;
    readonly int[] seen;
    readonly Vector2[] last,drift;
    internal readonly StringBuilder Lines=new(),HitsLog=new();
    internal int Jaw,Broad,Lit,BodyLoss,NoteLoss,FlukeLoss,OtherLoss,NoteTouches,FlukeTouches;
    int touches,flukeTouches,immuneStart;
    internal int RobeOpens,CharmOpens,RobeTicks,CharmTicks;
    int lastRobe,lastCharm;
    int firstGuide,unreadable,cutShort,prevNotice;
    internal int FirstGuides=>firstGuide;
    internal int Outside=>unreadable;
    internal int Cancelled=>cutShort+prevNotice;
    int frame=-1,step=-1;
    bool oldRight,jump,centerSeen;
    Vector2 goal,inside,lead;
    int horizontal,aimed=-1,markCount,weakSeen=-1,lastCommand=-100;
    bool found,guide,sing,clasp,press,request;
    string lastBeat="";
    internal int Steps,Blows,Primary,Answer,Other,Hits,AnswerHits,WeakHits,Scars,Loss,Spent,Requests,Interpreted,
        Seen,Signs,High,Run,PeakHarm,OnScreen,PeakCrew,ShortMana,PeakNotes,TooFar,Stanzas;
    internal float MaxHead,MaxStride;
    internal WhaleManifest(Player a,NPC n,Vector2 home,int kit,int role,int lane)
    {
        Pilot=a;Head=n;Rope=(Whalebinder)n.ModNPC;Home=goal=inside=home;
        School=role;Kit=kit;Lane=lane;
        body=new NPC[Rope.SegmentCount+1];
        seen=new int[body.Length];
        last=new Vector2[body.Length];drift=new Vector2[body.Length];
        body[0]=Head;Array.Fill(seen,-10);
        foreach(var f in T.ActiveNPCs)
            if(f.ModNPC is WhalebinderSpine s && f.realLife==n.whoAmI)body[s.Link]=f;
        if(body.Any(v=>v==null))throw new InvalidOperationException("Missing spine at launch");
        native=typeof(Player).GetMethod("ItemCheck_ManageRightClickFeatures",
            BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,Type.EmptyTypes,null)!
            .CreateDelegate<Action<Player>>();
        HitsLog.AppendLine("tick\tdirection\tkind\tidentity\tshape\tvoice\tindex\tpart\tdamage\tarc\tact\tphase\tpx\tpy\tqx\tqy");
        Lines.AppendLine("tick\tact\tage\tstage\tpx\tpy\tvx\tvy\ttx\tty\tmove\tjump\tleft\tright\tmouseX\tmouseY\ttarget\tguide\tvisible\talt\tuse\tanim\tlife\tmana\tarrows\tpotions\tblues\tcrew\tbx\tby\tboss\tweak\tknot\tcuts\tescapes\tlive\tseenLive\twound\tprimary\tanswer\tother\thits\tanswerHits\tweakHits\tnoteTouch\tflukeTouch\timmuneStart\timmuneEnd\tbodyLoss\tnoteLoss\tflukeLoss\totherLoss\tpattern\tdressSeek\tdressOpen\tdressRest\tcharmSeek\tcharmOpen\tcharmRest\tcost1000\tguard1000\tspeed1000");
    }
    internal void Interpret(Player a)
    {
        if(!ReferenceEquals(a,Pilot)||frame<0||step==frame)return;
        if(!T.dedServ||!LocalHands.Rig||T.netMode!=NetmodeID.Server||a.whoAmI!=0)
            throw new InvalidOperationException("Whale interpreter outside fixture");
        step=frame;Steps++;
        int before=T.myPlayer;
        try
        {
            T.myPlayer=0;
            // Dedicated Player.Update omits the local input interpreter. Invoke
            // the very same routine from this tModLoader build; no manual alt,
            // animation, use-time, target, release, ammo or projectile injection.
            if(a.mount.Type!=8)native(a);
            if(request && (a.altFunctionUse==1||a.altFunctionUse==2))Interpreted++;
        }
        finally{T.myPlayer=before;}
    }
    internal void Strike(NPC n,Projectile p,int amount)
    {
        if(frame<0||p.owner!=0||n.ModNPC is not (Whalebinder or WhalebinderSpine))return;
        if(n!=Head && n.realLife!=Head.whoAmI && n.ModNPC is not WhalebinderSpine)return;
        Hits++;
        var section=n.ModNPC is WhalebinderSpine spine?spine.Link:0;
        bool lit=section!=0 && section==Rope.WeakLink;
        string where=section==0?"Jaw":lit?"Lit":"Scale";
        if((Lane==9 || Lane==12) && Visible(n.Center))lastTouch=n.Center-Pilot.Center;
        if(section==0)Jaw+=amount;else if(lit)Lit+=amount;else Broad+=amount;
        string tag=p.ModProjectile?.Name??p.type.ToString();
        int mode=p.ModProjectile is WhaleInk wi?wi.Voice:(int)p.ai[1];
        HitsLog.AppendLine($"{frame}\tout\t{tag}\t{p.identity}\t{(int)p.ai[0]}\t{mode}\t{section}\t{where}\t{amount}\t{p.numHits}\t{Rope.ActionName}\t{Rope.Movement}\t{(int)(Pilot.Center.X-Home.X)}\t{(int)(Pilot.Center.Y-Home.Y)}\t{(int)(n.Center.X-Home.X)}\t{(int)(n.Center.Y-Home.Y)}");
        if(n.ModNPC is WhalebinderSpine b && b.Link==Rope.WeakLink)WeakHits++;
        switch(p.ModProjectile)
        {
            case WhaleEdge {Voice:1}:
            case WhaleArrow {Voice:2}:
            case WhaleTide:
            case WhaleSinger {Answering:true}: Answer+=amount;AnswerHits++;break;
            case WhaleEdge:
            case WhaleArrow:
            case WhaleLeaf:
            case WhaleSinger: Primary+=amount;break;
            default: Other+=amount;break;
        }
    }
    internal void Struck(NPC n,Projectile q,int damage)
    {
        string source;
        if(n!=null){BodyLoss+=damage;source=n.ModNPC is Whalebinder?"Jaw":"Scale";}
        else if(q.ModProjectile is WhalebinderNote note){NoteLoss+=damage;source=note.Form;}
        else if(q.ModProjectile is WhalebinderQuill){FlukeLoss+=damage;source="Scute";}
        else {OtherLoss+=damage;source="Else";}
        var where=n?.Center??q.Center;
        int section=n?.ModNPC is WhalebinderSpine s?s.Link:0;
        string tag=n?.ModNPC?.Name??q?.ModProjectile?.Name??"Vanilla";
        HitsLog.AppendLine($"{frame}\tin\t{tag}\t{q?.identity??-1}\t0\t0\t{section}\t{source}\t{damage}\t0\t{Rope.ActionName}\t{Rope.Movement}\t{(int)(Pilot.Center.X-Home.X)}\t{(int)(Pilot.Center.Y-Home.Y)}\t{(int)(where.X-Home.X)}\t{(int)(where.Y-Home.Y)}");
    }
    int hurt;
    internal void Hurt(int damage){hurt+=damage;Loss+=damage;Scars++;}
    bool Visible(Vector2 p)
    {
        var d=p-Pilot.Center;
        return Math.Abs(d.X)<T.screenWidth*.5f-16 && Math.Abs(d.Y)<T.screenHeight*.5f-22;
    }
    static Vector2 Normal(Vector2 d)=>d.LengthSquared()>1?Vector2.Normalize(d):Vector2.UnitX;

    // Counterfactuals. Policy 5 is exactly the same D/A/space string for
    // every profession, including in different attacks and on different
    // seeds. Policy 6 is still deaf to the fight, but corrects for inertia.
    // Policy 7 reacts to the blue fins at one shared lag; it never pursues.
    // Policy 8 uses exactly policy 7, but cuts back as soon as a *visible*
    // jaw has swept past the pilot's original position. Policy 9 varies
    // movement on safe phrases only, using the worn suit's public prompt.
    Vector2 bait,oar,garmentAim,lastTouch;
    float nearestBait;
    int early=-1,lastPrompt,threadAt=-1,leaning,shuttle;
    internal int EarlySteps;
    bool primed;
    // 10/11/12/13 pair exactly with 7/8/9/1. Only change: if the first
    // pair of visible blue fins lies beneath the pier, read the SECOND
    // pair already drawn by Channels, not a future point on the path.
    int Policy=>Lane switch{10=>7,11=>8,12=>9,13=>1,_=>Lane};
    static readonly FieldInfo scoreSheet=typeof(WhalebinderNote).GetField("plan",BindingFlags.Instance|BindingFlags.NonPublic);
    static readonly PropertyInfo facing=scoreSheet.FieldType.GetProperty("Along");
    static readonly PropertyInfo centerWater=scoreSheet.FieldType.GetProperty("Focus");
    int lastChoice=-1;
    Vector2 chosen;
    internal int GroundChoices,Changes,HiddenBanks;
    Vector2 Bank(Vector2 water,int age,int lag)
    {
        if(Lane<10)return water;
        int phrase=frame-age;
        if(lastChoice==phrase)return chosen;
        if(age<lag)return water;
        lastChoice=phrase;chosen=water;
        if(water.Y<=Home.Y+3)return chosen;
        ++GroundChoices;
        foreach(var q in T.ActiveProjectiles)
        {
            if(q.ModProjectile is not WhalebinderNote {First:true,Form:"Shuttle",BeatIndex:>0} note)continue;
            var ink=scoreSheet.GetValue(note);
            var axis=(Vector2)facing.GetValue(ink);
            var midpoint=(Vector2)centerWater.GetValue(ink);
            var other=midpoint*2-water;
            float span=119+13*(.5f+.5f*MathF.Sin(note.BeatIndex*MathF.PI/18.75f));
            if(!Visible(other-axis*span) || !Visible(other+axis*span)){++HiddenBanks;return chosen;}
            if(other.Y<=Home.Y && other.Y>=Home.Y-420 && Math.Abs(other.X-Home.X)<=546 &&
               !Collision.SolidCollision(other-Pilot.Size*.5f,Pilot.width,Pilot.height))
            {
                chosen=other;
                ++Changes;
            }
            return chosen;
        }
        ++HiddenBanks;
        return chosen;
    }
    void FollowJaw(string beat,Vector2 at,int age)
    {
        if(beat is "BiteSign" or "TailSign")
        {
            if(age<=1){bait=at;nearestBait=float.MaxValue;early=-1;primed=true;}
            return;
        }
        if(!primed)return;
        if(beat is not ("Bite" or "Return" or "DrawOff")){primed=false;return;}
        if(early<0 && seen[0]==frame)
        {
            float gap=Vector2.Distance(bait,last[0]);
            if(nearestBait<153 && gap>nearestBait+9){early=frame;++EarlySteps;}
            nearestBait=Math.Min(nearestBait,gap);
        }
        if(early>=0 && frame>=early+3)goal=bait;
    }
    void FollowCloth(string beat,int age,bool exposing)
    {
        var s=Pilot.GetModPlayer<SaltKnots>();
        bool phrase=beat=="Reach" || (exposing && age>=10);
        var at=Pilot.Center;
        if(s.Stage==1 && lastPrompt==0)
        {
            threadAt=frame;
            oar=at;
            var side=lastTouch.LengthSquared()>4?Normal(lastTouch):Normal(lead);
            leaning=shuttle==0?(at.X>Home.X?-1:1):shuttle;
            garmentAim=School switch{
                0=>at-side*85,
                1=>at+new Vector2(leaning*133,-69),
                2=>new Vector2(at.X,Home.Y),
                _=>at+side*91
            };
        }
        if(School==1 && s.Stage==0 && lastPrompt==1)
        {
            float dx=at.X-oar.X;
            if(Math.Abs(dx)>53)shuttle=-Math.Sign(dx);
        }
        lastPrompt=s.Stage;
        if(!phrase || s.Pattern!=School)return;
        if(threadAt>=0 && s.Stage==1 && frame-threadAt>=9 && frame-threadAt<=62)goal=garmentAim;
        else if(School==2 && s.Stage==0 && s.Rest<=8 && found && age<24)
            goal=Home+new Vector2(Math.Clamp(at.X-Home.X,-180,180),-80);
        else if(School==3 && s.Stage==2)goal=at;
    }

    // Only the present lead fins, knot and three nearby strokes are read.
    // No decoded snapshots, RNG, future paths, predicted harm volumes or warp.
    void Look()
    {
        var a=Pilot;var here=a.Center;
        var beat=Rope.ActionName;
        int age=Rope.ActionTick;
        bool exposing=beat is "Broken" or "Freed";
        bool notice=beat is "BiteSign" or "TailSign" or "LoopSign" or "Hitch" or "Hoist";
        guide=notice && age>=1 && Visible(Rope.QuietWater);
        if(lastBeat!=beat)
        {
            cutShort+=prevNotice;prevNotice=notice?1:0;
            if(notice)Signs++;
            if(beat=="Hitch")Stanzas++;
            lastBeat=beat;weakSeen=-1;
        }
        if(notice&&age==1){firstGuide++;prevNotice=0;if(guide)Seen++;else unreadable++;}
        int closest=-1;
        float least=float.MaxValue;
        for(int j=0;j<body.Length;j++)
        {
            NPC f=body[j];
            if(!f.active||f.dontTakeDamage||!Visible(f.Center))continue;
            var d=seen[j]==frame-1?f.Center-last[j]:Vector2.Zero;
            drift[j]=d.LengthSquared()>37*37?Vector2.Zero:d;
            last[j]=f.Center;seen[j]=frame;
            bool lit=Rope.WeakLink==j && j!=0;
            if(lit&&weakSeen<0)weakSeen=frame;
            float r=Vector2.Distance(here,f.Center);
            float price=r+(j==0?exposing?-500:-166:0)+(j>0&&j%5!=0?15:0);
            if(School==0 && Kit>=2 && r>175)price+=Math.Min(285,(r-175)*2);
            if(lit && frame-weakSeen>=9 && Lane is not (2 or 4))price-=School==0?352:960;
            if(price>=least)continue;
            least=price;closest=j;
        }
        aimed=closest;found=closest>=0;
        if(found)
        {
            OnScreen++;
            float span=Vector2.Distance(last[aimed],here);
            int delay=School switch{0=>Kit>=2?12:7,1=>(int)Math.Clamp(span/16,3,20),2=>8,_=>12};
            var slide=drift[aimed]*delay;
            lead=last[aimed]+(slide.LengthSquared()>125*125?Normal(slide)*125:slide)-here;
        }
        else lead=new Vector2(a.direction*90,-20);
        if(Lane==0){goal=here;horizontal=0;jump=false;return;}
        // Four reaction profiles. The player has ordinary solar wings, not
        // free flight: land during the quiet phrases to recover flight time.
        int lag=Policy is 7 or 8?15:School switch{0=>14,1=>16,2=>13,_=>17};
        if(guide && age>=lag)
        {
            if(beat is "LoopSign" or "Hoist"){inside=goal=Rope.QuietWater;centerSeen=true;}
            if(beat is "BiteSign" or "TailSign")goal=beat=="BiteSign"?Bank(Rope.QuietWater,age,lag):Rope.QuietWater;
            if(beat=="Hitch"&&centerSeen)
            {
                var mouth=Rope.QuietWater;
                goal=mouth+Normal(mouth-inside)*106;
            }
        }
        if(beat is "Reach" or "Breach" or "SetStage" || (exposing && age>8))
        {
            bool near=School==0 && Policy is not (7 or 8) && found && (exposing || beat=="Reach");
            float x=near?Math.Clamp(last[aimed].X-Home.X,-325,325):0;
            if(near)x-=Math.Sign(last[aimed].X-here.X)*62;
            goal=Home+new Vector2(x,near&&exposing?Math.Clamp(last[aimed].Y-Home.Y,-305,0):0);
            centerSeen=false;
        }
        // Falsification control: make a plausible bad read. Make only a
        // half-step toward the visible needle instead of threading the gap,
        // then hold it. Judge actual vanilla collisions, not geometric risk.
        if(Lane==4 && guide)
        {
            if(beat is "BiteSign" or "TailSign")
            {
                if(age==lag)inside=Vector2.Lerp(here,Rope.QuietWater,.46f);
                if(age>=lag)goal=inside;
            }
            if(beat=="Hoist"&&age>=lag)
                goal=Rope.QuietWater+(Rope.Movement==1?new Vector2(187,-100):new Vector2(-18,-173));
            if(beat=="Hitch"&&age>=lag)
                goal=Rope.QuietWater+new Vector2(88,-174);
        }
        if(Lane==5)
        {
            int span=frame%156;
            horizontal=span<39||span>=117?1:-1;
            jump=frame%90<24;
            goal=Home;
            return;
        }
        if(Lane==6)
        {
            float angle=MathF.Tau*(frame%246)/246f;
            goal=Home+new Vector2(268*MathF.Sin(angle),-122+160*MathF.Cos(angle));
        }
        if(Policy==8)FollowJaw(beat,here,age);
        if(Policy==9)FollowCloth(beat,age,exposing);
        goal=Vector2.Clamp(goal,Home-new Vector2(546,420),Home+new Vector2(546,0));
        var gap=goal-here;
        if(frame%3!=0)return;
        float coast=a.velocity.X*5.2f;
        horizontal=gap.X>coast+11?1:gap.X<coast-11?-1:0;
        if(Math.Abs(here.X-Home.X)>586)horizontal=Math.Sign(Home.X-here.X);
        jump=gap.Y< -16+Math.Min(38,a.velocity.Y*4.2f);
        if(here.Y<Home.Y-428||a.wingTimeMax>0&&a.wingTime<7&&here.Y<Home.Y-15)jump=false;
        if(a.controlJump&&Math.Abs(a.velocity.Y)<.01f&&here.Y>Home.Y-5)jump=false;
    }

    internal void Controls(int k)
    {
        frame=k;hurt=0;touches=flukeTouches=0;immuneStart=Pilot.immuneTime;
        Look();
        var a=Pilot;var g=a.HeldItem;
        bool idle=a.itemTime==0&&a.itemAnimation==0;
        markCount=0;clasp=sing=false;
        foreach(var q in T.ActiveProjectiles)if(q.owner==0)
        {
            if(q.ModProjectile is WhaleClasp && Vector2.DistanceSquared(q.Center,a.MountedCenter)<585*585)clasp=true;
            if(q.ModProjectile is WhaleLeaf)markCount++;
            if(q.ModProjectile is WhaleSinger {Ready:true})sing=true;
        }
        bool right=false,left=false;
        bool secondary=Lane!=3;
        if(School==3)
        {
            // On this build the ninth incoming minion checks a client-only
            // achievement. Keep every real slot; cap *new* requests at eight.
            // A custom conductor stroke must not call FreeUpPetsAndMinions.
            if(a.slotsMinions<Math.Min(8,a.maxMinions))left=idle&&a.releaseUseItem&&k%3!=0;
            else if(Kit>=2 && secondary && found && sing && idle && k-lastCommand>94 && a.releaseUseItem)
            {
                right=true;lastCommand=k;
            }
            else if(Kit==1 && secondary && found && idle && k-lastCommand>116 && a.releaseUseItem
                && ProjectileID.Sets.MinionTargettingFeature[g.shoot])
            {
                right=true;lastCommand=k;lead=last[aimed]-a.Center;
            }
        }
        else if(found)
        {
            if(Kit>=2 && secondary)
            {
                right=School switch
                {
                    0=>clasp,
                    1=>k%189>=109,
                    _=>markCount>=2 || markCount>0&&Rope.ActionName is "Hitch" or "Freed" or "Broken"
                };
                if(School==2 && !right && lead.LengthSquared()>65*65)
                {
                    // The first two pages straddle the currently visible target.
                    var unit=Normal(lead);lead+=new Vector2(-unit.Y,unit.X)*(markCount>0?-32:32);
                }
            }
            else if(Kit==1 && secondary && g.ModItem?.AltFunctionUse(a)==true)
                right=k%246>=154;
            left=!right && (School!=0 || Kit==1 || lead.LengthSquared()<284*284);
            if(oldRight!=right)left=false;
        }
        // A single-key turn never sends both triggers. An ordinary release is
        // inserted when changing a sustained left press to a right one.
        if(right && press)right=false;
        press=left;request=right;
        if(right)Requests++;
        T.mouseX=T.screenWidth/2+(int)Math.Clamp(MathF.Round(lead.X),1-T.screenWidth/2,T.screenWidth/2-1);
        T.mouseY=T.screenHeight/2+(int)Math.Clamp(MathF.Round(lead.Y),1-T.screenHeight/2,T.screenHeight/2-1);
        T.mouseRight=right;T.mouseRightRelease=!oldRight;oldRight=right;
        a.controlLeft=horizontal<0;a.controlRight=horizontal>0;a.controlJump=jump;
        a.controlUseItem=left;a.controlUseTile=right;
        if(a.statMana<Math.Max(14,2*g.mana)&&g.mana>0&&k%7==0)a.QuickMana();
        if(a.statLife<=a.statLifeMax2-a.inventory[12].healLife&&a.potionDelay<=0&&k%9==0)a.QuickHeal();
        Lines.Append($"{k}\t{Rope.ActionName}\t{Rope.ActionTick}\t{Rope.Movement}\t{(int)(a.Center.X-Home.X)}\t{(int)(a.Center.Y-Home.Y)}\t{(int)(100*a.velocity.X)}\t{(int)(100*a.velocity.Y)}\t{(int)(goal.X-Home.X)}\t{(int)(goal.Y-Home.Y)}\t{horizontal}\t{(jump?1:0)}\t{(left?1:0)}\t{(right?1:0)}\t{T.mouseX}\t{T.mouseY}\t{aimed}\t{(guide?1:0)}\t{(found?1:0)}");
    }
    internal void Sample()
    {
        var a=Pilot;
        if(step!=frame && !LocalHands.Sunk)throw new InvalidOperationException("No native input check during a live tick");
        int live=0,notes=0,visible=0;
        foreach(var q in T.ActiveProjectiles)
        {
            if(q.owner==0&&q.friendly)notes++;
            if(!q.hostile||q.damage<=0||q.ModProjectile is not (WhalebinderNote or WhalebinderQuill))continue;
            if(q.ModProjectile.CanDamage()==false)continue;
            live++;if(Visible(q.Center))visible++;
            if(q.ModProjectile.Colliding(q.Hitbox,a.Hitbox)==true)
            {
                if(q.ModProjectile is WhalebinderNote)touches++;else flukeTouches++;
            }
        }
        NoteTouches+=touches;FlukeTouches+=flukeTouches;
        PeakHarm=Math.Max(PeakHarm,live);PeakNotes=Math.Max(PeakNotes,notes);
        PeakCrew=Math.Max(PeakCrew,(int)a.slotsMinions);
        if(a.statMana<a.HeldItem.mana)ShortMana++;
        if(a.itemAnimation>0)Spent++;
        if(a.itemAnimation==a.itemAnimationMax-1)Blows++;
        int x=(int)Math.Abs(a.Center.X-Home.X),h=(int)(Home.Y-a.Center.Y);
        High=Math.Max(High,h);Run=Math.Max(Run,x);
        if(h< -320||h>760||x>830)TooFar++;
        MaxHead=Math.Max(MaxHead,Vector2.Distance(Home,Head.Center));
        MaxStride=Math.Max(MaxStride,a.velocity.Length());
        var r=a.GetModPlayer<SaltKnots>();
        int rw=r.Window,jw=r.JewelWindow(School);
        if(rw>0)RobeTicks++;
        if(jw>0)CharmTicks++;
        if(rw>lastRobe)RobeOpens++;
        if(jw>lastCharm)CharmOpens++;
        lastRobe=rw;lastCharm=jw;
        DamageClass kind=School switch{0=>DamageClass.Melee,1=>DamageClass.Ranged,2=>DamageClass.Magic,_=>DamageClass.Summon};
        Lines.Append($"\t{a.altFunctionUse}\t{a.itemTime}\t{a.itemAnimation}\t{a.statLife}\t{a.statMana}\t{a.inventory[54].stack}\t{a.inventory[12].stack}\t{a.inventory[13].stack}\t{(int)a.slotsMinions}\t{(int)(Head.Center.X-Home.X)}\t{(int)(Head.Center.Y-Home.Y)}\t{Head.life}\t{Rope.WeakLink}\t{Rope.KnotHealth}\t{Rope.CutCount}\t{Rope.EscapeCount}\t{live}\t{visible}\t{hurt}\t{Primary}\t{Answer}\t{Other}\t{Hits}\t{AnswerHits}\t{WeakHits}\t{touches}\t{flukeTouches}\t{immuneStart}\t{a.immuneTime}\t{BodyLoss}\t{NoteLoss}\t{FlukeLoss}\t{OtherLoss}");
        Lines.AppendLine($"\t{r.Pattern}\t{r.Stage}\t{rw}\t{r.Rest}\t{r.JewelStage(School)}\t{jw}\t{r.JewelRest(School)}\t{(int)(a.manaCost*1000)}\t{(int)(a.endurance*1000)}\t{(int)(a.GetTotalAttackSpeed(kind)*1000)}");
    }
}

public sealed partial class Probe
{
    const string WhaleSeaDir=@"D:\Aftertides-Passage-040\Contrib\Ophidian\Tools\Verify\Sea";
    static int WhaleRecipeCost(int item)
    {
        int scale=ModContent.ItemType<WhalebinderScale>();
        var costs=T.recipe.Take(Recipe.numRecipes).Where(r=>!r.Disabled&&r.createItem.type==item)
            .Select(r=>r.requiredItem.Where(v=>v.type==scale).Sum(v=>v.stack)).Where(n=>n>0);
        return costs.DefaultIfEmpty(-1).Min();
    }
    void WhaleAtSea(Vector2 home,Action<Player> collision)
    {
        Check(T.worldName=="DriftglassPace"&&T.dedServ&&T.netMode==NetmodeID.Server&&LocalHands.Rig&&
            !T.player.Take(T.maxPlayers).Skip(1).Any(p=>p?.active==true)&&
            !T.npc.Take(T.maxNPCs).Any(n=>n.active&&n.boss),"isolated whalebinder pier");
        string[] matches=(Environment.GetEnvironmentVariable("AFTERTIDES_WHALE_SEA")??"2.1.0.101")
            .Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
        Check(matches.Length is >0 and <=96,"expected 1..96 at-sea trials");
        int limit=int.TryParse(Environment.GetEnvironmentVariable("AFTERTIDES_WHALE_LIMIT"),out int requested)?
            Math.Clamp(requested,240,14700):10800;
        Directory.CreateDirectory(WhaleSeaDir);
        var prior=actor;var rand=T.rand;int me=T.myPlayer,game=T.GameMode;
        bool hard=T.hardMode,moon=NPC.downedMoonlord,one=NPC.downedBoss1,two=NPC.downedBoss2,three=NPC.downedBoss3;
        bool mech=NPC.downedMechBossAny,bloom=NPC.downedPlantBoss,stone=NPC.downedGolemBoss;
        int mx=T.mouseX,my=T.mouseY;var screen=T.screenPosition;
        bool right=T.mouseRight,release=T.mouseRightRelease;
        var book=ProgramType("WakeBook");
        var outfit=ProgramType("RavelDress");
        var progress=ModContent.GetInstance<Voyage>();
        var world=ModContent.GetInstance<WhalebinderWorld>();
        var crossing=ModContent.GetInstance<Crossing>();
        var saved=new TagCompound();world.SaveWorldData(saved);
        var milestones=new TagCompound();progress.SaveWorldData(milestones);
        int[] ids={ModContent.ItemType<WhalebinderBlade>(),ModContent.ItemType<WhalebinderBow>(),
            ModContent.ItemType<WhalebinderBook>(),ModContent.ItemType<WhalebinderHarp>()};
        int little=WhaleRecipeCost(ModContent.ItemType<WhalebinderCompanion>());
        Check(ids.All(it=>WhaleRecipeCost(it)==8)&&little==4,"active recipes and companion cost");
        string batch=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
        Write($"WHALE-SEA BEGIN {batch} controls=true tML={typeof(Player).Module.ModuleVersionId} mod={typeof(Whalebinder).Module.ModuleVersionId} trials={matches.Length} limit={limit} area={W}x{H} costs=8/8/8/8/{little} ravel={outfit!=null}");
        int wins=0,losses=0,other=0,serial=0;
        try
        {
            foreach(var token in matches)
            {
                var args=token.Split('.');
                Check(args.Length is 4 or 5 && args.All(v=>v.Length>0&&v.All(char.IsAsciiDigit)),"whalebinder case "+token);
                int kit=int.Parse(args[0]),role=int.Parse(args[1]),mode=int.Parse(args[2]),seed=int.Parse(args[3]);
                int lane=args.Length==5?int.Parse(args[4]):1;
                Check(kit is >=1 and <=3 && role is >=0 and <=3 && mode is >=0 and <=2 && lane is >=0 and <=13,
                    "whalebinder range "+token);
                Check(kit!=3||outfit!=null,"RavelDress is required for kit 3");
                Check(!T.npc.Take(T.maxNPCs).Any(n=>n.active&&n.ModNPC is Whalebinder or WhalebinderSpine),
                    "no stale boss on the pier");
                foreach(var p in T.ActiveProjectiles)p.active=false;
                foreach(var item in T.ActiveItems)item.active=false;
                T.myPlayer=255;T.netMode=NetmodeID.Server;T.GameMode=mode;T.rand=new UnifiedRandom(seed);
                T.mouseRight=false;T.mouseRightRelease=true;T.screenWidth=W;T.screenHeight=H;
                T.screenPosition=home-new Vector2(W/2,H/2);AdvanceClock(0);
                LocalHands.Sunk=false;LocalHands.Count=0;LocalHands.Chain="";
                progress.ClearWorld();world.ClearWorld();crossing.ClearWorld();
                T.hardMode=NPC.downedBoss1=NPC.downedBoss2=NPC.downedBoss3=NPC.downedMechBossAny=true;
                NPC.downedPlantBoss=NPC.downedGolemBoss=NPC.downedMoonlord=true;
                for(int i=0;i<=13;i++)Voyage.Record(i);
                if(kit>1)world.LoadWorldData(new TagCompound{["whalebinder.v1"]=true});
                Check(Voyage.Cleared(13)&&!Voyage.Cleared(14)&&WhalebinderWorld.Downed==(kit>1),"prior progress "+token);
                actor=T.player[0]=new Player{whoAmI=0,active=true,dead=false,ghost=false,name="Finewake",direction=1};
                var a=actor;a.Center=home;
                a.ConsumedLifeCrystals=15;a.ConsumedLifeFruit=20;a.ConsumedManaCrystals=9;
                a.statLife=a.statLifeMax=a.statLifeMax2=500;
                a.statMana=a.statManaMax=a.statManaMax2=200;
                a.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
                var g=a.inventory[1]=new Item(kit==1?(int)Call(book,"For",13,role):ids[role]);
                a.inventory[2]=new Item(ModContent.ItemType<WhalebinderCall>());
                a.inventory[3]=new Item(ModContent.ItemType<Organ>());
                a.inventory[12]=new Item(ItemID.SuperHealingPotion,10);
                a.inventory[13]=new Item(ItemID.SuperManaPotion,120);
                a.inventory[54]=new Item(ItemID.WoodenArrow,9999);
                a.selectedItem=1;
                for(int part=0;part<3;part++)
                    a.armor[part]=new Item(kit==3?(int)Call(outfit,"Piece",role,part):global::Aftertides.Wardrobe.Piece(13,role,part));
                a.armor[3]=new Item(ItemID.LightningBoots);
                a.armor[4]=new Item(ItemID.WingsSolar);
                a.armor[5]=new Item(kit==3?(int)Call(outfit,"Charm",role):JewelBook.For(13,role));
                a.armor[6]=new Item((int)Call(book,"Charm",role));
                a.armor[7]=new Item(role==2?ItemID.ManaFlower:ItemID.CharmofMyths);
                if(mode>=1){a.extraAccessory=true;a.armor[8]=new Item(ItemID.CrossNecklace);}
                if(mode==2)a.armor[9]=new Item(ItemID.ObsidianShield);
                int need=kit==1?0:WhaleRecipeCost(g.type);
                if(kit==3)
                {
                    int[] costs={0,1,2,5};
                    foreach(int slot in costs)
                    {
                        int price=WhaleRecipeCost(a.armor[slot].type);
                        Check(price==2,"incorrect ravel recipe at "+slot);
                        need+=price;
                    }
                    Check(need==16,"one-kill kit budget");
                }
                foreach(int buff in new[]{BuffID.Ironskin,BuffID.Regeneration,BuffID.Swiftness,BuffID.WellFed,BuffID.Endurance})
                    a.AddBuff(buff,60*245,true);
                if(role==2){a.AddBuff(BuffID.MagicPower,60*245,true);a.AddBuff(BuffID.ManaRegeneration,60*245,true);}
                if(role==3)a.AddBuff(BuffID.Summoning,60*245,true);
                a.Update(0);
                Check(a.HeldItem==g && a.armor[4].type==ItemID.WingsSolar,"held and equipped "+token);
                if(kit<3)Check(a.setBonus==global::Aftertides.Wardrobe.Perk(13,role),"legal #14 suit "+token);
                else Check(a.GetModPlayer<SaltKnots>().Pattern==role && !string.IsNullOrWhiteSpace(a.setBonus) && !a.setBonus.StartsWith("Mods."),"ravel set bonus "+token);
                Check(WhalebinderWorld.Gate(a)==""&&WhalebinderWorld.Request(a),"real summoning route "+token);
                var n=T.npc.Single(v=>v.active&&v.ModNPC is Whalebinder);
                var manifest=new WhaleManifest(a,n,home,kit,role,lane);
                var rope=manifest.Rope;ScoreHook.Reset(n);
                string slug=$"Sea-{batch}-{++serial:00}-{token}.tsv";
                using var field=Environment.GetEnvironmentVariable("AFTERTIDES_FIELD")=="1"
                    ?new WhaleField(Path.Combine(WhaleSeaDir,Path.GetFileNameWithoutExtension(slug))):null;
                Write($"WHALE-SEA CAST {token} file={slug} weapon={g.ModItem?.Name} kit={a.armor[0].ModItem?.Name} charm={a.armor[5].ModItem?.Name} need={need} life={a.statLife} mana={a.statMana} def={a.statDefense} dmg={a.GetWeaponDamage(g)} boss={n.life} slots={a.maxMinions}");
                int ticks=0;
                var firstHead=n.Center;
                float motion=0;int frameMotion=0,fullCommand=0,kept=0;
                int[] voices=new int[T.maxProjectiles];
                bool filming=Environment.GetEnvironmentVariable("AFTERTIDES_WHALE_FILM")=="1";
                if(filming)Check(matches.Length==1 && kit==3,"capture exactly one ravel control run");
                using var observer=filming?new WhalePierFilm(this,n,"WhalePier-"+batch+"-"+token):null;
                WhaleManifest.Active=manifest;
                try
                {
                    for(int k=0;k<limit&&n.active&&!a.dead&&!LocalHands.Sunk&&manifest.TooFar==0;k++)
                    {
                        AdvanceClock(k);ScoreHook.tick=k;
                        T.screenPosition=a.Center-new Vector2(W/2,H/2);T.myPlayer=0;
                        manifest.Controls(k);
                        int count=0;
                        if(role==3&&kit>1&&a.controlUseTile)
                            foreach(var q in T.ActiveProjectiles)
                                if(q.owner==0&&q.ModProjectile is WhaleSinger)voices[count++]=q.identity;
                        T.myPlayer=255;a.Update(0);T.myPlayer=255;
                        if(count>0)
                        {
                            int matched=0,answering=0;
                            foreach(var q in T.ActiveProjectiles)
                                if(q.owner==0&&q.ModProjectile is WhaleSinger singer)
                                {
                                    if(Array.IndexOf(voices,q.identity,0,count)>=0)matched++;
                                    if(singer.Answering)answering++;
                                }
                            Check(matched==count,"conductor consumed a singer "+token);
                            kept++;
                            if(count>=a.maxMinions&&answering>0)fullCommand++;
                        }
                        if(!LocalHands.Sunk&&!a.dead)
                        {
                            n.UpdateNPC(n.whoAmI);
                            foreach(var link in T.ActiveNPCs)
                                if(link.ModNPC is WhalebinderSpine)link.UpdateNPC(link.whoAmI);
                            motion=Math.Max(motion,Vector2.Distance(firstHead,n.Center));
                            if(Vector2.DistanceSquared(firstHead,n.Center)>48*48)frameMotion++;
                            T.myPlayer=0;
                            try{T.netMode=NetmodeID.SinglePlayer;collision(a);}
                            finally{T.netMode=NetmodeID.Server;}
                            for(int z=0;z<T.maxProjectiles && !LocalHands.Sunk && !a.dead;z++)
                            {
                                var q=T.projectile[z];if(!q.active)continue;
                                T.myPlayer=0;
                                try
                                {
                                    if(q.hostile)T.netMode=NetmodeID.SinglePlayer;
                                    q.Update(z);
                                }
                                finally{T.netMode=NetmodeID.Server;}
                            }
                        }
                        T.myPlayer=255;manifest.Sample();ticks++;
                        field?.Sample(k,a,rope);
                        observer?.Observe(k);
                        Check(a.HeldItem==g&&float.IsFinite(a.Center.X+a.Center.Y+n.Center.X+n.Center.Y),"stable player "+token);
                    }
                }
                finally
                {
                    WhaleManifest.Active=null;
                    T.myPlayer=255;T.netMode=NetmodeID.Server;
                    using var raw=new FileStream(Path.Combine(WhaleSeaDir,slug),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
                    using var writer=new StreamWriter(raw,new UTF8Encoding(false));writer.Write(manifest.Lines.ToString());
                    using var eventsFile=new FileStream(Path.Combine(WhaleSeaDir,Path.GetFileNameWithoutExtension(slug)+"-hits.tsv"),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
                    using var detail=new StreamWriter(eventsFile,new UTF8Encoding(false));detail.Write(manifest.HitsLog.ToString());
                }
                int scale=T.item.Take(T.maxItems).Where(i=>i.active&&i.type==ModContent.ItemType<WhalebinderScale>()).Sum(i=>i.stack);
                bool fatal=LocalHands.Sunk||a.dead;
                bool kill=!n.active&&n.life<=0&&scale>0;
                bool won=kill&&!fatal;
                string end=fatal?"loss":won?"win":!n.active?"withdrawn":manifest.TooFar>0?"pier-limit":"timeout";
                if(won)wins++;else if(fatal)losses++;else other++;
                int remaining=Math.Max(0,n.life);
                int removed=n.lifeMax-remaining;
                Write($"WHALE-SEA END {token} {end} ticks={ticks} left={(fatal?0:a.statLife)} boss={remaining}/{n.lifeMax} removed={removed} moving={frameMotion} span={(int)motion} input={manifest.Steps} signs={manifest.Seen}/{manifest.Signs} view={manifest.OnScreen} hits={manifest.Hits} primary={manifest.Primary} answer={manifest.Answer} other={manifest.Other} altHits={manifest.AnswerHits} weakHits={manifest.WeakHits} right={manifest.Interpreted}/{manifest.Requests} wound={manifest.Loss}/{manifest.Scars} cuts={rope.CutCount} gates={rope.EscapeCount} stanza={manifest.Stanzas} drops={scale} arrows={9999-a.inventory[54].stack} potions={10-a.inventory[12].stack} blues={120-a.inventory[13].stack} mana={a.statMana} dry={manifest.ShortMana} h={manifest.High} x={manifest.Run} peak={manifest.PeakHarm} crew={manifest.PeakCrew} kept={kept} fullCommand={fullCommand} owner={manifest.PeakNotes} threshold={need} robe={manifest.RobeOpens}/{manifest.RobeTicks} tassel={manifest.CharmOpens}/{manifest.CharmTicks} log={slug}");
                Write($"WHALE-SEA DETAIL {token} observed={manifest.Seen}/{manifest.FirstGuides} skipped={manifest.Cancelled} offside={manifest.Outside} dealt={manifest.Jaw}/{manifest.Broad}/{manifest.Lit} received={manifest.BodyLoss}/{manifest.NoteLoss}/{manifest.FlukeLoss}/{manifest.OtherLoss} overlap={manifest.NoteTouches}/{manifest.FlukeTouches}");
                if(lane>=5)Write($"WHALE-SEA POLICY {token} lane={lane} earlySteps={manifest.EarlySteps} lowBank={manifest.GroundChoices} otherBank={manifest.Changes} hidden={manifest.HiddenBanks}");
                if(fatal)Write($"WHALE-SEA HURT {token} {LocalHands.Chain}");
                Check(ticks>0&&manifest.Steps>0&&motion>48&&frameMotion>0,"moving target "+token);
                Check(!Voyage.Cleared(14)&&a.inventory[2].stack==1,"optional progress and call intact "+token);
                if(kill)Check(WhalebinderWorld.Downed&&scale is >=16 and <=20&&scale>=need,"kill and earned materials "+token);
                if(!kill)Check(WhalebinderWorld.Downed==(kit>1)&&scale==0,"no undeserved materials "+token);
                // End is sealed above. Withdraw normally by removing the test
                // actor AFTER the last sample. No movement/hits are counted here.
                if(n.active)
                {
                    a.active=false;
                    for(int z=1;z<=86&&n.active;z++){AdvanceClock(ticks+z);n.UpdateNPC(n.whoAmI);}
                }
                Check(!n.active&&!T.npc.Take(T.maxNPCs).Any(v=>v.active&&v.ModNPC is WhalebinderSpine)&&
                    !T.projectile.Take(T.maxProjectiles).Any(q=>q.active&&q.ModProjectile is WhalebinderNote or WhalebinderQuill),
                    "native kill/withdraw cleanup "+token);
                if(won)observer?.Coda(ticks);
            }
            Write($"WHALE-SEA COMPLETE {batch} simulated={matches.Length} wins={wins} losses={losses} other={other} nativeControls=true human=false");
        }
        finally
        {
            WhaleManifest.Active=null;
            T.netMode=NetmodeID.Server;T.myPlayer=me;T.rand=rand;T.GameMode=game;T.hardMode=hard;
            NPC.downedBoss1=one;NPC.downedBoss2=two;NPC.downedBoss3=three;NPC.downedMechBossAny=mech;
            NPC.downedPlantBoss=bloom;NPC.downedGolemBoss=stone;NPC.downedMoonlord=moon;
            T.mouseRight=right;T.mouseRightRelease=release;T.mouseX=mx;T.mouseY=my;T.screenPosition=screen;
            T.player[0]=actor=prior;
            world.ClearWorld();world.LoadWorldData(saved);progress.ClearWorld();progress.LoadWorldData(milestones);
            LocalHands.Sunk=false;
        }
    }
}
