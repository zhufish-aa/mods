using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides;

public sealed class LeadHint:GlobalItem
{
    public override bool AppliesToEntity(Item entity,bool lateInstantiation)=>Lead.Plays(Lead.Staff(entity));
    public override void ModifyTooltips(Item item,List<TooltipLine> tooltips){
        var line=Lead.Staff(item) switch{
            3=>Atlas.L("右键标敌，背钟蟹低扫双响。第一响后新按跳跃，回铃改挑高空","Mark to sweep twice. Tap jump after the first chime to hook high instead."),
            39=>Atlas.L("右键标敌，旧檐落雨。留守则原地追高；移开五格，鲸随你的高低向那侧送浪","Mark to drop the eaves. Stay to lift the rain, or move five tiles to carry your ascent or drop into the surf."),
            79=>Atlas.L("右键标敌穿行，合瓣时再标可抢拍。复点直追回，另标读新敌动向；不点沿旧迹倒游","Mark to cut through. Tap again as the shell closes to chase, tap another to read its turn, or wait to retrace the tide."),
            7=>Atlas.L("右键标敌降灯。在旧地九格内接灯，萤火从你手中扑向标敌；远离则循芦上挑","Mark for a lantern. Be within nine tiles to relay its fire; stay away to reel upward."),
            11=>Atlas.L("右键标敌，立即将准星往想飞的方向折；不动则斜穿，只掠一次","Mark and flick your cursor along the desired flight. Leave it still for a diagonal pass."),
            15=>Atlas.L("右键标敌，瓷翼张开时改标可剪另一敌，远剪细且迟；否则反剪旧缝","Mark a foe. As the wings part, retarget for a narrower, delayed long cut, or hold for a crossing cut."),
            19=>Atlas.L("右键标敌，炉口预判落下。立刻瞄回十七格内可另放炉口。半秒内直走两格铺火，迈出半格再跨回起点卷高焰；停下则原地喷发","Mark to anticipate or aim back within 17 tiles to place the kiln. In half a second, walk two tiles to spread the fire or step half a tile and cross back to lift it. Stay to vent in place."),
            23=>Atlas.L("空中右键标敌，抢先落地可滑冰，落地反向刹车掀起冰浪；没赶上则挑高","Mark in the air. Land first to skid, then reverse at touchdown to raise a crest. A late landing vaults."),
            27=>Atlas.L("右键标敌，铁鱼按旧朝向突刺。逆着鱼头按方向键提前甩尾，否则蓄力远抽","Mark to lunge in the fish’s old heading. Steer against it for an early, short tail or wait for reach."),
            31=>Atlas.L("右键落荚，命中随宿主生根。再标另一目标送出新芽；落空则在原地开","Mark to seed a host. If it takes root, mark another foe to send a shoot. A miss stays behind."),
            35=>Atlas.L("右键标敌，让日轮迎向来敌。顺轮推远，逆轮回弹追击，松开方向键则坠落","Mark to meet a rushing foe. Move with the roll to push on, against it to rebound, or let go to drop."),
            43=>Atlas.L("右键标敌后划动准星，改变侧镜出射方向；停在旧点则沿原路折回","Mark, then flick the cursor to tilt the mirror. Leave it to reflect straight back."),
            47=>Atlas.L("右键标敌燃灯，绕过旧烛可接第二盏。接灯时瞄准要送去的地方，瞄回旧烛五格内则送回","Mark to light a lamp. Cross it and aim a new throw as you catch it. Aim within 5 tiles of the wick to send it back."),
            51=>Atlas.L("右键标敌，0.7 秒内离原位两格再折回一格内，狐能抢回一次长掠","Mark, step two tiles out and return to within one tile of your print for a long pounce."),
            55=>Atlas.L("右键标敌，在三次吸气时分别按左、松开或按右，给下一柱泉选位置","Mark, then steer left, neutral or right on each intake to place the next fountain."),
            59=>Atlas.L("右键标敌，开屏时将准星移至落点十二格外可收羽为远刺，不移则近拢","Mark, then pull the cursor twelve tiles clear of the fan for a long needle. Otherwise it folds close."),
            63=>Atlas.L("右键标敌扎莲。准星移到旧标下三格可让莲暂眠，抬回时三瓣依次上挑","Mark a bed. Point three tiles below the mark to hold the flower closed. Lift the cursor to bloom."),
            67=>Atlas.L("右键放索，燕鸥回穿旧标；横移五格且升降六格则向反侧甩弧，只有喙尖生效","Mark and retrace, or move five tiles across and six up or down to sling the opposite arc. Only the bill hits."),
            71=>Atlas.L("右键标敌，左右移准星引灯。灯光遇墙停，在第一处触壁点回扫","Mark and steer the beam sideways. It stops at terrain and sweeps back from its first contact."),
            75=>Atlas.L("右键标敌，白鱼离岸后再标另一敌人可分流，随即推开准星三格可拐一次；守原岸则合旋","Mark another foe as dawn departs to split the tide. Immediately aim three tiles beyond to bend once. Keep one mark for an eddy."),
            _=>null
        };
        if(line!=null)tooltips.Add(new TooltipLine(Mod,"ChoirLead",line){OverrideColor=new Color(254,217,161)});
    }
}
public sealed partial class WakeFriend
{
    Lead concert;
    bool ConductStep(Player p){
        if(!Lead.Plays(Slot)||!(concert??=new()).Step(Projectile,p,Slot))return false;
        if(Slot==27)LeadCurrent();
        return true;
    }
    public int ConductBeat=>concert?.Age??0;
    public int ConductRoute=>concert?.Route??0;
    public int ConductNote=>concert?.Note??0;
    public int ConductSignal=>concert?.Cue??0;
    public int ConductSerial=>concert?.Serial??0;
    public int ConductMark=>concert?.Target??-1;
    public Vector2 ConductFrom=>concert?.From??Vector2.Zero;
    public Vector2 ConductTo=>concert?.To??Vector2.Zero;
    public float ConductWidth=>concert?.Breadth??0;
    public override bool? CanDamage()=>concert?.Claimed==true?(concert.Hot?null:false):base.CanDamage();
    public override bool? Colliding(Rectangle hitbox,Rectangle target)=>
        concert?.Claimed==true?concert.Touch(target):(base.Colliding(hitbox,target)==true||FamiliarLip(target));
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int amount){
        if(concert?.Claimed==true)concert.Impact(n,hit);
        else base.OnHitNPC(n,hit,amount);
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers){
        if(concert?.Claimed==true)modifiers.SourceDamage*=concert.Weight;
    }
    public override bool PreDraw(ref Color lightColor){
        using var aperture=new TideFX.Courtesy(true);
        if(concert?.Claimed!=true){
            if(Slot==39&&rainLive){PaintRain();return false;}
            if(Slot==71&&watchLive){PaintPier();return false;}
            if(schoolLive){PaintSchool();return false;}
            return base.PreDraw(ref lightColor);
        }
        concert.Paint();
        return false;
    }
    public override void SendExtraAI(BinaryWriter w)=>Lead.Write(w,concert);
    public override void ReceiveExtraAI(BinaryReader r)=>Lead.Read(r,ref concert,Projectile,Slot);
}
public sealed partial class Chorus
{
    Lead concert;
    bool ConductStep(Player p)=>Lead.Plays(Id*4+3)&&(concert??=new()).Step(Projectile,p,Id*4+3);
    public int ConductBeat=>concert?.Age??0;
    public int ConductRoute=>concert?.Route??0;
    public int ConductNote=>concert?.Note??0;
    public int ConductSignal=>concert?.Cue??0;
    public int ConductSerial=>concert?.Serial??0;
    public int ConductMark=>concert?.Target??-1;
    public Vector2 ConductFrom=>concert?.From??Vector2.Zero;
    public Vector2 ConductTo=>concert?.To??Vector2.Zero;
    public float ConductWidth=>concert?.Breadth??0;
    public override bool ShouldUpdatePosition()=>concert?.Claimed!=true;
    public override bool? CanDamage()=>concert?.Claimed==true&&!concert.Hot?false:null;
    public override bool? Colliding(Rectangle hitbox,Rectangle target)=>concert?.Claimed==true?concert.Touch(target):null;
    public override void OnHitNPC(NPC n,NPC.HitInfo hit,int amount){
        if(concert?.Claimed==true)concert.Impact(n,hit);
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers){
        if(concert?.Claimed==true)modifiers.SourceDamage*=concert.Weight;
    }
    public override void SendExtraAI(BinaryWriter w)=>Lead.Write(w,concert);
    public override void ReceiveExtraAI(BinaryReader r)=>Lead.Read(r,ref concert,Projectile,Id*4+3);
}

internal sealed partial class Lead
{
    // Only entry, player choices and exit cause a packet. No cursor streaming.
    internal static void Write(BinaryWriter w,Lead a){
        if(a==null||!a.Claimed){w.Write((byte)0);return;}
        w.Write((byte)a.Age);
        w.Write((ushort)a.serial);
        w.Write((byte)a.slot);w.Write((byte)a.mark);w.Write((sbyte)a.side);
        w.Write((sbyte)a.Route);w.Write((byte)a.signal);w.Write((byte)a.duration);
        void SendPoint(Vector2 p){w.Write(p.X);w.Write(p.Y);}
        SendPoint(a.stand);SendPoint(a.origin);SendPoint(a.aim);SendPoint(a.pick);SendPoint(a.drift);
        w.Write(a.sole);
        // Stage geometry is sampled only at real pivots. Keep direction, path, attachment
        // and health-state independent of an observer's cursor or their local mount.
        w.Write((sbyte)a.heading);w.Write(a.kind);w.Write((byte)a.feature);
        SendPoint(a.berth);SendPoint(a.spur);SendPoint(a.root);SendPoint(a.tip);
        w.Write((byte)a.marksUsed);
        for(int i=0;i<a.marksUsed;i++)SendPoint(a.marks[i]);
    }
    internal static void Read(BinaryReader r,ref Lead a,Projectile q,int slot){
        int age=r.ReadByte();
        if(age==0){
            if(a!=null){a.Age=a.Note=a.trail=a.Route=a.signal=0;}
            if(q.ModProjectile is Chorus)q.localNPCHitCooldown=12;
            return;
        }
        int seq=r.ReadUInt16(),which=r.ReadByte(),id=r.ReadByte(),dir=r.ReadSByte();
        int route=r.ReadSByte(),at=r.ReadByte(),length=r.ReadByte();
        Vector2 Pair()=>new(r.ReadSingle(),r.ReadSingle());
        var home=Pair();var entry=Pair();var t=Pair();var second=Pair();var lead=Pair();
        float floor=r.ReadSingle();
        int hand=r.ReadSByte(),species=r.ReadInt32(),flag=r.ReadByte();
        var dock=Pair();var hook=Pair();var basePt=Pair();var far=Pair();
        int count=r.ReadByte();
        Span<Vector2> sample=stackalloc Vector2[7];
        for(int i=0;i<count;i++){
            var pt=Pair();
            if(i<sample.Length)sample[i]=pt;
        }
        if(length!=Length(slot)||flag>2||species<=0||hand is not(-1 or 1)||
            count>sample.Length||count>0&&slot is not(19 or 51)||!Near(dock,home,2010)||
            !Near(hook,home,2010)||!Near(basePt,home,2010)||!Near(far,home,2010))return;
        for(int i=0;i<count;i++)if(!Near(sample[i],home,353))return;
        if(which!=slot||!Plays(which)||(uint)id>=Main.maxNPCs||(uint)q.owner>=Main.maxPlayers||
            dir is not(1 or -1)||age>length||length>140||at>length||route is <-8 or >8||
            !float.IsFinite(floor)||floor is <0 or >39||!Near(lead,Vector2.Zero,18)||
            !Near(t,home,960)||!Near(entry,home,1770)||!Near(second,home,2010)||
            !Near(Main.player[q.owner].Center,t,1670))return;
        a??=new();
        if(a.serial!=seq||!a.Claimed){a.Note=0;a.trail=0;a.impactAge=100;}
        a.berth=dock;a.spur=hook;a.root=basePt;a.tip=far;
        a.feature=flag;a.kind=species;a.heading=hand;a.marksUsed=count;
        if(slot is 19 or 51){
            a.marks??=new Vector2[7];
            if(count>0)sample[..count].CopyTo(a.marks);
        }
        a.slot=slot;a.serial=seq;a.mark=id;a.Age=age;a.side=dir;a.Route=route;
        a.signal=at;a.duration=length;a.stand=home;a.origin=entry;a.aim=t;a.pick=second;a.drift=lead;a.sole=floor;
        a.q=q;a.captain=Main.player[q.owner];a.here=q.Center;a.From=a.To=q.Center;
        q.localNPCHitCooldown=-1;
    }
}
