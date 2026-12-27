using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.Othersea;
using static System.MathF;

namespace Aftertides;

internal static partial class OtherseaArt
{
    static Effect lens;
    static bool failed;
    static readonly Vector4[] lamps=new Vector4[8];
    static int lights;
    static float Clock=>(Main.GameUpdateCount%216000UL)/60f;
    static float W=>Main.screenWidth;
    static float H=>Main.screenHeight;
    internal static void Release(){
        var old=lens;lens=null;failed=false;
        if(old!=null)Main.QueueMainThreadAction(old.Dispose);
    }
    static bool Prepare(GraphicsDevice g, Matrix view){
        if(failed)return false;
        try{
            if(lens==null||lens.IsDisposed||lens.GraphicsDevice!=g){
                lens?.Dispose();
                lens=new Effect(g,ModContent.GetInstance<Aftertides>().GetFileBytes("World/Othersea/Lamplight.fxb"));
            }
            lens.Parameters["ToScreen"].SetValue(view*Matrix.CreateOrthographicOffCenter(0,W,H,0,0,1));
            lens.Parameters["Tide"].SetValue(Clock);
            lens.Parameters["Outside"].SetValue(0f);
            lens.Parameters["Lamps"].SetValue(lamps);
            return true;
        }catch(Exception ex){
            ModContent.GetInstance<Aftertides>().Logger.Warn("Using lamplight fallback",ex);failed=true;return false;
        }
    }
    static bool InFrame(Vector2 v,float pad=260)=>v.X> -pad&&v.X<W+pad&&v.Y> -pad&&v.Y<H+pad;
    static void Add(Vector2 world,float range) {
        var v=world-Main.screenPosition;
        if(!InFrame(v,range+20))return;
        for(int j=0;j<lights;j++)if(Vector2.DistanceSquared(new Vector2(lamps[j].X,lamps[j].Y),v)<16){
            lamps[j].Z=Max(range,lamps[j].Z);return;
        }
        if(lights<lamps.Length)lamps[lights++]=new Vector4(v,range,0);
    }
    static void Collect(){
        lights=0;
        Array.Fill(lamps,new Vector4(-10000,-10000,0,0));
        var local=Main.LocalPlayer;
        if(Shining(local))Add(Flame(local),Range(local));
        if(Reflection.Here)for(int k=1;k<=Reflection.Bands;k++)if(Reflection.Lit(k)&&Reflection.Sites[k]!=default)Add(Reflection.Centre(k),281);
        for(int i=0;i<Ports.Length;i++)if(IsLit(i))Add(Ports[i].At,155);
        foreach(var post in Posts)if(post!=default)Add(post,174);
        foreach(var p in Main.ActivePlayers)if(p!=local&&Shining(p))Add(Flame(p),Range(p));
    }

    internal static void BeforeTiles(On_Main.orig_DoDraw_WallsTilesNPCs orig,Main game){
        if(Main.gameMenu||Main.dedServ||Main.myPlayer>=Main.maxPlayers){orig(game);return;}
        if(!Active){
            Fracture(Main.spriteBatch,Main.LocalPlayer);
            HarbourWorld.Backdrop(Main.spriteBatch,Main.LocalPlayer);
        }
        else{
            // tML enters this hook with the background batch open. Restore
            // exactly that state before engine walls, solids, NPCs and players.
            var b=Main.spriteBatch;b.End();
            Paint(b,Main.Transform);
            b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,Main.DefaultSamplerState,DepthStencilState.None,Main.Rasterizer,null,Main.Transform);
        }
        orig(game);
    }
    internal static void Paint(SpriteBatch b,Matrix view){
        Collect();
        if(Reflection.Here){Cutaway(b,view);return;}
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone,null,view);
        Scene(b,false);
        b.End();
        if(lights>0&&Prepare(b.GraphicsDevice,view)){
            b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone,lens,view);
            Scene(b,true);b.End();
        }
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone,null,view);
        Foreground(b);
        b.End();
    }

    static void Horizon(SpriteBatch b,int region,bool old,float opacity){
        if(opacity<=0)return;
        var atlas=Ink.Art(region==0?"Othersea/Harbour":"Othersea/Tides");
        var src=region==0?new Rectangle(1,old?629:1,1252,622):
            new Rectangle(old?838:1,region==1?2:473,833,465);
        float scale=Max(W/src.Width,H/src.Height)*1.095f;
        int sw=(int)Ceiling(scale*src.Width),sh=(int)Ceiling(scale*src.Height);
        float x=.5f+.46f*Sin((Main.screenPosition.X+W*.5f)*.00039f);
        float y=.48f+.39f*Sin((Main.screenPosition.Y+H*.5f)*.00068f);
        var dest=new Rectangle((int)((W-sw)*x),(int)((H-sh)*y),sw,sh);
        var tone=old?new Color(255,242,218):new Color(134,156,189);
        b.Draw(atlas,dest,src,tone*opacity);
    }
    static float Smooth(float t)=>MathHelper.SmoothStep(0,1,Math.Clamp(t,0,1));
    static void Scene(SpriteBatch b,bool old){
        var cam=Main.screenPosition;
        float y=(cam.Y+H*.5f)/16;
        float sky=Smooth((540-y)/120),deep=Smooth((y-855)/135);
        if(sky<1&&deep<1)Horizon(b,0,old,1);
        Horizon(b,1,old,deep);
        Horizon(b,2,old,sky);
        if(!old&&Whole)Horizon(b,y<480?2:y>920?1:0,true,.42f);
        float time=Clock;
        Crypts(b,old);
        // Wind and schools of plankton pass at different parallax depths.
        for(int k=0;k<78;k++){
            float a=k*3.341f, f=.12f+.11f*(k%5);
            float x=Wrap(k*217.09f-cam.X*f+time*(3+k%5),W+130)-65;
            float h=Wrap(k*k*11.3f-cam.Y*f+6*Sin(time*.88f+a)-time*(2+k%3),H+64)-32;
            var at=new Vector2(x,h);
            float strength=.31f+.27f*Sin(a+time*1.2f);
            var c=old?Gold:Hue(y>920?1:y<480?2:0);
            if(k%9==0)Ink.Haze(b,at,c,strength*.38f,11);
            Ink.Line(b,at,at+new Vector2(k%3+1,-.5f),k%3==2?2:1,Ink.Add(c,strength));
        }
        for(int j=0;j<Islets.Length;j++){
            var f=Bottle(j)+new Vector2(j%2==0?80:-80,17);
            Garden(b,f-cam,f.Y<480*16?2:f.Y>920*16?1:0,.33f+j%3*.073f,j%2==0?1:-1,old);
        }
        for(int i=0;i<Ports.Length;i++){
            var a=Ports[i];var v=a.Floor-cam;
            if(!InFrame(v,1110))continue;
            var tint=Hue(a.Region);
            if(InFrame(v,410)){
                // A row of maritime buildings behind the main doorway.
                int form=a.Kind switch {Inquiry.Letter=>0,Inquiry.Chimes or Inquiry.Dawn=>1,
                    Inquiry.Rescue=>i%2==1?0:2,_=>2};
                if(i==End||a.Kind==Inquiry.Siege){
                    Landmark(b,v+new Vector2(-114,3),i==0?0:1,old,.32f,.68f,true);
                    if(i!=0)Landmark(b,v+new Vector2(119,3),2,old,.36f,.67f,false);
                }
                Landmark(b,v,form,old,i==End?.77f:form==2?.645f:form==1?.575f:.56f,1,i%3==1);
                if(a.Kind!=Inquiry.Siege){
                    Garden(b,v-new Vector2(149*a.Side,0),a.Region,i==End?.32f:.39f+(i+2)%4*.044f,-a.Side,old);
                    Hamlet(b,v+new Vector2(144*a.Side,1),a.Region,old?.327f:.27f,a.Side,old);
                }
                if(old||IsLit(i)){
                    Ink.Haze(b,v-new Vector2(0,60),Gold,.46f,93);
                    for(int q=-1;q<=1;q++){
                        var top=v+new Vector2(51*q,-100-18*Sin(time*.93f+i+q*4));
                        Ink.Haze(b,top,Gold,.30f,24);
                        Icon(b,"Lamp",top,.42f);
                    }
                }
                if(i==0||a.Kind==Inquiry.Siege||a.Kind==Inquiry.Rescue)MooringLine(b,v,a.Side,old);
            }
            var deck=v+new Vector2(a.Side*288,0);
            if(InFrame(deck,210)){
                if(old)b.Draw(Ink.Art("Othersea/Arch"),deck-new Vector2(0,22),null,Color.White,
                    0,new Vector2(96,0),1,SpriteEffects.None,0);
                else{
                    for(int k=-5;k<=5;k++){
                        var p=deck+new Vector2(16*k,3+4*Sin(k+time*2));
                        Ink.Line(b,p,p+new Vector2(3,0),2,Ink.Add(tint,.67f));
                    }
                }
            }
            for(int j=0;j<3;j++){
                Vector2 pos=a.Find(j)+new Vector2(0,24)-cam;
                if(!InFrame(pos,200))continue;
                if(j==0&&(i%2==1||i==0))Landmark(b,pos+new Vector2(a.Side*57,0),i%3,old,.31f,.81f,a.Side<0);
                else if(j==1&&i%2==0)MooringLine(b,pos,-1,old);
                else Garden(b,pos+new Vector2(a.Side*45,0),a.Region,j==2?.48f:.34f,a.Side,old);
            }
        }
    }
    static float Wrap(float t,float length)=>t-Floor(t/length)*length;
    static void Landmark(SpriteBatch b,Vector2 foot,int k,bool old,float scale,float light,bool flip){
        Rectangle tex=k switch {
            0=>new Rectangle(68,old?578:82,369,old?419:416),
            1=>new Rectangle(498,old?519:56,546,old?478:442),
            _=>new Rectangle(1108,old?509:5,365,old?488:493)
        };
        Color c=old?Color.White:new Color(170,195,227);
        b.Draw(Ink.Art("Othersea/Landmarks"),foot,tex,c*light,0,new Vector2(tex.Width*.5f,tex.Height-3),
            scale,flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    static void MooringLine(SpriteBatch b,Vector2 v,int sign,bool old){
        var hue=old?new Color(135,67,43):new Color(25,38,63);
        Vector2 p=v+new Vector2(sign*108,-104),q=v+new Vector2(-sign*106,old?-92:-26);
        foreach(var a in new[]{p,q}){
            Ink.Line(b,a,new Vector2(a.X,v.Y),5,hue);
            Ink.Line(b,a-new Vector2(5,0),a+new Vector2(6,0),4,old?Gold:new Color(71,98,139));
        }
        Vector2 last=p;
        for(int i=1;i<=18;i++){
            float f=i/18f;
            Vector2 current=Vector2.Lerp(p,q,f)+new Vector2(0,Sin(f*3.14159f)*(old?29:36));
            Ink.Line(b,last,current,1.6f,hue);
            if(old&&i%3==1){
                Ink.Haze(b,current+new Vector2(0,6),Gold,.43f,17);
                Icon(b,"Lamp",current+new Vector2(0,8),.28f);
            }
            last=current;
        }
    }
    static void Icon(SpriteBatch b,string key,Vector2 pos,float scale,float angle=0,float alpha=1){
        var tex=Ink.Art("Othersea/"+key);
        b.Draw(tex,pos,null,Color.White*alpha,angle,tex.Size()*.5f,scale,SpriteEffects.None,0);
    }
    static void Foreground(SpriteBatch b){
        Vector2 cam=Main.screenPosition;
        float t=Clock;
        for(int i=0;i<lights;i++){
            Vector2 v=new(lamps[i].X,lamps[i].Y);
            float radius=lamps[i].Z;
            if(failed)Ink.Haze(b,v,Gold,.32f,radius*1.2f);
            for(int k=0;k<26;k++){
                float angle=k*2.39996f+t*.14f;
                Vector2 pos=v+angle.ToRotationVector2()*(radius+5*Sin(4*angle+t)+3*Cos(angle*9-t));
                float sparkle=.42f+.4f*Sin(k*14.31f+t*2);
                Ink.Haze(b,pos,Gold,sparkle*.25f,12);
                Ink.Line(b,pos,pos+(angle+1.5f).ToRotationVector2()*3,1.5f,Ink.Add(Gold,sparkle));
            }
        }
        for(int i=0;i<Ports.Length;i++){
            var a=Ports[i];Vector2 v=a.At-cam;
            if(!InFrame(v,1100))continue;
            if(InFrame(v)){
                var col=IsLit(i)?Gold:Hue(a.Region);
                Ink.Haze(b,v,col,.7f,64);
                Icon(b,IsLit(i)?"Lamp":a.Kind switch {
                    Inquiry.Chimes=>"Bell",Inquiry.Letter=>"Letter",Inquiry.Siege=>"Medal",_=>"Echo"
                },v+new Vector2(0,-5+3*Sin(t*2+i)),1.02f);
                Ink.Cross(b,v-new Vector2(0,48+Sin(3*t)*4),col,8,.85f,t*.3f);
            }
            if(IsLit(i))continue;
            if(a.Kind==Inquiry.Rescue&&Score(i)>0&&Nearest(Main.LocalPlayer.Center,1160)==i){
                var hero=Main.LocalPlayer;
                for(int q=0;q<Score(i);q++){
                    var follow=hero.Center-cam+new Vector2(-(48+q*27)*hero.direction,Sin(t*3+q*2)*6-15-q*18)-hero.velocity*(q+2);
                    Ink.Haze(b,follow,Hue(a.Region),.4f,32);
                    Icon(b,"Echo",follow,.58f,.04f*Sin(t*3),.87f);
                }
            }
            for(int j=0;j<3;j++){
                if(a.Kind!=Inquiry.Chimes&&NextPart(i)!=j)continue;
                var point=a.Find(j);var pt=point-cam;
                if(!InFrame(pt))continue;
                bool expected=NextPart(i)==j;
                var col=expected?Gold:Hue(a.Region);
                float pulse=.5f+.5f*Cos(t*3+i);
                Ink.Haze(b,pt,col,expected?.31f+pulse*.32f:.15f,49);
                for(int n=0;n<6;n++){
                    float f=Wrap(n*.617f+t*.49f,1);
                    var pos=pt+new Vector2(13*Sin(21*n+3*t),15-f*53);
                    Ink.Line(b,pos,pos+new Vector2(1,2),2,Ink.Add(col,Sin(f*MathF.PI)));
                }
                if(Bright(point))
                    Icon(b,a.Kind==Inquiry.Rescue?"Echo":a.Kind==Inquiry.Letter?"Letter":"Bell",
                        pt+new Vector2(0,3*Sin(t*2)),.87f,.065f*Sin(t*4),expected?1:.55f);
            }
        }
        for(int j=0;j<Islets.Length;j++){
            if((Shells&(1UL<<j))!=0)continue;
            var p=Bottle(j);var v=p-cam;if(!InFrame(v,80))continue;
            var c=Hue(p.Y<480*16?2:p.Y>920*16?1:0);
            Ink.Cross(b,v,c,12,.61f,t*.88f);
            Ink.Haze(b,v,c,.58f,45);
            if(Bright(p))Icon(b,"Bottle",v,.94f);
        }
        Needle(b);
        foreach(var post in Posts)if(post!=default&&InFrame(post-cam))Beacon(b,post-cam);
        foreach(var p in Main.ActivePlayers){
            if(!InFrame(p.Center-cam)||!Shining(p))continue;
            Vector2 pos=Flame(p)-cam;
            Ink.Haze(b,pos,Gold,.8f,47);
            Icon(b,"Lamp",pos,.67f,.05f*Sin(t*4)-Math.Clamp(p.velocity.X*.019f,-.26f,.26f));
        }
    }
    static void Beacon(SpriteBatch b,Vector2 v){
        Ink.Line(b,v,v+new Vector2(0,43),4,new Color(97,52,54));
        Ink.Haze(b,v,Gold,.84f,80);
        Icon(b,"Lamp",v,1);
    }
}
