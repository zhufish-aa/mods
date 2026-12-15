using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

internal sealed partial class Repertoire
{
    bool rightPrevious;
    int phaseStart,lastMark=-600,tactic;
    Vector2 lastSeen,previousSeen;
    int seenFrame=-100;
    int window=-1;
    bool usingAlt;
    // Off-screen opponents are not used for leading a shot. Repertoire keeps the base OpenSea
    // lane-2 evasive pilot; these changes are restricted to visible targeting, approach and cadence.
    bool OnScreen(Vector2 gap)=>Math.Abs(gap.X)<T.screenWidth*.5f-4&&Math.Abs(gap.Y)<T.screenHeight*.5f-4;
    internal void Control(int t)
    {
        Ensure(t==input.Count&&Active==this&&ReferenceEquals(item,actor.HeldItem),"invalid active trial or changed held item");
        frame=t;markBefore=Locked;readyTick=actor.itemTime==0&&actor.itemAnimation==0;
        var xy=target.Center-actor.Center;
        var visible=OnScreen(xy);
        if(visible){
            previousSeen=seenFrame==t-1 ? lastSeen:target.Center;
            lastSeen=target.Center;seenFrame=t;
        }else staleAim++;
        var drift=visible ? (lastSeen-previousSeen):Vector2.Zero;
        if(drift.LengthSquared()>30*30)drift=Vector2.Zero;
        var aim=seenFrame<0 ? new Vector2(actor.direction*180,0):lastSeen-actor.Center;

        var forward=aim.SafeNormalize(new Vector2(actor.direction,0));
        int motion=actor.controlRight?1:actor.controlLeft?-1:0;
        bool raise=actor.controlJump;
        bool down=Audition&&slot==63?false:actor.controlDown;
        bool left=!summon||actor.slotsMinions<Math.Min(8,actor.maxMinions)&&t%3!=0;
        bool right=false;
        if(mode==3){
            var p=prior[t];
            motion=p.Move;raise=p.Lift;down=p.Down;left=p.Left||p.Right&&!summon;
            aim=new(p.X,p.Y);
        }else{
            if(mode==2){
                if(summon){
                    // One deliberate mark, then maintain it. Retry only on a lost/unconfirmed mark.
                    if(visible&&actor.slotsMinions>0&&readyTick&&!Locked&&t-lastMark>=60&&
                        (actor.slotsMinions>=Math.Min(8,actor.maxMinions)||t>=240)&&actor.releaseUseItem){
                        lastMark=t;right=true;commandTries++;
                    }
                }else{
                    // Alternate after observing three primary releases, not on a fabricated charge.
                    if(window<0 && primaryCount>=3 && visible){
                        window=t;phaseStart=t;usingAlt=true;
                    }
                    if(window>=0 && t-phaseStart>=Math.Max(102,item.useTime*4)){
                        usingAlt=!usingAlt;phaseStart=t;
                    }
                    right=usingAlt;
                }
                if(right)left=false;
            }
            if(mode!=0&&visible){
                aim=summon?(right ? xy:Deploy(xy,drift)):Lead(xy,forward,drift,right);
                Approach(xy,right,ref motion,ref raise);
                if(!summon&&!right && !UseNow(xy,drift))left=false;
            }
            ConductIntent(xy,visible,ref left,ref right,ref motion,ref raise,ref down,ref aim);
            if(summon&&!actor.releaseUseItem&&!right)left=false;
            // Reserve a genuine release on both edges; no artificial cooldown or ammo changes.
            if(!summon&&right!=rightPrevious){
                rightPrevious=right;left=false;right=false;
            }
        }

        int x=Math.Clamp((int)MathF.Round(aim.X),1-T.screenWidth/2,T.screenWidth/2-1);
        int y=Math.Clamp((int)MathF.Round(aim.Y),1-T.screenHeight/2,T.screenHeight/2-1);
        T.mouseX=T.screenWidth/2+x;T.mouseY=T.screenHeight/2+y;
        T.mouseRight=right;T.mouseRightRelease=!previousRight;
        actor.controlRight=motion>0;actor.controlLeft=motion<0;actor.controlJump=raise;
        actor.controlUseItem=left;actor.controlUseTile=right;
        request=right;previousRight=right;
        if(Audition&&slot==63)actor.controlDown=down;
        input.Add(new Stroke(x,y,motion,raise,left,right,down));
        if(Audition&&slot==63)phrasing.AppendLine($"D\t{t}\t{Bit(down)}");
        text.AppendLine($"I\t{t}\t{(int)target.ai[1]}\t{D(actor.Center.X-start.X)}\t{D(actor.Center.Y-start.Y)}\t{D(target.Center.X-start.X)}\t{D(target.Center.Y-start.Y)}\t{x}\t{y}\t{motion}\t{Bit(raise)}\t{Bit(left)}\t{Bit(right)}\t{Bit(visible)}\t{Bit(readyTick)}\t{actor.statLife}\t{actor.statMana}\t{target.life}\t{Bit(Locked)}");
    }
    Vector2 Deploy(Vector2 gap,Vector2 drift)
    {
        int side=gap.X<0?-1:1;
        // Tested as an intention only: the engine itself chooses blocked-ground fallback,
        // staff reach, autonomous targets, and whether this placement matters after recall.
        Vector2 from=slot switch{
            3=>new(-136*side,6),7=>new(36*side,-126),11=>new(-114*side,-92),
            15=>new(-189*side,-41),19=>new(68*side,65),23=>new(-116*side,96),
            27=>new(129*side,18),31=>new(140*side,58),35=>new(-98*side,54),
            39=>new(6,-147),43=>new(-124*side,-68),47=>new(-180*side,-105),
            51=>new(-88*side,-145),55=>new(-22*side,149),59=>new(-167*side,26),
            63=>new(-135*side,-111),67=>new(-113*side,95),71=>new(19,-177),
            75=>new(121*side,-112),79=>new(-88*side,14),_=>throw new InvalidOperationException("unknown pact")
        };
        return gap+from+drift*4;
    }
    Vector2 Lead(Vector2 gap,Vector2 ray,Vector2 v,bool alt)
    {
        float d=gap.Length();
        var side=new Vector2(-ray.Y,ray.X);
        float impact=Math.Clamp(d/MathF.Max(1,item.shootSpeed),1,26);
        float crossing=Math.Clamp(MathF.Round(d/38f),5,14);
        bool third=(primaryCount%3)==2;
        int direction=Vector2.Dot(v,side)<0?-1:1;
        // Predict solely from the previous visible displacement; never read a future AI phase.
        if(alt)return slot switch{
            1=>gap+v*14,4=>gap+v*4,10=>gap+v*2,12=>gap+v*7,
            18=>gap+v*5,21=>gap+v*10,24=>gap+v*9,30=>gap+v*6,
            34=>gap+v*8,37=>gap+v*12,40=>-gap-v*2,46=>gap+v*3,
            50=>gap+v*3,53=>gap+ray*52+v*9,56=>gap+v*5,
            62=>gap+v*8,65=>gap-side*direction*67+v*7,69=>gap+v*13-new Vector2(0,119),
            72=>gap+v*4,77=>gap+v*11,_=>throw new InvalidOperationException("unknown refrain")
        };
        return slot switch{
            0=>gap+v*MathF.Min(16,impact+4),
            1=>(gap+v*16)*1.5f,
            2=>gap+v*16,4=>gap+v*(third?11:7),
            5=>gap+v*(crossing+5),6=>gap+v*9+side*direction*49,
            8=>gap+v*8+side*(primaryCount%2==0?31:-31),
            9=>gap+v*Math.Min(18,impact),
            10=>gap+v*12,12=>gap+v*7+side*direction*25,
            13=>gap+v*(crossing+5)-ray*(third?115:61),
            14=>gap+v*17,16=>gap+v*impact-new Vector2(0,.035f*impact*impact),
            17=>gap+v*(crossing+4)+new Vector2(0,59),18=>gap+v*19,
            20=>gap+v*9,21=>gap+v*17+ray*55,22=>gap+v*Math.Min(24,impact+4),
            24=>gap+v*(third?9:6),25=>gap+v*impact,
            26=>gap+v*18,28=>gap+v*14,29=>gap+v*(crossing+6)-ray*MathF.Min(d*.3f,122),
            30=>gap+v*17,32=>gap+v*impact,33=>gap+v*(crossing+7)+ray*(third?75:0),
            34=>gap+v*12,36=>gap+v*10,37=>gap+v*(crossing+8)+new Vector2(0,-61),
            38=>gap+v*6+side*direction*36,40=>gap+v*12,41=>gap+v*impact,
            42=>gap+v*16-new Vector2(19*direction,0),
            44=>gap+v*14,45=>gap+v*(crossing+9)-ray*(third?60:0),
            46=>gap+v*11,48=>gap+v*MathF.Min(24,impact+3),49=>gap+v*20+new Vector2(0,82),
            50=>gap+v*15,52=>gap+v*(third?5:9),
            53=>gap+v*17+ray*47,54=>gap+v*impact,
            56=>gap+v*(third?6:8)+side*(third?0:direction*38),
            57=>gap+v*impact,58=>gap+v*18,
            60=>ray*(third?272:149)+v*4,61=>gap+v*17+new Vector2(0,88),
            62=>gap+v*12,64=>gap+v*6+side*direction*32,
            65=>gap+v*(crossing+6)-side*(third?direction*94:0),
            66=>gap+v*18,68=>gap+v*13,
            69=>gap+v*(crossing+5)+new Vector2(0,55),70=>gap+v*(impact*.5f),
            72=>ray*(d>222?325:158)+v*4,73=>gap+v*impact,74=>gap+v*16,
            76=>gap+v*11,77=>gap+v*16+ray*72,78=>gap+v*16,
            _=>throw new InvalidOperationException("unknown manipulation")
        };
    }
    bool UseNow(Vector2 delta,Vector2 drift)
    {
        // Wait for a measured intercept, with a finite give-up time. Delaying has a real cost.
        if(!readyTick||lastPrimary<0||frame-lastPrimary>item.useTime+14)return true;
        return slot switch{
            1 or 14 or 26 or 30 or 50 or 58 or 66 or 78=>drift.LengthSquared()<9*9,
            17 or 49 or 61=>delta.Y<65||drift.Y<0,
            4 or 8 or 13 or 24 or 33 or 45 or 52 or 56 or 60 or 65=>
                primaryCount%3!=2||Job!=0||delta.LengthSquared()<313*313,
            20 or 28 or 36 or 40 or 44 or 68 or 72 or 76=>delta.LengthSquared()<330*330,
            _=>true
        };
    }
    void Approach(Vector2 delta,bool alt,ref int move,ref bool jump)
    {
        if(Math.Abs(actor.Center.X-start.X)>450||actor.dead||actor.statLife<actor.statLifeMax2/5)return;
        if(frame%5==0){
            tactic=0;
            float d=MathF.Abs(delta.X);
            float edge=target.width*.5f+45;
            int side=delta.X<0?-1:1;
            float reach=slot switch{
                0=>frame-lastPrimary>=15?303:225,4=>alt?116:212,8=>183,12=>alt?232:199,
                16=>306,18 when alt=>112,20=>151,24=>alt?133:195,
                28 or 44=>frame-lastPrimary is >=1 and <=15?315:162,
                32=>313,36=>168,40=>alt?146:278,52=>190,
                56=>alt?135:primaryCount%3==2?268:196,60=>primaryCount%3==2?236:156,
                62 when alt=>119,64=>285,68=>200,72=>alt?155:246,76=>171,
                17 or 49 or 61=>285,38=>351,53=>365,69=>alt?318:365,73=>421,
                _=>-1
            };
            if(reach>0){
                reach=MathF.Max(reach,edge);
                if(d>reach+37)tactic=side;
                if(d<reach-34)tactic=-side;
            }
        }
        // Keep the normal evasive pilot in control near danger. Use only visible threats and
        // current contact edges, never hypothetical hitboxes or future RNG.
        if(tactic==0||MathF.Abs(delta.Y)>286)return;
        foreach(var p in T.ActiveProjectiles)
            if(p.hostile&&p.damage>0&&Vector2.DistanceSquared(p.Center,actor.Center)<116*116)return;
        int gap=target.width/2+33;
        if(Math.Abs(delta.X)<gap&&Math.Abs(delta.Y)<target.height*.5f+49)return;
        if((frame%31)<21)move=tactic;
        if((Job==0||slot==62&&alt)&&delta.Y< -94&&actor.Center.Y>start.Y-180&&
            (Math.Abs(actor.velocity.Y)<.07f||actor.wingTime>28)&&frame%31<13)jump=true;
    }
}
