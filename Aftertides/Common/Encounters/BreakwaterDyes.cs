using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

internal static class BreakwaterDyes
{
    internal static readonly Spectrum Crab=new(new(65,22,41),new(255,97,57),new(255,246,183));
    internal static readonly Spectrum Wing=new(new(23,35,80),new(33,210,244),new(236,255,255));
    internal static readonly Spectrum Bell=new(new(69,23,51),new(255,64,125),new(255,242,205));
    internal static readonly Spectrum Hook=new(new(65,31,47),new(255,172,49),new(255,249,206));
    internal static readonly Spectrum Fin=new(new(41,25,67),new(164,114,255),new(255,242,255));
    internal static readonly Spectrum Lure=new(new(67,22,48),new(255,74,69),new(255,246,188));
    internal static readonly Spectrum Brine=new(new(17,42,67),new(57,219,213),new(243,255,255));
    internal static readonly Spectrum Gilt=new(new(64,26,53),new(255,154,51),new(255,249,201));
    internal static readonly Spectrum Iron=new(new(36,32,69),new(120,185,255),new(248,251,255));
    internal static readonly Spectrum Stone=new(new(65,35,41),new(233,157,101),new(255,244,205));
    internal static readonly Spectrum Melt=new(new(70,22,38),new(255,86,34),new(255,247,180));

    internal static Spectrum Coat(int kind)=>kind switch {0=>Crab,1=>Wing,2=>Bell,4=>Hook,_=>Fin};
    internal static Sigil Cut(int kind)=>kind switch {0=>Sigil.Crest,1=>Sigil.Feather,2=>Sigil.Petal,4=>Sigil.Shard,_=>Sigil.Foam};
    internal static Vector2 Normal(Vector2 d)=>new(-d.Y,d.X);
    internal static float Angle(Vector2 d)=>Atan2(d.Y,d.X);
    internal static BranchLaw Tissue(int coat,bool sweep=false)=>coat switch
    {
        0=>BranchLaw.Clasp, 1=>BranchLaw.Pinion, 2=>BranchLaw.Bell,
        4=>BranchLaw.Flint, _=>sweep?BranchLaw.Fin:BranchLaw.Jaw
    };
    internal static void Joint(BranchLaw law,float load,bool vertical,Sigil shape,
        Vector2 at,float width,float height,float angle,Spectrum color,
        float weight,float flow,float erode=0,bool polar=false,bool flip=false) =>
        TideFX.Branch(law,shape,at,new(width,height),angle,color,
            weight*(shape==Sigil.SmokePuff?1:Glass.Flash),flow,erode,polar,flip,load,vertical);
    internal static void Inked(Sigil shape,Vector2 at,float width,float height,float angle,Spectrum color,
        float weight,float flow,float erode=0,bool polar=false,bool flip=false) =>
        TideFX.Stamp(shape,at,new(width,height),angle,color,
            weight*(shape==Sigil.SmokePuff?1:Glass.Flash),flow,erode,polar,flip);
}
