using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace CloudStage;
public sealed partial class Studio {
    void Draw(NPC n,bool boss,int family,int tick,Matrix transform,Item item,int id){
        var random=T.rand;
        try{
            T.dedServ=false;T.myPlayer=0;
            g.SetRenderTarget(target);g.Clear(new Color(10,19,36));
            var screen=T.screenPosition;
            void Begin()=>batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,transform);
            Begin();
            TideWindow.Paint(batch,T.screenWidth,T.screenHeight,screen,Math.Min(19,family-1),0,tick/60f+3,1,0);
            batch.Draw(maps["FX/Pixel"],new Rectangle(0,0,T.screenWidth,T.screenHeight),new Color(2,5,14)*(boss?.25f:.48f));
            if(boss)Call("CounterpointInk","Paint",batch,screen,T.screenWidth,T.screenHeight);
            batch.End();
            Call("TidalRenderer","Back",g,transform,screen);
            Begin();
            if(boss)n.ModNPC.PreDraw(batch,screen,Color.White);
            else Call("Ink","Seal",batch,n.Center-screen,30f,new Color(252,195,123),.52f,tick*.008f,4);
            var at=home-screen;
            var glow=maps["FX/Halo"];
            var feet=at+new Vector2(0,22);
            batch.Draw(glow,feet,null,new Color(94,201,242,0)*.72f,0,glow.Size()*.5f,new Vector2(110f/glow.Width,20f/glow.Height),SpriteEffects.None,0);
            batch.Draw(maps["FX/Pixel"],new Rectangle((int)feet.X-19,(int)feet.Y,38,1),new Color(163,234,247));
            string outfit=boss?"Guard":((id-1)%4) switch{0=>"Guard",1=>"Lookout",2=>"Mage",_=>"Keeper"};
            string suit=family==21?"Skywhale":Terraria.ModLoader.ModContent.GetModNPC(Boss(family)).Name;
            string kit="Wardrobe/Atelier"+suit+outfit;
            void Layer(string part,int col=0,int row=0)=>batch.Draw(maps[kit+part],at-new Vector2(20,30),new Rectangle(col*40,row*56,40,56),Color.White);
            Layer("Boots_Legs");Layer("Coat_Body");Layer("Helm_Head");
            if(!boss&&!item.noUseGraphic&&player.itemAnimation>0){
                var blade=maps[item.ModItem.Texture.Substring("Aftertides/Assets/".Length)];
                float f=1-player.itemAnimation/(float)player.itemAnimationMax;
                float angle=(id%4) switch { 1=>-1.15f+2.04f*MathHelper.SmoothStep(0,1,Math.Min(f*1.55f,1)),2=>-.07f,_=>-.45f-.45f*MathF.Sin(f*3.14f) };
                var hilt=new Vector2(blade.Width*.23f,blade.Height*.77f);
                var pos=at+new Vector2(1,1)+angle.ToRotationVector2()*13;
                batch.Draw(blade,pos,null,Color.White,angle+MathHelper.PiOver4,hilt,Math.Min(1,48f/blade.Width),SpriteEffects.None,0);
            }
            foreach(var p in T.ActiveProjectiles){
                var col=Color.White;var m=p.ModProjectile;
                if(m==null||!m.PreDraw(ref col))continue;
                if(m.Texture.StartsWith("Aftertides/Assets/")&&maps.TryGetValue(m.Texture.Substring(18),out var own))
                    batch.Draw(own,p.Center-screen,null,col,p.rotation,own.Size()*.5f,p.scale,SpriteEffects.None,0);
                m.PostDraw(col);
            }
            batch.End();
            Call("SurgeFragments","Impacts",screen);Call("AbyssalCinema","SubmitFront",screen);
            Call("TideFX","Flush",g,transform);
            g.SetRenderTarget(null);
        }finally{T.dedServ=true;T.rand=random;}
    }
}
