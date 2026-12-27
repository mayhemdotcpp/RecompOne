using RecompOne.Runtime.Hle;

namespace RecompOne.Runtime.Pgxp;

//A large polygon next to one that is cut into smaller pieces does not share their extra vertices, and those are
//rounded to whole units, so the background shows through as dotted lines. Solid scenery is grown by about the size
//of that rounding to cover them.
public static class PgxpSeams
{
    private const float Units = 170f;
    private const float MinGrow = 0.06f;
    private const float MaxGrow = 0.6f;
    private const float MaxMiter = 2f;

    public static void Grow(ref HleVertex a, ref HleVertex b, ref HleVertex c)
    {
        var area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (MathF.Abs(area) < 0.01f) return;
        var side = area > 0f ? 1f : -1f;

        Move(a, b, c, side, out var ax, out var ay);
        Move(b, c, a, side, out var bx, out var by);
        Move(c, a, b, side, out var cx, out var cy);
        a.X += ax;
        a.Y += ay;
        b.X += bx;
        b.Y += by;
        c.X += cx;
        c.Y += cy;
    }

    private static void Move(in HleVertex at, in HleVertex next, in HleVertex previous, float side, out float x, out float y)
    {
        x = y = 0f;
        float ix = at.X - previous.X, iy = at.Y - previous.Y;
        float ox = next.X - at.X, oy = next.Y - at.Y;
        var il = MathF.Sqrt(ix * ix + iy * iy);
        var ol = MathF.Sqrt(ox * ox + oy * oy);
        if (il < 0.001f || ol < 0.001f) return;

        float n0X = iy / il * side, n0Y = -ix / il * side;
        float n1X = oy / ol * side, n1Y = -ox / ol * side;
        var scale = 1f / MathF.Max(1f + n0X * n1X + n0Y * n1Y, 0.05f);
        float mx = (n0X + n1X) * scale, my = (n0Y + n1Y) * scale;
        var length = MathF.Sqrt(mx * mx + my * my);
        if (length > MaxMiter)
        {
            mx *= MaxMiter / length;
            my *= MaxMiter / length;
        }

        var grow = Math.Clamp(Units / at.Depth, MinGrow, MaxGrow);
        x = mx * grow;
        y = my * grow;
    }
}
