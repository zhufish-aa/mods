using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Opt-in isolated FNA bench. Does not patch the player's world or save files,
    // inject music IDs, start an audio engine, or manufacture a "now playing" state.
    void PhonographProbe()
    {
        Check(font!=null&&device!=null,"phonograph needs hidden FNA and the game's font");
        var ui=typeof(TideHud);
        var player=typeof(Songbook);
        var v=ModContent.GetInstance<Voyage>();
        var mod=v.Mod;
        var save=new TagCompound(); v.SaveWorldData(save);
        bool zh=(bool)book.GetProperty("Zh",LocalStatic).GetValue(null);
        string prefix=zh?"Sleeve_zh_":"Sleeve_en_";
        var data=(Array)book.GetField("Data",LocalStatic).GetValue(null);
        string Info(int i,string part){
            var row=data.GetValue(i);
            return (string)row.GetType().GetProperty(part).GetValue(row);
        }
        string KeyAt(int i,int j)=>(string)Call(player,"Key",i,j);
        int Count(int i)=>(int)Call(player,"Movements",i);
        string[] finale={"LastTide","LastTide_2","LastTide_3","LastTide_4","LastTide_Ice"};
        string[] title=zh?new[]{"走针之序","碎镜狂想","最后十二秒","复潮 · 旧终曲","雪星回信"}:
            new[]{"Ink Waltz","Shattered Glass","The Twelfth Chime","The Waters Return","Snowfall"};
        int checkedScores=0,wraps=0;
        float widestTitle=0,smallestScale=1;
        var tips=new HashSet<string>();
        var distinct=new HashSet<string>();
        var tracks=new HashSet<string>();
        var ids=new HashSet<int>();
        for(int i=0;i<20;i++)
        {
            int n=Count(i);
            Check(n==(i<10?2:i<19?3:5),"movement count "+i);
            for(int j=0;j<n;j++)
            {
                string key=KeyAt(i,j);
                string expected=i==19?finale[j]:Info(i,"Key")+(j>0?"_"+(j+1):"");
                Check(key=="Music/"+expected&&distinct.Add(key),"key alias "+key);
                Check(mod.FileExists(key+".ogg"),"missing Ogg in tmod: "+key);
                var bytes=mod.GetFileBytes(key+".ogg");
                Check(bytes.Length>4096&&bytes.AsSpan(0,4).SequenceEqual("OggS"u8)&&
                    bytes.AsSpan(29,6).SequenceEqual("vorbis"u8),"Ogg/Vorbis stream "+key);
                string digest=Convert.ToHexString(SHA256.HashData(bytes));
                Check(tracks.Add(digest),"duplicate Ogg "+key);
                int slot=MusicLoader.GetMusicSlot(mod,key);
                if(slot>0)Check(ids.Add(slot),"slot alias "+key);
                string name=(string)Call(player,"Title",i,j);
                string note=(string)Call(player,"Sleeve",i,j);
                if(i<19||j==3)
                {
                    // Match the real Ogg comment, not a duplicate nickname table.
                    string tag=System.Text.Encoding.UTF8.GetString(bytes,0,Math.Min(bytes.Length,2048));
                    string mark=i==19&&zh?"复潮":name;
                    Check(tag.Contains(Info(i,"Song")+" · "+mark),"wrong movement "+key+" -> "+name);
                }
                if(i==19)Check(name==title[j],"wrong finale title "+name);
                Check(tips.Add(note.Split('\n').Last())&&note.Contains(name)&&note.Contains(Info(i,"Song")),"missing or reused sleeve "+name);
                float width=font.MeasureString((zh?"停播":"STOP")+"  /  "+name).X*.79f;
                float label=font.MeasureString(Info(i,"Song")).X;
                widestTitle=Math.Max(width,widestTitle);
                smallestScale=Math.Min(smallestScale,Math.Min(.65f,226/label));
                Check(width<=239&&226/label>=.55f,"title clipping "+name+" "+width+"/"+label);
                string tipText=(zh?"切换播放：":"Play next: ")+note;
                foreach(int limit in new[]{260,576,630}){
                    string lines=(string)Call(ui,"WrapNote",tipText,limit,zh);
                    string Collapse(string s)=>new string(s.Where(c=>!char.IsWhiteSpace(c)).ToArray());
                    Check(Collapse(tipText)==Collapse(lines),"truncated sleeve "+key);
                    foreach(var row in lines.Split('\n'))Check(font.MeasureString(row.Trim()).X<=limit,"sleeve overflow "+key+" "+limit);
                    wraps++;
                }
                checkedScores++;
                if(i==19)Write($"PHONO {j+1}/5 {key} | {name} text {width:0.0} px | {digest}");
            }
        }
        Write($"PHONO {checkedScores} sleeves, {wraps} native width checks, widest control {widestTitle:0.0}, smallest label scale {smallestScale:0.00}.");
        Check(tracks.Count==52&&ids.Count is 0 or 52,"partial album or partial client slots");
        Write($"PHONO real tmod {tracks.Count} distinct scores; client slots = {ids.Count} (dedicated tML skips music autoload; no mixer claim).");
        object Get(string name)=>ui.GetField(name,LocalStatic).GetValue(null);
        void Set(string name,object x)=>ui.GetField(name,LocalStatic).SetValue(null,x);
        var states=new[]{"open","closing","held","selected","chapter","tracking","habitat","passage","worldChart","outfitting",
            "fromBoss","school","tempest","readPart","choseSchool","ashore","beforeShore","beforeMap","notebook","viewingGrove",
            "unread","lastRead","shorePin","posted","tourStarted","tryChapter","phrase","z","ox","oy"}.ToDictionary(k=>k,Get);
        var anchor=typeof(Crossing).GetField("AnchorNotice",LocalStatic);
        var oldAnchor=anchor.GetValue(null);
        var trace=typeof(Landfall).GetField("Tracked",LocalStatic);
        var oldTrace=trace.GetValue(null);
        bool menu=T.gameMenu,down=T.mouseLeft,capture=actor.mouseInterface,server=T.dedServ;
        int prev=T.myPlayer,w=T.screenWidth,h=T.screenHeight,x0=T.mouseX,y0=T.mouseY;
        int draws=0,taps=0,presses=0;
        void Draw(int x=15,int y=12,bool pressed=false,string photo=null)
        {
            T.mouseX=(int)Get("ox")+(int)(x*(float)Get("z"));
            T.mouseY=(int)Get("oy")+(int)(y*(float)Get("z"));
            T.mouseLeft=pressed;
            device.SetRenderTarget(target);device.Clear(new Color(18,32,49));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            try{
                Call(ui,"DrawHud");draws++;
            }finally{
                if(photo==null){batch.End();device.SetRenderTarget(null);}else Save(prefix+photo);
            }
        }
        void Tap(int x,int y){
            Draw(x,y);Draw(x,y,true);taps++;
        }
        void Use(){
            Set("open",false);
            try{
                T.dedServ=false;
                Check(actor.inventory[0].ModItem is TideAtlas&&actor.inventory[0].ModItem.UseItem(actor)==true,"actual atlas use");
            }finally{T.dedServ=server;}
            Check((bool)Get("open"),"atlas open");Draw();
        }
        void Navigate(int i){
            Tap(325+i/5*142,43);Tap(110+i%5*170,136);Draw();
            Check((int)Get("selected")==i&&!(bool)Get("passage")&&(int)Get("notebook")<0,"index "+i);
        }
        void At(int i,int m){
            Check((int)Get("selected")==i&&(int)Get("phrase")==m,"movement "+i+"/"+m+" was "+Get("phrase"));
        }
        void Turn(int i,int m){
            Tap(329,531);At(i,m);
            Draw(329,531,true);At(i,m);
            Draw(122,531,true);At(i,m);
            presses++;
        }
        void History(int n)=>v.LoadWorldData(new TagCompound{
            ["charted"]=Enumerable.Range(0,n).Select(i=>Info(i,"Key")).ToList()});
        try
        {
            T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;T.gameMenu=false;
            trace.SetValue(null,-1);anchor.SetValue(null,0);
            Set("tracking",false);Call(ui,"ResetHandbook");Call(ui,"ForgetPassage");
            History(19);Use();Navigate(19);
            Draw(photo:"locked");Turn(19,0);Tap(122,531);
            Check(!Voyage.Cleared(19)&&!(bool)Call(player,"Playing",19),"locked album must not play");
            History(20);Use();
            for(int i=0;i<20;i++){
                Navigate(i);At(i,0);
                for(int j=0;j<Count(i);j++)
                {
                    if(i==19)Draw(122,531,false,"cut_"+(j+1));
                    else if(i is 0 or 4 or 9 or 12 or 14 or 16 or 18&&j==0)Draw(122,531,false,"album_"+(i+1));
                    Turn(i,(j+1)%Count(i));
                }
                At(i,0);
            }
            T.screenWidth=800;T.screenHeight=600;Draw();
            Navigate(16);Draw(329,531,false,"small_17");Navigate(9);Draw(329,531,false,"small_10");Navigate(19);
            foreach(int j in new[]{1,2,3,4})
            {
                Turn(19,j);
                if(j==3||j==4)Draw(329,531,false,"small_"+(j+1));
                Tap(122,531);At(19,j);
                Check(!(bool)Call(player,"Playing",19),"dedicated server does not play");
            }
            Tap(621,143);Draw();At(18,0);
            Tap(791,143);Draw();At(19,0);
            Check((bool)Get("open")&&!((bool)Ask("Busy"))&&!(bool)GetPass("Running")&&Voyage.Progress==20,
                "turning pages cannot call an encounter or advance a world");
            Write($"PHONO {prefix}PASS: TideAtlas.UseItem, {draws} FNA draws, {taps} taps, {presses} hold+drag tests; lock, 52 turns, wrap, prior page and 800x600.");
        }
        finally
        {
            v.LoadWorldData(save);foreach(var pair in states)Set(pair.Key,pair.Value);
            anchor.SetValue(null,oldAnchor);trace.SetValue(null,oldTrace);
            T.dedServ=server;T.gameMenu=menu;T.myPlayer=prev;T.screenWidth=w;T.screenHeight=h;
            T.mouseX=x0;T.mouseY=y0;T.mouseLeft=down;actor.mouseInterface=capture;
        }
    }
}
