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
            (found?"   "+DirectionText(d)+"  "+(int)(d.Length()/16)+L(" 格"," tiles"):"");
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
    static string GuideTitle=>L("灯下图鉴","Field guide")+"  "+Main.LocalPlayer.GetModPlayer<FieldNotes>().Count+"/"+Book.Length;
    static string AnimalName(int i)=>Lang.GetNPCNameValue(Id((Species)i));
    internal static void Discover(int i){
        animal=i;
        if(Main.LocalPlayer.GetModPlayer<FieldNotes>().Count==Book.Length){
            toast=GuideTitle+L("　·　故乡与群岛的生物都已照见","   ·   All mainland and island wildlife observed");
            remaining=200;return;
        }
        if(remaining>0)return;
        toast=L("灯下初见　·　","First sighting   ·   ")+AnimalName(i)+"      "+GuideTitle;
        remaining=138;
    }
    static void Guide(SpriteBatch b,float w,float h,Player p){
        p.mouseInterface=true;
        var notes=p.GetModPlayer<FieldNotes>();
        float s=Math.Min(1.17f,Math.Min((w-28)/776,(h-28)/480));
        Vector2 origin=new((w-776*s)*.5f,(h-480*s)*.5f);
        Rectangle Box(int x,int y,int width,int height)=>new((int)(origin.X+x*s),(int)(origin.Y+y*s),(int)(s*width),(int)(s*height));
        void Say(string t,int x,int y,float size,Color col,int width)=>Text(b,t,origin.X+x*s,origin.Y+y*s,size*s,col,s*width);
        bool Click(int x,int y,int width,int height,string label,bool active=false){
            var rect=Box(x,y,width,height);
            bool hover=rect.Contains(Main.mouseX,Main.mouseY);
            Panel(b,rect,hover?new Color(53,92,105):active?new Color(40,68,77):new Color(19,42,60));
            Say(label,x+width/2,y+height-18,.82f,active?Gold:Foam,width-10);
            return hover&&Main.mouseLeft&&Main.mouseLeftRelease;
        }
        void Portrait(int i,int x,int y,bool big){
            var kind=(Species)i;
            bool ray=kind==Species.Skate;
            var tex=Ink.Art("Othersea/"+(ray?"Ray":Book[i].Key));
            int height=tex.Height/Main.npcFrameCount[Id(kind)];
            int frame=(int)(Main.GameUpdateCount/9+i)%(ray?6:4);
            if(big&&!ray&&notes.Knows(i))frame=(int)(Main.GameUpdateCount/8)%12;
            float dy=Airborne(kind)?0:kind==Species.Hart?9:12;
            b.Draw(tex,origin+new Vector2(x,y)*s,new Rectangle(0,frame*height,tex.Width,height),
                notes.Knows(i)?Color.White:new Color(6,17,34),0,new Vector2(tex.Width*.5f,height*.5f+dy),
                (big?1.88f:.95f)*s,SpriteEffects.None,0);
        }
        Panel(b,Box(0,0,776,480),InkBlue);
        Say(GuideTitle,133,32,1.1f,Gold,220);
        int pages=(Book.Length+8)/9;
        if(Click(255,14,61,36,"<"))animal=(animal/9+pages-1)%pages*9;
        if(Click(447,14,61,36,">"))animal=(animal/9+1)%pages*9;
        Say($"{animal/9+1} / {pages}",382,32,.93f,Foam,112);
        if(Click(521,14,130,36,L("返回","Back"))){field=false;return;}
        if(Click(659,14,94,36,L("合上","Close"))){Toggle();return;}
        int start=animal/9*9;
        for(int i=start;i<Math.Min(start+9,Book.Length);i++){
            int x=22+i%3*126,y=70+i%9/3*115;
            if(Click(x,y,118,107,notes.Knows(i)?AnimalName(i):Habitat(Book[i].Habitat),i==animal))animal=i;
            Portrait(i,x+59,y+42,false);
        }
        Panel(b,Box(412,70,340,337),new Color(15,33,52));
        Portrait(animal,582,149,true);
        int site=Book[animal].Habitat;
        bool known=notes.Knows(animal);
        Say(known?AnimalName(animal):L("尚未照见","Unseen"),582,235,1.06f,Gold,312);
        Say(L("常见于","Habitat   ·   ")+Habitat(site),582,266,.88f,Sea,310);
        string clue=known?Language.GetTextValue("Mods.Aftertides."+(animal==(int)Species.Skate?"OtherseaRay":"FieldNotes."+Book[animal].Key)):
            L("沿生境边缘寻找这道身影。让它进入灯光，在近处看清它就能留下记录。","Explore the edge of this habitat. Bring the creature into the light and get close enough to see it clearly.");
        string line="";
        int yLine=304;
        foreach(string word in Zh?System.Linq.Enumerable.Select(clue,c=>c.ToString()):clue.Split(' ')){
            string next=line.Length==0||Zh?line+word:line+" "+word;
            if(FontAssets.MouseText.Value.MeasureString(next).X*.82f>306){
                Say(line,582,yLine,.82f,Foam,308);
                yLine+=23;line=word;
            }else line=next;
        }
        Say(line,582,yLine,.82f,Foam,308);
        Say(L("照见即可记录，无需击败。","Observe in light. No kill needed."),207,443,.86f,Foam,360);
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
            if(Click(412,425,340,36,Route==track?L("取消追踪","Clear route"):L("追踪生境","Track habitat"),true)){
                Route=Route==track?-1:track;Toggle();
            }
        }else Say(site>0?L("在现实大陆的地志中追踪生境","Track habitats on the mainland"):
            L("在海岸右键使用提灯前往群岛","Right-click the lantern at the coast"),582,443,.82f,Sea,329);
    }
}
