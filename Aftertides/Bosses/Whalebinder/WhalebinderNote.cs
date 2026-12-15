using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;
using Beat=Aftertides.WhaleCable.Beat;

namespace Aftertides;

public sealed partial class Whalebinder
{
    // Leave exactly paired banks. If other mods are already close to the
    // projectile limit, skip this phrase instead of replacing player shots.
    static bool HaveSpace(int count)
    {
        int reserve=count+36;
        for(int p=0;p<Main.maxProjectiles;p++)
            if(!Main.projectile[p].active && --reserve==0)return true;
        return false;
    }
    void Sing()
    {
        if(!Host || !Rope.Ready)return;
        int number=WhaleLoom.Score(Rope,out var part);
        if(number==0 || !HaveSpace(number*2))return;
        var source=NPC.GetSource_FromAI();
        var type=ModContent.ProjectileType<WhalebinderNote>();
        int damage=(int)((37+Rope.Phase*4)*(Main.masterMode?.54f:Main.expertMode?.67f:1));
        for(int k=0;k<number;k++)
        for(int hand=-1;hand<=1;hand+=2)
        {
            var cell=WhaleLoom.Compose(Rope,part,k,number,hand);
            int id=Projectile.NewProjectile(source,cell.At(0),Vector2.Zero,type,damage,0,
                Main.myPlayer,NPC.whoAmI,Salt,Rope.Sequence);
            if((uint)id>=Main.maxProjectiles)return;
            if(Main.projectile[id].ModProjectile is WhalebinderNote note)note.Set(cell);
        }
    }
}

public sealed class WhalebinderNote : ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Whalebinder/Shuttle";
    WhaleLoom plan;
    int age;
    bool ready;
    Whalebinder Boss=>Whalebinder.Owner((int)Projectile.ai[0],(int)Projectile.ai[1]);
    bool Bound
    {
        get
        {
            if(!ready || Boss is not Whalebinder b || !b.Rope.Ready || b.NPC.life<=0)return false;
            var rope=b.Rope;
            if(rope.Blank || rope.Move==Beat.Breach)return false;
            int seq=(int)Projectile.ai[2];
            if(plan.Overture)return seq==rope.Sequence && rope.Opening;
            if(plan.Rising)return seq==rope.Sequence && (rope.Still || rope.Move is Beat.LoopSign or Beat.Wind);
            if(!plan.Eye && !plan.Leaf)return seq==rope.Sequence && rope.Still;
            return seq==rope.Sequence && !rope.Opening;
        }
    }
    public int BeatIndex=>age;
    public int Warning=>plan.Tell;
    public bool First=>plan.Leader;
    public string Form=>plan.Part.ToString();
    public string Timbre=>plan.Eye?"Weft":plan.Leaf?"Page":"Reed";
    public int PitchStep=>plan.Interval;
    public float Level=>plan.Eye?.24f:plan.Leaf?.25f:.26f;
    public float AcrossLane=>Vector2.Dot(Projectile.Center-plan.Focus,plan.Across);
    public float AlongLane=>Vector2.Dot(Projectile.Center-plan.Focus,plan.Along);
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1500;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=22;
        Projectile.ignoreWater=true;Projectile.tileCollide=false;
        Projectile.penetrate=-1;
        Projectile.hostile=true;Projectile.friendly=false;
        Projectile.netImportant=true;Projectile.timeLeft=162;
    }
    public override bool ShouldUpdatePosition()=>false;
    internal void Set(WhaleLoom loom)
    {
        plan=loom;age=-plan.Offset;
        ready=true;
        Projectile.Center=plan.At(0);Projectile.netUpdate=true;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(ready);
        if(!ready)return;
        w.Write((short)age);
        plan.Write(w);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        ready=r.ReadBoolean();
        if(!ready)return;
        age=r.ReadInt16();plan=WhaleLoom.Read(r);
        if((uint)plan.Part>(uint)LoomPart.TwinVoice || plan.Number is <2 or >32 || plan.Course>3 ||
            plan.Index>=plan.Number || Abs(plan.Hand)!=1)
        { ready=false;return; }
        Projectile.Center=plan.AtAge(age);
    }

    public override void AI()
    {
        if(!Bound)
        {
            if(Main.netMode!=NetmodeID.MultiplayerClient)Projectile.Kill();
            return;
        }
        age++;
        if(age<0)return;
        if(age>plan.Tell+plan.Flight){Projectile.Kill();return;}
        Projectile.Center=plan.AtAge(age);
        if(age==plan.Tell && plan.Leader)
        {
            if(!Main.dedServ)
            {
                SoundStyle cue=plan.Eye?WhaleVoices.Weft:plan.Leaf?WhaleVoices.Page:WhaleVoices.Reed;
                SoundEngine.PlaySound(cue with {Pitch=plan.Interval/12f},
                    plan.Rising?Vector2.Lerp(plan.Focus,Projectile.Center,.31f):Projectile.Center);
            }
            if(SurgeFragments.Observe)
                WhaleMarks.Add(Projectile.Center,
                    WhaleCable.Towards(plan.At(.03f)-Projectile.Center,plan.Along),
                    WhaleMarks.Cause.Scute,14108+Projectile.identity);
        }
    }
    public override bool? CanDamage()=>Bound && age>plan.Tell && age<=plan.Tell+plan.Flight;
    public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox)
    {
        if(CanDamage()!=true)return false;
        for(int k=0;k<=5;k++)
            if(Whalebinder.Touch(targetHitbox,plan.AtAge(age-k*.2f),plan.Radius))return true;
        return false;
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)=>
        WhaleMarks.Add(target.Center,WhaleCable.Towards(Projectile.Center-plan.AtAge(age-1),plan.Along),
            WhaleMarks.Cause.Strike,Projectile.identity+17293);
    public override void OnKill(int timeLeft)
    {
        // One answering ripple per bank; not a full-screen white flash when
        // the entire harp is cut, nor a hidden hazard on the old path.
        if(ready && age>plan.Tell && plan.Index==0)
            WhaleMarks.Add(Projectile.Center,WhaleCable.Towards(Projectile.Center-plan.AtAge(age-1),plan.Along),
                WhaleMarks.Cause.Scute,Projectile.identity+17753);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Paint(Main.spriteBatch,Main.screenPosition);return false;
    }
    public void Paint(SpriteBatch batch,Vector2 camera)
    {
        if(!Bound || age<0)return;
        if(plan.Guide)Channels(camera);
        if(plan.Offshore && plan.Index==0)
            WhaleBreaker.Front(plan,age,camera,unchecked(0x4177f+Projectile.identity*1319));
        if(age<=plan.Tell)Forewave(camera);
        else Sails(batch,camera);
    }

    void Channels(Vector2 camera)
    {
        float gain=EaseOutExpo(age/11f)*(1-EaseInCubic((age-plan.Tell-6)/18f));
        if(gain<=0)return;
        for(int hand=-1;hand<=1;hand+=2)
        {
            if(plan.Leaf && hand<0)continue;
            Vector2 dir=plan.Twin?plan.Along:plan.Across;
            float gap=plan.Overture?161:plan.Eye?225:285;
            var center=plan.Focus+dir*(hand*gap)-camera;
            var axis=dir*hand;
            var flank=WhaleCable.Across(axis);
            for(int k=-1;k<=1;k+=2)
            {
                float flutter=Sin(age*.14f+k*.46f);
                var p=center+flank*(k*(86+6*flutter));
                float a=axis.ToRotation()+k*(.68f+.09f*flutter);
                TideFX.Stamp(Sigil.SmokePuff,p,new(67,49),a,WhalePaint.Wake,.73f*gain);
                TideFX.Infuse(Sigil.WhaleSleeve,p,new(48,36),a,WhalePaint.Wake,.86f*gain,
                    age,flipX:k<0,motion:Current.Vein);
                if(!Glass.Quiet && age%6==1)
                    TideFX.Spray(Projectile.identity*863+age*4+hand*2+k,p,axis*4,Sigil.Foam,WhalePaint.Wake,2,1,13,10);
            }
        }
    }

    void Forewave(Vector2 camera)
    {
        var rim=plan.At(0)-camera;
        var axis=WhaleCable.Towards(plan.At(.03f)-plan.At(0),plan.Along);
        float angle=axis.ToRotation();
        float rise=EaseOutExpo(age/10f);
        float press=EaseInCubic(age/(float)plan.Tell);
        // Light the actual launch socket. The fins close into the dart;
        // no moving ghost at a second, fictitious hit position.
        TideFX.Stamp(Sigil.SmokePuff,rim,new(37,30),angle,Ember,.64f*rise);
        for(int hand=-1;hand<=1;hand+=2)
        {
            float spread=hand*(1-press);
            var p=rim+WhaleCable.Across(axis)*(spread*5)-axis*(5*(1-press));
            TideFX.Stamp(Sigil.WhaleShed,p,new(25-5*press,11),angle+PI+spread*.54f,Ember,
                (.54f+.37f*press)*rise,age*.009f);
        }
        if(age>=plan.Tell-3)
            TideFX.Flash(rim,plan.Margin?31:23,Ember,age-plan.Tell+3,.48f);
    }

    void Sails(SpriteBatch batch,Vector2 camera)
    {
        int life=age-plan.Tell;
        float time=age/60f;
        var point=Projectile.Center-camera;
        var dir=WhaleCable.Towards(point+camera-plan.AtAge(age-1),plan.Along);
        float a=dir.ToRotation();
        var ink=Ember;
        float unravel=EaseOutBack(life*.16f);
        float scale=1.05f+.09f*unravel;
        bool small=plan.Part is LoomPart.NarrowEye or LoomPart.Following or LoomPart.ForeEdge;
        var card=small?"Whalebinder/Call":plan.Eye || plan.Twin?"Whalebinder/Shuttle":
            plan.Leaf?"Whalebinder/Folio":"Whalebinder/Harp";
        Texture2D art=Ink.Art(card);
        float angle=a;
        var pivot=art.Size()*.5f;
        SpriteEffects flip=dir.X<0?SpriteEffects.FlipVertically:SpriteEffects.None;
        batch.Draw(art,point,null,new Color(28,12,36)*.83f,angle,pivot,scale*1.09f,flip,0);
        batch.Draw(art,point,null,Color.White,angle,pivot,scale,flip,0);
        TideFX.Stamp(Sigil.SharpSpark,point+dir*8,new(15,9),a,Ember,.71f,time*.61f);
        if(life<=3)TideFX.Flash(point,25,Gold,life-1,.41f);
        if(!Glass.Quiet && age%6==plan.Index%6)
            TideFX.Spray(0x149311^Projectile.identity*1321^age,point-dir*9,-dir*1.9f,
                Sigil.SharpSpark,ink,2,1.9f,13,6,.053f);
    }
}
