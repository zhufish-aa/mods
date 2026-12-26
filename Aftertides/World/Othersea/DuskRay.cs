using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;

namespace Aftertides;

// A kite that first swims across the player's path, folds its fins to
// telegraph, then dives along the sampled vector. Only the dive hurts.
public sealed class DuskRay : ModNPC
{
    public override string Texture=>"Aftertides/Assets/Othersea/Ray";
    public override void SetStaticDefaults()=>Main.npcFrameCount[Type]=6;
    public override void SetDefaults(){
        NPC.width=62;NPC.height=32;NPC.aiStyle=-1;NPC.noGravity=true;NPC.noTileCollide=true;
        NPC.lifeMax=4400;NPC.damage=83;NPC.defense=28;NPC.knockBackResist=.16f;NPC.value=Item.buyPrice(silver:35);
        NPC.HitSound=SoundID.NPCHit5;NPC.DeathSound=SoundID.NPCDeath6;
    }
    public override void SetBestiary(BestiaryDatabase database,BestiaryEntry entry)
        =>entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.OtherseaRay"));
    public override float SpawnChance(NPCSpawnInfo spawnInfo)=>0;
    public override void ModifyNPCLoot(NPCLoot loot)=>loot.Add(ItemDropRule.Common(ModContent.ItemType<WindowGlass>(),2));
    int Beat=>(int)NPC.ai[1]%138;
    public override bool CanHitPlayer(Player target,ref int cooldownSlot)=>Beat>=88&&Beat<114&&
        (NPC.ai[0]>0||!Atlas.Busy()&&!Wildlife.Refuge(target.Center)&&!Wildlife.Refuge(NPC.Center)&&
            Collision.CanHitLine(NPC.Center,1,1,target.Center,1,1));
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers){
        if(!Othersea.Bright(NPC.Center))modifiers.FinalDamage*=.25f;
    }
    public override void AI(){
        if(!Othersea.Active){NPC.active=false;return;}
        NPC.TargetClosest(false);
        var player=Main.player[NPC.target];
        var anchor=(int)NPC.ai[0]-1;
        if(player.dead||!player.active||anchor>=0&&Vector2.DistanceSquared(player.Center,Othersea.Ports[anchor].At)>1600*1600){
            NPC.EncourageDespawn(15);NPC.velocity.Y-=.26f;return;
        }
        NPC.ai[1]=(NPC.ai[1]+1)%138;
        int t=Beat;
        if(t<60){
            float sign=NPC.whoAmI%2==0?1:-1;
            Vector2 destination=player.Center+new Vector2(sign*235,-112+56*MathF.Sin(t*.067f+NPC.whoAmI));
            NPC.velocity=Vector2.Lerp(NPC.velocity,(destination-NPC.Center)*.063f,.12f);
        }else if(t<88){
            NPC.velocity*=.85f;
            if(t==66){
                var d=(player.Center+player.velocity*6-NPC.Center).SafeNormalize(Vector2.UnitY);
                NPC.ai[2]=d.X;NPC.ai[3]=d.Y;NPC.netUpdate=true;
            }
        }else if(t==88)NPC.velocity=new Vector2(NPC.ai[2],NPC.ai[3])*16f;
        else if(t>=114)NPC.velocity*=.9f;
        NPC.spriteDirection=NPC.velocity.X<0?-1:1;
        NPC.rotation=MathHelper.Clamp(NPC.velocity.Y*.027f,-.65f,.65f)*NPC.spriteDirection;
    }
    public override void FindFrame(int frameHeight){
        NPC.frame.Y=frameHeight*(Beat>=66&&Beat<114?3:((int)(NPC.frameCounter++/5)%6));
    }
    public override void OnKill()=>Othersea.Fell(NPC);
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color drawColor){
        bool exposed=Othersea.Bright(NPC.Center);
        var v=NPC.Center-screen;
        if(Beat>=66&&Beat<88) {
            var dir=new Vector2(NPC.ai[2],NPC.ai[3]);
            for(int j=0;j<17;j++){
                float x=j*23+(Beat-66)%8*2;
                b.Draw(Ink.Art("FX/Pixel"),v+dir*x,new Rectangle(0,0,1,1),new Color(255,120,87,0)*(.5f+.5f*j/17),
                    dir.ToRotation(),Vector2.Zero,new Vector2(13,2),SpriteEffects.None,0);
            }
        }
        b.Draw(Ink.Art("Othersea/Ray"),v,NPC.frame,exposed?Color.White:new Color(108,140,227,158),
            NPC.rotation,NPC.frame.Size()*.5f,1,NPC.spriteDirection<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        return false;
    }
}
