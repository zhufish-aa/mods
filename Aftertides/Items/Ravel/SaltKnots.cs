using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Aftertides;

// Functional suit and up to four independent, ordinary accessory slots.
// No enemy marks, private projectiles or extra packets. Rewards go into the
// normal player pass; the icon is a read-out, never the source of a stat.
public sealed class SaltKnots : ModPlayer
{
    internal int Worn=-1;
    int offered,visible,silence,retune;
    bool free;
    internal RavelMotion Suit {get; private set;}
    RavelMotion[] trinkets;
    internal RavelMotion Charm(int school)=>trinkets[school];
    public int Pattern=>Suit.School;
    public int Stage=>Suit.Pending;
    public int Window=>Suit.Window;
    public int Rest=>Suit.Cooldown;
    public int JewelStage(int school)=>trinkets[school].Pending;
    public int JewelWindow(int school)=>trinkets[school].Window;
    public int JewelRest(int school)=>trinkets[school].Cooldown;

    public override void Initialize()
    {
        Suit=new RavelMotion();
        trinkets=new[]{new RavelMotion(true),new RavelMotion(true),new RavelMotion(true),new RavelMotion(true)};
    }
    public override void ResetEffects(){Worn=-1;offered=visible=0;}
    internal void String(int school,bool hidden)
    {
        if((uint)school>=4)return;
        offered|=1<<school;
        if(!hidden)visible|=1<<school;
    }
    void Leave(bool entry)
    {
        ResetEffects();
        free=false;
        silence=retune=0;
        Suit.Clear(entry);
        foreach(var k in trinkets)k.Clear(entry);
    }
    public override void OnEnterWorld()=>Leave(true);
    public override void UpdateDead()=>Leave(true);

    static bool Ground(Player p)
    {
        if(Math.Abs(p.velocity.Y)>.1f)return false;
        var foot=p.position+new Vector2(1,p.gravDir<0?-3:p.height);
        return Collision.SolidCollision(foot,p.width-2,3,p.gravDir>0);
    }
    bool Shown(RavelMotion k)=>k.School>=0 && (!k.Jewel || (visible&(1<<k.School))!=0);
    static bool Owner(Player p)=>p.whoAmI==Main.myPlayer && Main.netMode!=NetmodeID.Server;
    void Feed(Player p)
    {
        // Merge the two droplets before the native cap / number popup.
        int amount=RavelMotion.Ink(Suit,trinkets[2],p.statMana,p.statManaMax2,Owner(p));
        if(amount==0)return;
        p.statMana+=amount;
        if(!Main.dedServ)p.ManaEffect(amount);
    }
    static void Guard(Player p,float n)=>p.endurance+=Math.Clamp(.66f-p.endurance,0,n);
    void Apply(Player p)
    {
        if(Suit.Window>0)
            switch(Suit.School)
            {
                case 0: Guard(p,.10f);p.GetAttackSpeed(DamageClass.Melee)+=.18f;break;
                case 1: p.GetAttackSpeed(DamageClass.Ranged)+=.30f;break;
                case 2: p.GetAttackSpeed(DamageClass.Magic)+=.20f;break;
            }
        if(trinkets[0].Window>0){Guard(p,.05f);p.noKnockback=true;}
        if(trinkets[2].Falling)
            p.manaCost-=Math.Clamp(p.manaCost-.20f,0,.15f);
        Feed(p);
    }
    public override bool CanConsumeAmmo(Item weapon,Item ammo)=>
        trinkets[1].Window<=0 || !weapon.CountsAsClass(DamageClass.Ranged);
    static bool Singer(Projectile q)=>q.minion || ProjectileID.Sets.MinionShot[q.type];
    public override void ModifyHitNPCWithProj(Projectile proj,NPC target,ref NPC.HitModifiers modifiers)
    {
        if(proj.owner!=Player.whoAmI || !Singer(proj) || !proj.CountsAsClass(DamageClass.Summon))return;
        // Apply after spawning too. A full choir need not be dismissed.
        if(Suit.School==3&&Suit.Window>0)modifiers.FinalDamage*=1.17f;
        if(trinkets[3].Window>0)modifiers.ArmorPenetration+=12;
    }

    public override void PostUpdateEquips()
    {
        var p=Player;
        if(!p.active || p.dead || p.ghost){Leave(false);return;}
        if(silence>0)--silence;
        if(retune>0)--retune;
        free=!p.mount.Active && p.grapCount==0 && !p.pulley && !p.CCed;
        var steering=new Vector2((p.controlRight?1:0)-(p.controlLeft?1:0),
            ((p.controlDown?1:0)-(p.controlUp||p.controlJump?1:0))*p.gravDir);
        bool grounded=(Worn==1 || Worn==2 || (offered&4)!=0) && Ground(p);
        Suit.Tick(Worn,p.Center,p.gravDir,steering,grounded,free);
        for(int i=0;i<4;i++)
            trinkets[i].Tick((offered&(1<<i))!=0?i:-1,p.Center,p.gravDir,steering,grounded,free);
        if(Worn<0 && offered==0)return;
        Apply(p);
        if(!Owner(p)||Main.dedServ||Main.gameMenu)return;
        if(HasPhrase && !p.HasBuff<WhaleSkein>() && p.CountBuffs()<Player.MaxBuffs)
            p.AddBuff(ModContent.BuffType<WhaleSkein>(),3,true);
        if(silence>0 || p.invis)return;
        var echo=Pick(2);
        if(echo==null)return;
        SoundStyle note=echo.School switch{0=>WhaleStudio.Splice,1=>WhaleStudio.Home,2=>WhaleStudio.Leaf,_=>WhaleStudio.Bell};
        SoundEngine.PlaySound(note with{Volume=.14f},p.Center);
        silence=26;
    }
    void Strike(DamageClass kind,NPC target,int damage,Projectile q)
    {
        var p=Player;
        if(!free || damage<=0 || target.friendly || target.lifeMax<=5 || target.dontTakeDamage ||
            p.dead || p.ghost || (Worn<0&&offered==0))return;
        for(int school=0;school<4;school++)
        {
            bool full=Worn==school && Suit.School==school;
            bool jewel=(offered&(1<<school))!=0 && trinkets[school].School==school;
            if(!(full || jewel) || !kind.CountsAsClass(Wardrobe.Kind(school)))continue;
            if(school==3 && (q==null || !Singer(q)))continue;
            bool command=school==3&&retune==0 &&
                (p.HasMinionAttackTargetNPC && p.MinionAttackTargetNPC==target.whoAmI ||
                    q.ModProjectile is WhaleSinger singer && singer.Answering);
            if(command)retune=16;
            // Anchor at the struck face for a giant boss, not at the remote
            // centre of its hitbox. Other schools read the actual hit side.
            var point=school==0?Vector2.Clamp(p.Center,target.position,target.position+target.Size):target.Center;
            bool air=school==2&&!Ground(p);
            if(full)Suit.Strike(p.Center,point,p.direction,air,command);
            if(jewel)trinkets[school].Strike(p.Center,point,p.direction,air,command);
        }
    }
    public override void OnHitNPCWithProj(Projectile proj,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if(proj.owner==Player.whoAmI)
            Strike(proj.DamageType,target,damageDone,proj);
    }
    public override void OnHitNPCWithItem(Item item,NPC target,NPC.HitInfo hit,int damageDone)=>
        Strike(item.DamageType,target,damageDone,null);
    public override void OnHurt(Player.HurtInfo info){Suit.Hurt();trinkets[2].Hurt();}

    internal bool HasPhrase
    {
        get{
            if(Suit.Busy)return true;
            foreach(var k in trinkets)if(k.Busy)return true;
            return false;
        }
    }
    // 0: hint, 1: strongest visual pulse, 2: one new sound. A suit and
    // charm resolving on the same beat must not double the visual density.
    internal RavelMotion Pick(int mode)
    {
        RavelMotion best=null;
        int priority=-1;
        for(int i=-1;i<4;i++)
        {
            var k=i<0?Suit:trinkets[i];
            if(!Shown(k))continue;
            int score=mode switch{
                0=>k.Pending>0?k.Pending:-1,
                1=>k.Curl<0?-1:64-Math.Abs(k.Curl-RavelMotion.DrawIn),
                _=>k.Opened?1:-1
            };
            if(score<=priority)continue;
            best=k;priority=score;
        }
        return best;
    }
    public static void Submit(Vector2 camera)
    {
        if(Main.gameMenu || (uint)Main.myPlayer>=Main.maxPlayers)return;
        var p=Main.LocalPlayer;
        if(p==null || !p.active || p.dead || p.ghost || p.invis)return;
        if(p.TryGetModPlayer<SaltKnots>(out var k) && k.Pick(1) is RavelMotion echo)
            RavelSilk.Show(p,echo,camera);
    }
}

public sealed class WhaleSkein : ModBuff
{
    public override string Texture=>RavelDress.Path+"WhaleSkein";
    public override void SetStaticDefaults(){Main.buffNoTimeDisplay[Type]=true;Main.buffNoSave[Type]=true;}
    public override void Update(Player p,ref int idx)
    {
        if(p.GetModPlayer<SaltKnots>().HasPhrase)p.buffTime[idx]=3;
        else{p.DelBuff(idx);--idx;}
    }
    public override void ModifyBuffText(ref string buffName,ref string tip,ref int rare)
    {
        if((uint)Main.myPlayer>=Main.maxPlayers || !Main.LocalPlayer.TryGetModPlayer<SaltKnots>(out var s))return;
        string body="";
        for(int i=-1;i<4;i++)
        {
            var k=i<0?s.Suit:s.Charm(i);
            if(!k.Busy)continue;
            string key=k.Window>0?(k.Jewel?"Charm":"Set")+k.School:
                k.Curl>=0?k.Curl<RavelMotion.DrawIn?"Coil":"Spent":
                k.School==3&&k.Pending>=2?"Reply":
                k.School==1&&k.NextSide!=0?k.NextSide<0?"Left":"Right":"Seek"+k.School;
            string prefix="Mods.Aftertides.Ravel.";
            if(body.Length>0)body+="\n";
            body+=Language.GetTextValue(prefix+(k.Jewel?"Jewel":"Dress"))+" "+Language.GetTextValue(prefix+key);
        }
        if(body.Length>0)tip=body;
    }
}
