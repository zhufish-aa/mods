using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace Aftertides;

internal readonly record struct StormPart(Rectangle Cut, Vector2 Size, Vector2 Pivot, Vector2 Pin);

// A hinge belongs to the source, never to its transparent cell. Mirroring
// reflects the pin as well as the art so weapon trails cannot detach.
internal readonly struct StormPen
{
    internal readonly SpriteBatch Batch;
    internal readonly Vector2 Camera;
    internal readonly int Face;
    internal readonly float Visible;
    readonly Texture2D sheet;
    readonly Color light;

    internal StormPen(SpriteBatch b, Vector2 camera, int serial, int face, float opacity, Color tint)
    {
        Batch = b;
        Camera = camera;
        Face = face;
        Visible = opacity;
        light = tint;
        sheet = Ink.Art("Stormtide/"+Atlas.Data[serial].Key);
    }
    internal void Part(StormPart part, Vector2 at, float angle = 0, float scale = 1,
        int face = 0, Color? tint = null, Vector2? stretch = null, float opacity = 1)
    {
        if (opacity <= .002f || scale <= .001f) return;
        if (face == 0) face = Face;
        bool flip = face > 0;
        var origin = part.Pivot;
        if (flip) origin.X = 1-origin.X;
        var extent = part.Cut.Size();
        var size = (part.Size * scale) * (stretch ?? Vector2.One);
        if (size.X<=.001f || size.Y<=.001f) return;
        Color color = tint.HasValue ? new Color(light.ToVector4()*tint.Value.ToVector4()) : light;
        Batch.Draw(sheet, at-Camera, part.Cut, color*(Visible*opacity), angle, origin*extent, size/extent,
            flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None,0);
    }
    internal void Bone(StormPart part,Vector2 root,Vector2 tip,int face = 0,Color? tint = null,
        float thickness = 1,float opacity = 1)
    {
        if (face == 0) face = Face;
        var axis = tip-root;
        float dist = axis.Length();
        if (dist < .7f) return;
        var nominal = part.Pin*part.Size;
        if (face > 0) nominal.X *= -1;
        // The long axis fits the live distance. Keep the cross section
        // stable as an elbow flexes or the terrain lifts a foot.
        float stretch = dist/Max(1,nominal.Length());
        var resize = Abs(nominal.X)>Abs(nominal.Y) ?
            new Vector2(stretch,thickness) : new Vector2(thickness,stretch);
        var placed = nominal*resize;
        float correction = dist/Max(.01f,placed.Length());
        Part(part,root,axis.ToRotation()-placed.ToRotation(),correction,face,tint,resize,opacity);
    }
    internal void Shine(Vector2 at, Color color,float power,float radius)
        => Ink.Haze(Batch,at-Camera,color,power*Visible*Glass.Flash,radius);
}
