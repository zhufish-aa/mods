using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Aftertides;
using T=Terraria.Main;
namespace CloudStage;
public sealed partial class Studio {
    readonly bool daylight=Environment.GetEnvironmentVariable("STUDIO_CASE")=="day";
    readonly bool wallTest=Environment.GetEnvironmentVariable("STUDIO_CASE")=="wall";
    void Draw(NPC n,bool boss,int family,int tick,Matrix transform,Item item,int id,NPC far){
        var random=T.rand;
        try{
            T.dedServ=false;T.myPlayer=0;
            g.SetRenderTarget(target);g.Clear(new Color(10,19,36));
            var screen=T.screenPosition;
            void Begin()=>batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,transform);
            Begin();
            if(daylight && !boss && CrestLane(id)){
                TideWindow.Clouds(batch,T.screenWidth,T.screenHeight,screen,tick/60f+3,1,true);
            }else{
                TideWindow.Paint(batch,T.screenWidth,T.screenHeight,screen,Math.Min(19,family-1),0,tick/60f+3,1,0);
                batch.Draw(maps["FX/Pixel"],new Rectangle(0,0,T.screenWidth,T.screenHeight),new Color(2,5,14)*(boss?.25f:.48f));
            }
            // The offscreen stage has no vanilla terrain renderer. Display
            // the actual occupied cells used by the lamp obstruction test.
            if(wallTest && !boss && id==72 && tick>=6) {
                int col=(int)n.Center.X/16+2;
                for(int y=91;y<=99;y++) if(T.tile[col,y].HasTile)
                    batch.Draw(maps["Islets/Stone1"],new Vector2(col*16,y*16)-screen,
                        new Rectangle(18*(1+y%3),18,16,16),Color.White);
            }
            if(boss)Call("CounterpointInk","Paint",batch,screen,T.screenWidth,T.screenHeight);
            batch.End();
            Call("TidalRenderer","Back",g,transform,screen);
            Begin();
            if(boss)n.ModNPC.PreDraw(batch,screen,Color.White);
            else Call("Ink","Seal",batch,n.Center-screen,30f,new Color(252,195,123),.52f,tick*.008f,4);
            if(far!=null)Call("Ink","Seal",batch,far.Center-screen,30f,new Color(252,195,123),.52f,tick*.008f,4);
            var at=(boss?home:player.Center)-screen;
            var glow=maps["FX/Halo"];
            var feet=at+new Vector2(0,22);
            batch.Draw(glow,feet,null,new Color(94,201,242,0)*.72f,0,glow.Size()*.5f,new Vector2(110f/glow.Width,20f/glow.Height),SpriteEffects.None,0);
            batch.Draw(maps["FX/Pixel"],new Rectangle((int)feet.X-19,(int)feet.Y,38,1),new Color(163,234,247));
            string outfit=boss?"Guard":((id-1)%4) switch{0=>"Guard",1=>"Lookout",2=>"Mage",_=>"Keeper"};
            string suit=family==21?"Skywhale":Terraria.ModLoader.ModContent.GetModNPC(Boss(family)).Name;
            string kit="Wardrobe/Atelier"+suit+outfit;
            var facing = !boss && CrestLane(id) && player.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            void Layer(string part,int col=0,int row=0)=>batch.Draw(maps[kit+part],at-new Vector2(20,30),new Rectangle(col*40,row*56,40,56),Color.White,0,Vector2.Zero,1,facing,0);
            Layer("Boots_Legs");
            Vector3 stance = !boss && (CrestLane(id) || id is 49 or 74 or 8 or 28 or 40 or 7 or 10 or 58 or 64 or 80 or 81 or 1 or 83 or 30 or 42 or 73 or 26 or 71 or 16 or 56 or 33 or 48 or 32 or 39 or 23 or 41 or 45 or 55 or 57 or 65 or 68) && player.itemAnimation > 0
                ? (Vector3)Call("ParticleTrace","CutStance",player) : Vector3.Zero;
            var shift = new Vector2(stance.X,stance.Y);
            if (stance != Vector3.Zero) {
                void Upper(string part,float offset,float tilt) => batch.Draw(maps[kit+part],
                    at+shift+new Vector2(offset,0),new Rectangle(0,0,40,56),Color.White,tilt,
                    new Vector2(20,30),1,facing,0);
                Upper("Coat_Body",0,stance.Z);
                Upper("Helm_Head",stance.Z*6,stance.Z*.38f);
            } else {
                Layer("Coat_Body");Layer("Helm_Head");
            }
            if(!boss&&!item.noUseGraphic&&player.itemAnimation>0){
                if(Call("ParticleTrace","WeaponPose",player) is DrawData pose) {
                    // The isolated suit has no animated arm layer. Connect its
                    // shoulder to the same hand position as the client renderer.
                    var shoulder=at+shift+new Vector2(facing==SpriteEffects.None?1:-1,-4).RotatedBy(stance.Z);
                    Vector2 grip=pose.position;
                    if(!float.IsFinite(grip.X+grip.Y+pose.rotation) ||
                        Vector2.Distance(shoulder,grip)>36)throw new Exception($"Invalid hand position {id}: {grip-at}");
                    var pixel=maps["FX/Pixel"];
                    void Sleeve(Vector2 start,Vector2 end,float width,Color colour) {
                        var d=end-start;
                        batch.Draw(pixel,start,new Rectangle(0,0,1,1),colour,d.ToRotation(),new Vector2(0,.5f),
                            new Vector2(d.Length(),width),SpriteEffects.None,0);
                    }
                    Sleeve(shoulder,grip,8,new Color(19,21,37));
                    Sleeve(shoulder,grip,5,new Color(75,104,143));
                    Sleeve(shoulder,Vector2.Lerp(shoulder,grip,.38f),6,new Color(168,160,126));
                    if(pose.scale.X>0)pose.Draw(batch);
                    Sleeve(Vector2.Lerp(shoulder,grip,.76f),grip,5,new Color(246,197,132));
                    if(tick==0)Log($"Grip {id} offset={grip-at} angle={pose.rotation} scale={pose.scale.X}");
                } else if(item.ModItem is not WakeArt art || art.Slot%4==3) {
                    var blade=maps[item.ModItem.Texture.Substring("Aftertides/Assets/".Length)];
                    float f=1-player.itemAnimation/(float)player.itemAnimationMax;
                    float angle=id%4==2 ? -.07f : -.45f-.45f*MathF.Sin(f*3.14f);
                    var pos=at+new Vector2(1,1)+angle.ToRotationVector2()*13;
                    batch.Draw(blade,pos,null,Color.White,angle+MathHelper.PiOver4,blade.Size()*new Vector2(.23f,.77f),
                        Math.Min(1,48f/blade.Width),SpriteEffects.None,0);
                }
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
