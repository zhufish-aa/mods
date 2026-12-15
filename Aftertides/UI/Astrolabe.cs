using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using System;
namespace Aftertides;

// Follow the active vanilla bar style's anchor, hiding and numerical-display choices.
// Each engraved diamond is a real threshold from the same table as the fight.
public sealed class Astrolabe:ModBossBar
{
    public override string Texture=>"Aftertides/Assets/FX/Astrolabe";
    int face=-1;
    public override bool? ModifyInfo(ref BigProgressBarInfo info,ref float life,ref float lifeMax,ref float shield,ref float shieldMax)
    {
        int index=info.npcIndexToAimAt;
        if((uint)index>=Main.maxNPCs)return false;
        var boss=Main.npc[index];
        if(!boss.active||boss.ModNPC is not TideLord)return false;
        face=boss.GetBossHeadTextureIndex();
        return null;
    }
    public override Asset<Texture2D> GetIconTexture(ref Rectangle? iconFrame)
        =>face>=0&&face<TextureAssets.NpcHeadBoss.Length?TextureAssets.NpcHeadBoss[face]:null;
    public override bool PreDraw(SpriteBatch spriteBatch,NPC npc,ref BossBarDrawParams drawParams)
    {
        if(npc.ModNPC is not TideLord lord||drawParams.LifeMax<=0)return true;
        if(!ModContent.GetInstance<Display>().Dial||drawParams.ShieldMax>0)return true;
        var d=drawParams;
        var c=d.BarCenter;
        int left=(int)c.X-255,top=(int)c.Y-32;
        float a=Math.Clamp(d.BarColor.A/255f,0,1);
        var f=Atlas.Data[lord.Index];
        var edge=Color.Lerp(f.Pearl,new Color(225,241,246),.26f);
        var hue=Color.Lerp(f.Crest,f.Pearl,.25f);
        var depth=Color.Lerp(f.Depth,new Color(9,27,57),.51f);
        float progress=Math.Clamp(d.Life/d.LifeMax,0,1);
        int width=(int)MathF.Ceiling(382*progress);
        var origin=new Vector2(left,top);
        float time=Main.GlobalTimeWrappedHourly;
        spriteBatch.Draw(Ink.Art("FX/Astrolabe"),origin,Color.White*a);
        var medal=origin+new Vector2(42,32);
        Ink.Haze(spriteBatch,medal,f.Crest,.55f*a,27);
        var portrait=Ink.Art("Boss/"+f.Key+"_Head_Boss");
        spriteBatch.Draw(portrait,medal,null,Color.White*a,0,portrait.Size()*.5f,1,SpriteEffects.None,0);
        // Clip artwork to the real health value. Keep the frame, portrait
        // and numeric anchor fixed; ornament never interpolates the endpoint.
        var strip=Ink.Art("UI/Mariner");
        void Layer(int sx,int sy,int x,int y,int w,int h,Color tint)
        {
            if(w<=0||h<=0)return;
            spriteBatch.Draw(strip,new Rectangle(left+x,top+y,w,h),
                new Rectangle(sx,sy,w,h),tint*a);
        }
        Layer(0,176,77,23,382,19,Color.White);
        if(width>0)
        {
            Layer(0,198,77,24,width,17,hue);
            Layer(0,236,77,24,width,17,depth);
            Layer(0,218,77,24,width,17,edge);
            if(!Glass.Quiet)
            {
                // Little breaks in the enamel catch light. Their phase lives
                // in the whole trough, never in a modulus of shrinking HP.
                for(int k=0;k<7;k++)
                {
                    float u=(time*(.034f+k*.0021f)+k*.347f)%1;
                    float beat=MathF.Sin(u*5*MathHelper.Pi+k*1.96f);
                    int px=(int)(u*376);
                    if(px+6>=width)continue;
                    int py=(int)(30+2.6f*beat+2*(k%2));
                    Layer(436,222,77+px,py,6,6,edge*(.19f+.34f*beat*beat));
                }
            }
            int end=76+width;
            Layer(434,178,end-5,24,10,17,Color.White);
            var spark=origin+new Vector2(end,32);
            float glint=Glass.Quiet?.24f:.18f+.40f*MathF.Pow(Math.Max(0,MathF.Sin(time*3.5f)),4);
            Ink.Haze(spriteBatch,spark,edge,glint*a,20);
            spriteBatch.Draw(strip,spark,new Rectangle(390,222,18,14),Color.White*(glint*a),
                0,new Vector2(9,7),.88f,SpriteEffects.None,0);
        }
        for(int j=0;j<3;j++)
        {
            float k=TideLord.Threshold(lord.Index,j);
            if(k<=0)break;
            int anchor=77+(int)MathF.Round(k*382);
            Layer(progress>k?394:412,178,anchor-5,17,10,30,Color.White);
        }
        if(d.ShowText||new Rectangle(left+65,top+16,406,33).Contains(Main.mouseX,Main.mouseY)){
            string label=$"{(int)d.Life} / {(int)d.LifeMax}";
            Utils.DrawBorderString(spriteBatch,label,origin+new Vector2(267,32)+d.TextOffset,Color.White*a,.80f,.5f,.5f);
        }
        return false;
    }
}
