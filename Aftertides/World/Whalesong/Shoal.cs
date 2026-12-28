using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

// The three crews share a count but not motion, silhouette, or firing logic.
// They can swim through the wreckage in either world.
public sealed class AbyssShoal : ModNPC
{
    public override string Texture=>"Aftertides/Assets/Othersea/TideFang";
    int Crew=>(int)NPC.ai[0];
    int Serial=>(int)NPC.ai[3];
    int Cycle=>Crew==0?105:Crew==1?139:166;
    int Tick=>(int)NPC.ai[1]%Cycle;
    public override void SetStaticDefaults()=>Main.npcFrameCount[Type]=12;
    public override void SetDefaults(){
        NPC.width=44;NPC.height=36;NPC.lifeMax=4900;NPC.damage=112;NPC.defense=32;
        NPC.noGravity=NPC.noTileCollide=NPC.netAlways=true;
        NPC.aiStyle=-1;NPC.knockBackResist=.18f;NPC.value=Item.buyPrice(silver:36);
        NPC.HitSound=SoundID.NPCHit1;NPC.DeathSound=SoundID.NPCDeath1;
    }
    public override void SetBestiary(BestiaryDatabase db,BestiaryEntry entry)=>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.ShoalLore"));
    public override bool CheckActive()=>false;
    public override void ModifyNPCLoot(NPCLoot loot){
        loot.Add(ItemDropRule.Common(ModContent.ItemType<PhosphorSac>(),3));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<AbyssalMarrow>(),4));
    }
    public override void ModifyIncomingHit(ref NPC.HitModifiers hit){
        if(Whalesong.Lit(NPC.Center)){hit.DefenseEffectiveness*=.1f;hit.SetCrit();}
    }
    public override void OnKill()=>Whalesong.Credit();
    public override bool CanHitPlayer(Player p,ref int slot)=>Crew==0&&Tick is >=38 and <75;
    public override void AI(){
        var p=Whalesong.Prey(NPC.Center);
        if(p==null){NPC.velocity*=.93f;return;}
        NPC.target=p.whoAmI;NPC.timeLeft=600;NPC.ai[1]++;
        int t=Tick,side=(int)NPC.ai[2];
        var dir=(p.Center-NPC.Center).SafeNormalize(Vector2.UnitX);
        if(Crew==0){
            if(t<38){
                NPC.velocity=Vector2.Lerp(NPC.velocity,dir*(t<28?6:-2),.17f);
                NPC.spriteDirection=Math.Sign(dir.X);
                if(t==24)Foredeck.Play("Gill",NPC.Center,dir,.7f);
            }else if(t==38){
                NPC.velocity=dir*17;DeckSound.Play("Scuttle",NPC.Center,.34f);
            }else if(t>=75)NPC.velocity*=.91f;
        }else{
            float height=Crew==1?88*(Serial%3-1):-190;
            var flank=p.Center+new Vector2(333*side,height+36*Sin((NPC.ai[1]+Serial*57)*.063f));
            var delta=flank-NPC.Center;
            NPC.velocity=Vector2.Lerp(NPC.velocity,delta.SafeNormalize(Vector2.UnitY)*Min(9,delta.Length()*.08f),.12f);
            NPC.spriteDirection=dir.X>0?1:-1;
            if(Crew==1){
                if(t==42)Foredeck.Play("Fuse",NPC.Center+dir*22,dir,.8f);
                if(t is 66 or 83){
                    var muzzle=NPC.Center+dir*24;
                    Foredeck.Play("Broadside",muzzle,dir,.74f);DeckSound.Play("Report",muzzle,.57f);
                    AbyssCast.Fire(NPC,muzzle,dir.RotatedBy(t==66?.084:-.084)*11,Shot.Ball);
                    NPC.velocity-=dir*5;
                }
            }else if(t==66){
                Foredeck.Play("Vent",NPC.Center,dir,.78f);
                DeckSound.Play("Valve",NPC.Center,.53f);
                AbyssCast.Fire(NPC,NPC.Center,dir*13,Shot.Mine);
            }
        }
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color light){
        string name=Crew switch{0=>"TideFang",1=>"DeckGunner",_=>"TrenchSquid"};
        var map=Ink.Art("Othersea/"+name);
        int t=Tick,fire=Crew==0?38:66;
        int frame=t<fire-22||t>fire+26?t/6%4:t<fire?4+(t-fire+22)/6:8+(t-fire)/7;
        var pos=NPC.Center-screen;
        if(Crew==0)Ink.Haze(b,pos,new Color(68,221,253),.43f,49);
        if(Crew==1)Glass.Stroke(b,pos+new Vector2(-22,21),pos+new Vector2(23,21),Color.Cyan,.58f,10);
        b.Draw(map,pos,new Rectangle(0,frame*88,112,88),Whalesong.Lit(NPC.Center)?Color.White:new Color(185,200,251),
            Crew==0?NPC.velocity.Y*.028f*NPC.spriteDirection:0,new Vector2(56,Crew==1?59:44),1,
            NPC.spriteDirection<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        return false;
    }
}
