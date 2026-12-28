using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static Aftertides.Atlas;
using static Aftertides.Othersea;
using static Aftertides.Wildlife;

namespace Aftertides;

// Personal observations are cosmetic. In multiplayer each viewer needs
// their own line of sight, but anyone's lantern or beacon can supply light.
public sealed class FieldNotes : ModPlayer
{
    int seen;
    int nextReading;
    internal string Hint {get; private set;}="";
    static Vector2 Destination(Species kind,Vector2 at,out int habitat){
        habitat=0;
        if(kind==Species.Marten){
            habitat=Reflection.Nearest(at,true);
            return habitat>0?Reflection.Centre(habitat):default;
        }
        if(kind==Species.Koi){
            int j=NearBottle(at,float.MaxValue);
            return j>=0?Bottle(j):default;
        }
        // Restrict prospecting to the loaded neighbourhood and to ore on
        // the current face. A mined block must stop attracting the mole.
        int stone=ModContent.TileType<MirrorStone>();
        Point c=at.ToTileCoordinates();
        float best=36*36*16*16;
        Vector2 goal=default;
        for(int x=c.X-36;x<=c.X+36;x++)for(int y=c.Y-36;y<=c.Y+36;y++){
            if(!WorldGen.InWorld(x,y,5))continue;
            Tile t=Main.tile[x,y];
            if(!t.HasUnactuatedTile||t.TileType!=stone||!Strata.IsOre(t,TwoShores.Living(x,y)))continue;
            Vector2 v=new(x*16+8,y*16+8);
            float d=Vector2.DistanceSquared(v,at);
            if(d<best){best=d;goal=v;}
        }
        return goal;
    }
    void Read(NPC guide,Species kind){
        Vector2 goal=Destination(kind,guide.Center,out int habitat);
        bool found=goal!=default;
        string target=kind switch{
            Species.Mole=>found?L("矿脉","Ore"):L("附近没有矿脉","No ore nearby"),
            Species.Marten=>found?L("尚未复苏的","Dormant ")+Reflection.Land(habitat):L("故乡已经复苏","All habitats restored"),
            _=>found?L("漂流瓶","Bottle"):L("漂流瓶已集齐","All bottles found")
        };
        Vector2 d=goal-Player.Center;
        Hint=Lang.GetNPCNameValue(guide.type)+"   ·   "+target+
            (found?"   "+DirectionText(d):"");
    }
    internal int Count=>System.Numerics.BitOperations.PopCount((uint)seen);
    internal bool Knows(int i)=>(seen&(1<<i))!=0;
    public override void SaveData(TagCompound tag){
        if(seen!=0)tag["wildlife.v1"]=seen;
    }
    public override void LoadData(TagCompound tag)=>seen=tag.GetInt("wildlife.v1")&((1<<Book.Length)-1);
    public override void PostUpdate(){
        if(!Active||Main.dedServ||Player.whoAmI!=Main.myPlayer||Player.dead||Player.ghost||
            !Player.active){Hint="";nextReading=0;return;}
        NPC guide=null;
        float best=300*300;
        bool sample=nextReading--<=0;
        if(sample){Hint="";nextReading=29;}
        foreach(var npc in Main.ActiveNPCs){
            int i=npc.ModNPC switch{Forager f=>(int)f.Kind,DuskRay=>(int)Species.Skate,_=>-1};
            if(i<0||npc.life<=0)continue;
            bool scout=Scout((Species)i);
            if(Knows(i)&&!scout)continue;
            float distance=Vector2.DistanceSquared(Player.Center,npc.Center);
            if(distance>480*480||!Bright(npc.Center)||!Collision.CanHitLine(Player.Center,1,1,npc.Center,1,1))continue;
            if(scout&&distance<best){guide=npc;best=distance;}
            if(Knows(i))continue;
            seen|=1<<i;
            OtherseaUI.Discover(i);
        }
        if(guide==null){Hint="";nextReading=0;}
        else if(sample)Read(guide,((Forager)guide.ModNPC).Kind);
    }
}

internal static partial class OtherseaUI
{
    static bool field;
    static int animal;
    static string GuideTitle=>L("图鉴","Guide")+"  "+Main.LocalPlayer.GetModPlayer<FieldNotes>().Count+"/"+Book.Length;
    static string AnimalName(int i)=>Lang.GetNPCNameValue(Id((Species)i));
    internal static void Discover(int i){
        animal=i;
        if(Main.LocalPlayer.GetModPlayer<FieldNotes>().Count==Book.Length){
            toast=GuideTitle;
            remaining=200;return;
        }
        if(remaining>0)return;
        toast=AnimalName(i)+"    "+GuideTitle;
        remaining=138;
    }
    static void Guide(SpriteBatch b,float w,float h,Player p){
        var notes=p.GetModPlayer<FieldNotes>();
        var page=new Page(b,w,h);
        if(page.Header(GuideTitle,"Othersea/Letter",true))return;
        int pages=(Book.Length+8)/9;
        if(page.Button(368,21,52,36,"<"))animal=(animal/9+pages-1)%pages*9;
        if(page.Button(504,21,52,36,">"))animal=(animal/9+1)%pages*9;
        page.Label($"{animal/9+1} / {pages}",462,40,Gold,.86f,76,.5f);
        void Portrait(int i,int x,int y,bool big){
            var kind=(Species)i;
            bool ray=kind==Species.Skate,known=notes.Knows(i);
            var tex=Ink.Art("Othersea/"+(ray?"Ray":Book[i].Key));
            int height=tex.Height/Main.npcFrameCount[Id(kind)];
            int frame=Glass.Quiet?0:((int)(Main.GameUpdateCount/(big?8u:9u))+(big?0:i))%(ray?6:known&&big?12:4);
            float size=Math.Min((big?222f:114f)/tex.Width,(big?178f:94f)/height);
            var pos=page.At(x,y);
            var src=new Rectangle(0,frame*height,tex.Width,height);
            var centre=new Vector2(tex.Width*.5f,height*.5f);
            if(big&&!Airborne(kind)){
                int habitat=Math.Max(1,Book[i].Habitat);
                // Use the same foot line and ground tile as the walking sprite.
                centre.Y=height-6;
                pos=page.At(x,259);
                b.Draw(Ink.Art("Othersea/Earth"),page.Rect(492,257,382,34),
                    new Rectangle(known?257:1,(habitat-1)*192+128,190,16),new Color(193,211,223));
                var plants=Ink.Art("Othersea/Understory");
                for(int side=0;side<2;side++){
                    var leaf=new Rectangle(((i+side*3)%6)*64,((habitat-1)*2+(known?1:0))*80,64,80);
                    b.Draw(plants,page.At(side==0?540:827,260),leaf,Color.White,0,new Vector2(32,76),page.Scale,SpriteEffects.None,0);
                }
                b.Draw(Ink.Art("FX/Halo"),page.Rect(581,242,204,32),Color.Black*.86f);
            }
            b.Draw(tex,pos+new Vector2(0,3*page.Scale),src,Color.Black*.52f,0,centre,size*page.Scale,SpriteEffects.None,0);
            b.Draw(tex,pos,src,known?Color.White:new Color(10,21,40),0,centre,size*page.Scale,SpriteEffects.None,0);
        }
        int start=animal/9*9;
        for(int i=start;i<Math.Min(start+9,Book.Length);i++){
            int x=29+i%3*150,y=76+i%9/3*162;
            bool over=page.Over(x,y,140,152);
            if(over&&Pressed)animal=i;
            bool selected=animal==i,seen=notes.Knows(i);
            page.Tile(selected?TideHud.Plate.Selected:over?TideHud.Plate.Turned:TideHud.Plate.Sheet,x,y,140,152);
            Ink.Haze(b,page.At(x+70,y+59),seen?Foam:Sea,seen?.16f:.47f,68*page.Scale);
            Portrait(i,x+70,y+60,false);
            page.Label(seen?AnimalName(i):Habitat(Book[i].Habitat),x+70,y+126,selected?Gold:seen?Color.White:Muted,.8f,122,.5f);
        }
        int site=Book[animal].Habitat;
        bool known=notes.Knows(animal);
        Scenery(b,page.Rect(492,78,382,213),site,known,known?new Color(177,197,222):new Color(169,191,219));
        Ink.Haze(b,page.At(683,185),Foam,known?.18f:.44f,130*page.Scale);
        Portrait(animal,683,184,true);
        page.Tile(TideHud.Plate.Rim,490,76,386,217);
        page.Label(known?AnimalName(animal):L("未记录","Unseen"),492,326,Gold,1.06f,214);
        page.Label((site>0?L("大陆","Mainland"):L("群岛","Isles"))+" · "+Habitat(site),874,326,Foam,.81f,164,1);
        string clue=known?Language.GetTextValue("Mods.Aftertides."+(animal==(int)Species.Skate?"OtherseaRay":"FieldNotes."+Book[animal].Key)):
            L("在灯光下靠近即可记录。","Approach in lamplight to record.");
        string line="";
        int yLine=374;
        foreach(string word in Zh?System.Linq.Enumerable.Select(clue,c=>c.ToString()):clue.Split(' ')){
            string next=line.Length==0||Zh?line+word:line+" "+word;
            if(FontAssets.MouseText.Value.MeasureString(next).X*.84f>376){
                page.Label(line,494,yLine,Foam,.84f,376);
                yLine+=24;line=word;
            }else line=next;
        }
        page.Label(line,494,yLine,Foam,.84f,376);
        int material=known?Reagent((Species)animal):0;
        if(material!=0&&yLine<=446){
            var reagent=ModContent.GetModItem(material);
            page.Icon("Othersea/Forge/"+reagent.Name,508,476,26);
            page.Label(reagent.DisplayName.Value,532,476,Gold,.85f,202);
            page.Label(L("灯下 50%","In light 50%"),874,476,Foam,.8f,128,1);
        }
        int track=-1;
        if(Reflection.Here&&site>0&&Reflection.Sites[site]!=default)track=site;
        if(!Reflection.Here&&site<=0){
            float nearest=float.MaxValue;
            for(int i=0;i<Ports.Length;i++){
                if(Ports[i].Region!=-site)continue;
                float d=Vector2.DistanceSquared(Ports[i].At,p.Center);
                if(d<nearest){nearest=d;track=i;}
            }
        }
        if(track>=0){
            if(page.Button(490,508,386,44,Route==track?L("取消追踪","Untrack"):L("追踪生境","Track habitat"),true,"Othersea/Sextant")){
                Route=Route==track?-1:track;Toggle();
            }
        }
    }
}
