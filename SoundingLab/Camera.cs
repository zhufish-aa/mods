using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using Terraria;
using Aftertides;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T=Terraria.Main;
namespace SoundingLab;

// Native graphics validation for the current install, without a graphics window or a character save.
public sealed partial class Probe {
    Process encoder;
    byte[] pixels;
    Stream pipe;
    int captured;
    bool film,sweep;
    Vector2 moving;
    const int Count=144;
    const string FFM=@"E:\ffmpeg-master-latest-win64-gpl-shared\bin\ffmpeg.exe";
    void OpenMovie(string stem,int hz=30){
        FinishMovie();
        pixels??=new byte[W*H*4];
        captured=0;
        string file=Path.Combine(Log,stem+".mp4");
        var process=new ProcessStartInfo(FFM,$"-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s:v {W}x{H} -r {hz} -i - -an -c:v libx264 -preset veryfast -threads 4 -crf 16 -pix_fmt yuv420p -movflags +faststart \"{file}\""){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true
        };
        encoder=Process.Start(process);
        pipe=encoder.StandardInput.BaseStream;
    }
    void Frame(){
        target.GetData(pixels);
        pipe.Write(pixels,0,pixels.Length);
        captured++;
    }
    void FinishMovie(){
        if(encoder==null)return;
        pipe.Close();
        if(!encoder.WaitForExit(20000))throw new Exception("Movie encoder did not close");
        if(encoder.ExitCode!=0)throw new Exception("Movie encoder failed: "+encoder.ExitCode);
        encoder.Dispose();encoder=null;
    }
    static readonly Dictionary<(int,int),int> atlas=new(){
        [(0,1)]=92,[(3,1)]=373,[(9,1)]=350,[(12,2)]=408,[(13,2)]=227,[(18,2)]=337,[(19,1)]=99,[(19,3)]=354
    };
    void Plate(int i,int phase,int f,NPC n,Player p){
        if(!film||!atlas.TryGetValue((i,phase),out int start))return;
        int offset=f-start;
        if(offset<0||offset>=Count*2||offset%2!=0)return;
        if(offset==0)OpenMovie($"Rush_{i:00}_{phase}");
        device.SetRenderTarget(target);
        device.Clear(new Color(18,34,57));
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        Vector2 aim=Vector2.Lerp(p.Center,n.Center,.55f)-new Vector2(W,H)*.5f;
        if(offset==0)moving=aim;else moving=Vector2.Lerp(moving,aim,.078f);
        var shift=n.Center-(moving+new Vector2(W,H)*.5f);
        moving+=shift-Vector2.Clamp(shift,new Vector2(-486,-168),new Vector2(486,160));
        T.screenPosition=moving;
        TideWindow.Paint(batch,W,H,moving,i,phase,(phase*1080+f)/60f,1,0);
        n.ModNPC.PreDraw(batch,moving,Color.White);
        Color white=Color.White;
        foreach(var h in T.ActiveProjectiles)if(h.ModProjectile is Echo or CantataNote)h.ModProjectile.PreDraw(ref white);
        batch.End();device.SetRenderTarget(null);
        Frame();
        if(captured==Count){FinishMovie();Write($"Saved {captured} FNA frames of {i}/{phase}.");}
    }
    void DrawCasts(int i,int tick,NPC n){
        if(!sweep)return;
        if(tick==1)OpenMovie($"Cast_{i:00}");
        if(tick%2==0)return;
        device.SetRenderTarget(target);
        device.Clear(new Color(18,34,57));
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        T.screenPosition=actor.Center-new Vector2(376,435);
        TideWindow.Paint(batch,W,H,T.screenPosition,i,1,tick/60f,1,0);
        n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
        Color white=Color.White;
        foreach(var h in T.ActiveProjectiles)if(h.ModProjectile is Spark or Chorus)h.ModProjectile.PreDraw(ref white);
        foreach(var (at,angle,began,gift,critical) in ScoreHook.notes){
            float elapsed=(tick-began)/(float)Afterimage.Duration(gift);
            Afterimage.Paint(batch,at-T.screenPosition,gift,elapsed,angle,critical?1.17f:1,critical?1:.87f);
        }
        if(font!=null){
            var item=actor.inventory[1];
            string key=item.ModItem.Texture["Aftertides/Assets/".Length..];
            var map=maps[key];
            var pt=actor.Center-T.screenPosition;
            var glow=maps["FX/Halo"];
            batch.Draw(glow,pt,null,new Color(185,236,250,0)*.46f,0,glow.Size()*.5f,128f/glow.Width,SpriteEffects.None,0);
            batch.Draw(map,pt,null,Color.White,0,map.Size()*.5f,1f,SpriteEffects.None,0);
            string lang=Terraria.Localization.Language.ActiveCulture.Name;
            string top=lang.StartsWith("zh")?"回 潮 纪     ／     招 式 试 映":"AFTERTIDES   /   STUDIO";
            Utils.DrawBorderString(batch,top,new Vector2(62,46),new Color(255,226,162),1.06f);
            Utils.DrawBorderString(batch,$"{i+1:00}   {item.Name}",new Vector2(61,84),new Color(255,250,223),1.54f);
            ShowDial(n);
        }
        batch.End();device.SetRenderTarget(null);
        Frame();
        if(tick==167){FinishMovie();Write($"Saved {captured} cast frames for {i}.");}
    }
}
