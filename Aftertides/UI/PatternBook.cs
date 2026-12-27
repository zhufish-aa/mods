using System;
using System.Collections.Generic;
using Terraria.GameContent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class TideHud
{
    // A compact pattern book: choose a row (school), then inspect one of its
    // five pieces. The IDs and recipe totals here are read from registered items.
    static int Portfolio(int i,int branch,int part)
    {
        if(part==0)return WakeBook.For(i,branch);
        if(part==4)return JewelBook.For(i,branch);
        return Wardrobe.Piece(i,branch,part-1);
    }
    static string ClassNotes(int i,int branch,int part){
        if(part==0)return WakeBook.Hint(i,branch);
        if(part==4)return JewelBook.Hint(i,branch);
        return Wardrobe.Perk(i,branch);
    }
    static string PieceName(int x)=>x switch {
        0=>S("主手","Weapon"),1=>S("头部","Helm"),2=>S("上衣","Coat"),3=>S("腿部","Legs"),_=>S("首饰","Jewel")
    };
    static bool HasPattern(int type)=>type>0&&Terraria.ID.ContentSamples.ItemsByType.ContainsKey(type);
    static void PatternIcon(int type,int x,int y,int size)
    {
        if(!HasPattern(type))return;
        var item=Terraria.ID.ContentSamples.ItemsByType[type];
        const string folder="Aftertides/Assets/";
        var file=item.ModItem?.Texture;
        if(file==null||!file.StartsWith(folder,StringComparison.Ordinal))return;
        Stamp(Ink.Art(file[folder.Length..]),x,y,size);
    }
    static string ForgeName(int chapter)=>chapter switch{
        0=>S("砧","Anvil"),1=>S("秘银砧","Mythril anvil"),_=>S("远古操纵机","Ancient manipulator")
    };
    static string Ingredients(int type){
        for(int j=0;j<Recipe.numRecipes;j++){
            var r=Main.recipe[j];
            if(r.createItem.type!=type||r.Disabled||r.requiredItem.Count==0)continue;
            if(r.requiredItem[0].type==Heritage.Seal(selected)&&readPart==0)continue;
            return string.Join(" + ",r.requiredItem.ConvertAll(x=>Lang.GetItemNameValue(x.type)+" ×"+x.stack));
        }
        return S("击败潮主后直接获得","Guaranteed boss prize");
    }
    // Layout is based on the active language's actual typeface. Do not rotate
    // through fragments of a perk: the condition, reward and downtime belong together.
    static List<string> bodyLines=new();
    static string lastLegend;
    static object patternFont;
    static float textScale;
    static int textStep;
    static void Legend(string body)
    {
        var face=FontAssets.MouseText.Value;
        if(lastLegend!=body||!ReferenceEquals(face,patternFont)){
            lastLegend=body;patternFont=face;
            for(int step=0;step<=7;step++){
                textScale=.76f-.032f*step;
                bodyLines.Clear();
                foreach(string raw in body.Replace("\r","").Split('\n',StringSplitOptions.RemoveEmptyEntries)){
                    string line="";
                    foreach(var word in Atlas.Zh?Array.ConvertAll(raw.ToCharArray(),c=>c.ToString()):raw.Split(' ',StringSplitOptions.RemoveEmptyEntries)){
                        var joint=line.Length==0||Atlas.Zh?"":" ";
                        if(line.Length>0&&face.MeasureString(line+joint+word).X*textScale>351){
                            bodyLines.Add(line);
                            line=word;
                        }else line+=joint+word;
                    }
                    if(line!="")bodyLines.Add(line);
                }
                int spacing=(int)MathF.Ceiling(25*textScale);
                if(bodyLines.Count*spacing<=111)break;
            }
            textStep=Math.Min(21,111/Math.Max(bodyLines.Count,1));
        }
        for(int row=0;row<bodyLines.Count;row++)Txt(bodyLines[row],515,316+textStep*row,textScale,row==0?White:Color.Lerp(Mist,White,.61f),0,354);
    }
    static void OutfitPage(bool click)
    {
        int i=selected;
        var c=Atlas.Data[i].Pearl;
        bool back=Over(31,211,110,39);
        Button(31,211,110,39,Mist,S("< 返回","< BACK"),true,back,.71f);
        if(back&&click){outfitting=false;if(fromBoss)fromBoss=passage=false;SoundEngine.PlaySound(SoundID.MenuTick);return;}
        Txt(Atlas.Data[i].Name+" · "+Wardrobe.TierLabel(i),156,218,.82f,Sea,0,343);
        string stamp=Lang.GetItemNameValue(Heritage.Seal(i));
        PatternIcon(Heritage.Seal(i),532,231,36);
        Txt(stamp,558,219,.80f,Bone,0,235);
        Txt("×"+Main.LocalPlayer.CountItem(Heritage.Seal(i),9999),869,219,.85f,Sea,1,68);
        for(int part=0;part<5;part++)Txt(PieceName(part),140+74*part,254,.69f,Mist,.5f,69);
        for(int j=0;j<4;j++){
            int y=277+j*65;
            bool live=j==school;
            if(live){
                Leaf(31,y,453,61,c,false);
            }
            Txt(Soundings.School(j),65,y+19,.76f,live?Bone:Mist,.5f,60);
            for(int part=0;part<5;part++){
                int x=106+74*part,type=Portfolio(i,j,part);
                bool active=part==readPart&&live;
                bool hot=Over(x,y+2,68,57);
                Mount(active?Plate.Selected:hot?Plate.Hover:Plate.Slot,x,y+2,68,57,hot||active?1f:.82f);
                PatternIcon(type,x+34,y+30,active?51:45);
                if(HasPattern(type))
                {
                    if(Wearing(Main.LocalPlayer,type))Patch(Station,192,260,20,20,x+3,y+5,Color.White);
                    else if(Main.LocalPlayer.HasItem(type))Patch(Station,242,260,10,10,x+6,y+8,Color.White);
                }
                if(hot&&HasPattern(type)){
                    Main.instance.MouseText(Lang.GetItemNameValue(type));
                    if(click){school=j;readPart=part;SoundEngine.PlaySound(SoundID.MenuTick);}
                }
            }
        }
        Txt(S("点图标查配方 · 青点在背包，勾记已穿戴","Select a pattern · Dot: packed · Tick: equipped"),31,542,.68f,Mist,0,444);
        Rule(497,258,294,true);
        var spec=Portfolio(i,school,readPart);
        if(!HasPattern(spec))return;
        var item=Terraria.ID.ContentSamples.ItemsByType[spec];
        PatternIcon(spec,549,292,63);
        string metric=readPart==0?S("伤害 ","DMG ")+item.damage:readPart==4?S("连携","LINK"):S("防御 ","DEF ")+item.defense;
        Txt(Soundings.School(school)+" / "+PieceName(readPart),590,260,.74f,Mist,0,185);
        Txt(metric,869,260,.71f,c,1,90);
        Txt(Lang.GetItemNameValue(spec),590,284,.94f,Bone,0,280);
        string tip=ClassNotes(i,school,readPart);
        Legend(tip);
        if(Over(510,255,362,168))Main.instance.MouseText(tip);
        Rule(515,430,355);
        bool free=readPart==0&&!WakeBook.Valid(4*i+school);
        Txt(free?S("直接掉落","DROP"):ForgeName(chapter),515,441,.76f,Sea,0,350);
        Txt(Ingredients(spec),515,467,.74f,Bone,0,355);
        string how=readPart==0&&!free?Landfall.Has(i)?S("实地已盖印，也可用航印 ×1 和矿材 ×2 改制。","Refit: 1 seal and 2 ore at the same forge."):
            S("实地归航后也能凭 1 枚航印和 2 份矿材改制。","Chart this port for a recipe using 1 seal and 2 ore."):
            S("击败潮主得 4 枚航印，够做一套防具和首饰。实地远征再得 1–2 枚。","4 seals per kill: one suit and jewel. Its port pays another 1–2.");
        Para(how,515,503,351,.70f,Mist,19);
        if(Over(510,429,364,117))
        {
            string foot=ShoreBook.Done(i)?"\n"+ShoreBook.Reward(i):"";
            Tooltip(Ingredients(spec)+"\n"+how+foot);
        }
    }
}
