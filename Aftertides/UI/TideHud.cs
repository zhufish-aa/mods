using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.GameInput;
using Microsoft.Xna.Framework.Input;
namespace Aftertides;

public sealed partial class TideHud:ModSystem
{
    static bool open, held, closing;
    static int selected, chapter, announced=-1, timer, surge;
    static float z;
    static int ox,oy;
    static readonly Color Bone=new(255,235,183), Sea=new(119,234,213), Mist=new(160,190,202), White=new(237,247,240), Deep=new(11,24,43);
    static SpriteBatch Batch=>Main.spriteBatch;
    public override void ClearWorld(){open=habitat=tracking=false;announced=-1;flight=identity=-1;timer=0;closing=false;Songbook.Pause();ResetHandbook();}
    internal static void Open()
    {
        if(open)return;
        selected=Atlas.Next();chapter=selected/5;held=true;open=true;closing=false;habitat=false;ReadLetter();
    }
    internal static void Announce(int index){
        announced=index;timer=176;surge=0;open=false;
    }
    internal static void Shift(int index,int phase){
        announced=index;timer=85;surge=phase;
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int i=layers.FindIndex(x=>x.Name=="Vanilla: Mouse Text");
        if(i<0)i=layers.Count;
        layers.Insert(i,new LegacyGameInterfaceLayer("Aftertides: Tide Atlas",DrawHud,InterfaceScaleType.UI));
    }
    public override void UpdateUI(GameTime time)
    {
        if(Main.gameMenu)return;
        RememberLetter();
        if(timer>0&&!Main.gamePaused)timer--;
        if(!open)return;
        Player p=Main.LocalPlayer;
        if(p.dead||!p.active||!p.HasItem(ModContent.ItemType<TideAtlas>())||Main.mapFullscreen){
            open=false;return;
        }
        p.mouseInterface=true;
        if(Main.keyState.IsKeyDown(Keys.Escape)||Main.mouseRight&&Main.mouseRightRelease)Close();
    }
    static void Close(){
        open=false;closing=true;
        SoundEngine.PlaySound(SoundID.MenuClose);
    }
    static Vector2 V(float x,float y)=>new(ox+x*z,oy+y*z);
    static Rectangle R(int x,int y,int w,int h)=>new(ox+(int)(x*z),oy+(int)(y*z),Math.Max(1,(int)Math.Ceiling(w*z)),Math.Max(1,(int)Math.Ceiling(h*z)));
    static void Txt(string str,float x,float y,float scale,Color c,float align=0,float max=3000)
    {
        var font=FontAssets.MouseText.Value;
        float width=font.MeasureString(str).X;
        float s=z*Math.Min(scale,max/Math.Max(1,width));
        Utils.DrawBorderString(Batch,str,V(x,y),c,s,align,0);
    }
    static void Para(string line,int x,int y,int limit,float scale,Color color,int spacing=25)
    {
        string word="",part="";
        foreach(var s in Atlas.Zh?Array.ConvertAll(line.ToCharArray(),c=>c.ToString()):line.Split(' ')){
            word=s+(Atlas.Zh?"":" ");
            if(FontAssets.MouseText.Value.MeasureString(part+word).X*scale>limit&&part.Length>0){
                Txt(part,x,y,scale,color);part="";y+=spacing;
            }
            part+=word;
        }
        if(part.Length>0)Txt(part,x,y,scale,color);
    }
    static bool Over(int x,int y,int w,int h)=>R(x,y,w,h).Contains(Main.mouseX,Main.mouseY);
    static void Stamp(Texture2D tex,float x,float y,float box,float alpha=1f)
    {
        Batch.Draw(tex,V(x,y),null,Color.White*alpha,0,tex.Size()*.5f,z*box/Math.Max(tex.Width,tex.Height),SpriteEffects.None,0f);
    }
    static bool DrawHud()
    {
        if(Main.gameMenu)return true;
        int screenW=Main.screenWidth,screenH=Main.screenHeight;
        if(closing&&!Main.mouseLeft)closing=false;
        if(closing)Main.LocalPlayer.mouseInterface=true;
        if(shorePin>=0&&(Landfall.Tracked>=0||tracking||ShoreBook.Current>=0))shorePin=-1;
        if(!open){
            // A narrow walking caption or a desk puzzle owns the top edge.
            // Preserve the user's waypoint but do not stack two navigators.
            if(SkyRelay.LedgerVisible)return true;
            if(Main.myPlayer<Main.maxPlayers)
            {
                var visit=Main.LocalPlayer.GetModPlayer<HomeGuide>();
                if(visit.Leg>=0||visit.Applause>0)return true;
            }
            if(Crossing.Running)DrawVoyage(screenW,screenH);
            else if(Crossing.AnchorNotice>0&&!Atlas.Busy())DrawInvitation(screenW,screenH);
            else if(timer>0&&announced>=0&&ModContent.GetInstance<Display>().TitleCards)DrawTitle(screenW,screenH);
            else if(Landfall.Tracked>=0&&!Main.mapFullscreen&&!Atlas.Busy())SailingCompass(screenW,screenH);
            else if(tracking&&!Main.mapFullscreen&&!Atlas.Busy())DrawBearing(screenW,screenH);
            else if(shorePin>=0&&!Main.mapFullscreen&&!Atlas.Busy())SideCompass(screenW,screenH);
            return true;
        }
        bool click=Main.mouseLeft && !held;
        held=Main.mouseLeft;
        Main.LocalPlayer.mouseInterface=true;
        z=Math.Min(1.12f,Math.Min((screenW-24f)/906f,(screenH-34f)/578f));
        z=Math.Max(.42f,z);
        ox=(screenW-(int)(906*z))/2;oy=(screenH-(int)(578*z))/2;
        if(click&&!Over(0,0,906,578)){Close();return true;}
        if(notebook>=0&&!ashore&&!passage)Turn(notebook);
        var spec=Atlas.Data[selected];var cargo=Atlas.Rewards[selected];
        var tint=spec.Pearl;
        float time=Main.GlobalTimeWrappedHourly;
        Mount(Plate.Underlay,5,6,906,578,Color.Black*.52f);
        Batch.Draw(Ink.Art("FX/Chart"),R(0,0,906,578),Color.White);
        Batch.Draw(Ink.Art("UI/Binding"),R(-8,-8,922,594),Color.White);
        bool coast=Over(27,18,220,58);
        if(habitat||coast)TabFace(26,18,219,59,habitat,coast);
        Stamp(Ink.Art("Gear/HarmonicShard"),52,46,37);
        Txt(Atlas.L("悬潮礁","DRIFT REEF"),78,19,1.01f,habitat||coast?Sea:Bone,0,156);
        Txt(Atlas.L("航图","CHART")+"   /   "+Voyage.Progress.ToString("00")+"  ·  20",78,49,.72f,Mist);
        if(coast&&click){habitat=!habitat;ashore=outfitting=fromBoss=worldChart=passage=tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);return true;}
        for(int i=0;i<4;i++){
            int x=267+i*142;
            bool hover=Over(x,20,134,55);
            bool here=!habitat&&i==chapter;
            if(here||hover)TabFace(x,20,134,56,here,hover);
            Txt("0"+(i+1),x+67,20,.69f,here?Bone:Mist,.5f);
            Txt(Atlas.Volume(i),x+67,42,.88f,here?White:Mist,.5f,128);
            if(here){
                Patch(Station,440,260,10,10,x+38,27,Color.White);
                Patch(Station,456,260,10,10,x+84,27,Color.White);
            }
            if(hover&&click){PutAway();habitat=false;tempest=false;selected=i*5;chapter=i; SoundEngine.PlaySound(SoundID.MenuTick);return true;}
        }
        bool cross=Over(846,17,42,49);
        Patch(Station,cross?146:104,260,34,34,850,25,Color.White);
        if(cross&&click){Close();return true;}
        Rule(30,87,846);
        if(habitat){DrawReef(click);return true;}
        for(int j=0;j<5;j++){
            int idx=5*chapter+j;var f=Atlas.Data[idx];
            int x=31+j*170;
            bool hover=Over(x,100,164,88), active=idx==selected;
            bool done=Voyage.Cleared(idx), unlocked=Atlas.Gate(idx)=="";
            if(active||hover){
                Mount(active?Plate.Tide:Plate.Tab,x,101,164,87);
                Mount(Plate.Glaze,x,101,164,87,(active?f.Crest:f.Pearl)*(active?.76f:.35f));
            }
            Txt((idx+1).ToString("00"),x+9,105,.68f,active?Bone:Mist);
            Stamp(Ink.Art("Chart/"+f.Key),x+82,132,63,unlocked||active?1:.52f);
            if(!done&&idx is 8 or 13 or 18){
                bool openCut=Atlas.Alternate(idx), teased=Voyage.Cleared(idx-3);
                var route=openCut?Color.White:teased?Bone:Mist*.84f;
                Patch(Station,216,260,20,20,x+131,106,route);
                if(hover)Main.instance.MouseText(Atlas.Course(idx));
            }
            if(done)Patch(Station,192,260,20,20,x+132,106,Color.White);
            Txt(f.Name,x+82,161,.76f,unlocked||active?White:Mist,.5f,151);
            if(hover&&click){ PutAway();selected=idx;tempest=false;SoundEngine.PlaySound(SoundID.MenuTick);return true; }
        }
        Rule(30,200,846);
        if(ashore){DrawFieldGuide(click);return true;}
        if(passage){DrawPassage(click);return true;}
        if(notebook>=0){DrawHandbook(click);return true;}
        Vector2 centre=V(211,363);
        Ink.Haze(Batch,centre,spec.Crest,.45f,170*z);
        Orrery(centre,time);
        var art=Ink.Art("Boss/"+spec.Key);
        int row=(int)(time*12)%(selected==18?20:16);
        Batch.Draw(art,centre,new Rectangle(0,row*art.Width,art.Width,art.Width),Color.White,0,new Vector2(art.Width/2f),z*290/art.Width,SpriteEffects.None,0);
        bool learned=Voyage.Cleared(selected);
        Audition(click,learned,tint);
        if(!RootLink(click))
        {
            string key=Aftertides.Bound;
            bool home=Atlas.OnHomeground(selected,Main.LocalPlayer.Center);
            string cue=home
                ? Atlas.L($"实地共鸣就绪：擦 4 枚音符按 [{key}] 回潮 · 胜出额外 +2 航印 +1 纺轴",$"Landmark Resonance ready: 4 notes for [{key}] Countertide · +2 Seals, +1 Spool")
                : Atlas.L($"擦过 5 枚音符按 [{key}] 清除身边弹幕（实地/子世界仅需 4 枚并赠额外掉落）。",$"Graze 5 notes for [{key}] Countertide (4 notes + bonus loot at landmark/Othersea).");
            Txt(cue,640,546,.69f,home?Bone:Mist,.5f,459);
        }
        else if(passage)return true;
        Rule(389,219,330,true);
        Txt(Atlas.Stage(chapter)+"     /     "+(Voyage.Cleared(selected)?Atlas.L("已记录","CHARTED"):Atlas.L("未记录","UNSEEN")),
            415,218,.73f,Sea);
        if(!learned&&selected is 8 or 13 or 18){
            bool via=Atlas.Alternate(selected);
            Txt(Atlas.SoundingName(selected)+(via?Atlas.L(" · 通航"," · OPEN"):"  ?"),868,217,.77f,via?Sea:Bone,1,210);
            if(Over(650,210,224,31))Main.instance.MouseText(Atlas.Course(selected));
        }
        if(learned){
            bool duet=ReefLedger.InTune(selected);
            string badge=duet?Atlas.L("和鸣","DUET"):Atlas.L("独奏","SOLO");
            string record=Atlas.L($"胜 {ReefLedger.Wins(selected)}    {badge}    最快 {ReefLedger.Clock(selected)}",
                                  $"x{ReefLedger.Wins(selected)}    {badge}    BEST {ReefLedger.Clock(selected)}");
            Txt(record,868,218,.73f,duet?Bone:Mist,1,224);
            if(Over(633,210,236,33))
                Main.instance.MouseText(Atlas.L($"本世界和鸣  {ReefLedger.Adornments}/20 · 胜利前以回潮消去至少一个音符，点亮浮光冠。",
                    $"Duets in this world: {ReefLedger.Adornments}/20. Erase a shot with Countertide and win to light the Diadem."));
        }
        Txt(spec.Name,414,242,1.28f,White,0,450);
        Para(spec.Lore,415,284,449,.80f,Mist,22);
        Txt(Atlas.L("避险要诀","NAVIGATION"),415,333,.74f,Bone,0,113);
        if(JournalButton(click))return true;
        bool designs=Over(701,322,167,35);
        Button(701,322,167,35,Sea,S("职业图纸  >","PATTERNS  >"),true,designs,.65f);
        if(designs&&click){outfitting=passage=fromBoss=true;worldChart=false;readPart=0;SoundEngine.PlaySound(SoundID.MenuTick);return true;}
        Para(spec.Hint,415,360,450,.82f,White,23);
        Rule(414,413,454);
        for(int j=0;j<2;j++){
            int x=417+j*229;
            Stamp(Ink.Art("Gear/"+(j==0?cargo.Key:cargo.RelicKey)),x+19,448,40);
            Txt(j==0?cargo.Name:cargo.Relic,x+44,434,.83f,Bone,0,176);
            if(Over(x,417,224,59)) {
                string txt=j==0?cargo.Tip:cargo.Perk;
                Main.instance.MouseText(txt);
            }
        }
        string reason=Atlas.Gate(selected);
        if(reason==""&&Atlas.Busy())reason=Atlas.L("已有首领在场","A boss is already present");
        CallButtons(click,reason);
        return true;
    }
    static void DrawTitle(int w,int h)
    {
        if(Main.mapFullscreen)return;
        var d=Atlas.Data[announced];
        bool movement=surge>0;
        int age=(movement?85:176)-timer;
        float shown=EaseGlass(age/15f),fade=EaseGlass(timer/38f);
        float a=shown*fade;
        if(a<=0)return;
        z=Math.Clamp(Math.Min(w/1300f,h/720f),.82f,1.13f);
        ox=w/2;
        int top=w>=1540?27:Math.Min(105,Math.Max(79,(int)(h*.126f)));
        oy=top-(Glass.Quiet?0:(int)MathF.Round((1-shown)*9+(1-fade)*4));
        var frame=Ink.Art("UI/Mariner");
        var ink=Color.Lerp(d.Pearl,White,.17f);
        if(movement)
        {
            Patch(frame,0,108,512,68,-256,0,Color.White*a);
            Txt(Atlas.L("第 "+(surge+1)+" 乐章", "MOVEMENT  "+(surge+1)),0,23,1.08f,ink*a,.5f,266);
        }
        else
        {
            Patch(frame,0,0,512,104,-256,0,Color.White*a);
            Txt(d.Name,0,22,1.20f,White*a,.5f,322);
            Txt(d.Song,0,58,.85f,ink*a,.5f,317);
        }
    }
}
