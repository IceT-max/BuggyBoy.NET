using BuggyBoy.Rendering;
using BuggyBoy.World;

namespace BuggyBoy.Entities;

public sealed class Flag
{
    public float Y { get; private set; }
    private readonly int _roadLeft;
    private readonly int _roadRight;
    private readonly Color _color;

    public Rectangle GateBounds => new(_roadLeft + 12, (int)Y - 20, _roadRight - _roadLeft - 24, 40);

    public Flag(Road road, float y)
    {
        (_roadLeft, _roadRight) = road.GetEdges();
        Y = y;
        _color = HsvToColor(Random.Shared.NextSingle() * 360f, 0.9f, 1f);
    }

    public void Update(float dt, float speed) => Y += speed * dt;

    private static Color HsvToColor(float h, float s, float v)
    {
        int hi = (int)(h / 60) % 6;
        float f = h / 60 - MathF.Floor(h / 60);
        int p = (int)(v * (1 - s) * 255);
        int q = (int)(v * (1 - f * s) * 255);
        int t = (int)(v * (1 - (1 - f) * s) * 255);
        int vi = (int)(v * 255);
        return hi switch
        {
            0 => new Color(vi, t,  p),
            1 => new Color(q,  vi, p),
            2 => new Color(p,  vi, t),
            3 => new Color(p,  q,  vi),
            4 => new Color(t,  p,  vi),
            _ => new Color(vi, p,  q),
        };
    }

    public void Draw(DrawBatch db)
    {
        int lx = _roadLeft  + 10;
        int rx = _roadRight - 10;
        int iy = (int)Y;

        db.DrawLine(Color.White, 4, lx, iy - 44, lx, iy + 10);
        db.DrawLine(Color.White, 4, rx, iy - 44, rx, iy + 10);

        db.FillRect(_color,     lx + 2, iy - 42, rx - lx - 4, 18);
        db.DrawRect(Color.Black, 1, lx + 2, iy - 42, rx - lx - 4, 18);

        var leftFlag = new Vector2[]
        {
            new(lx,      iy - 44),
            new(lx + 18, iy - 35),
            new(lx,      iy - 26),
        };
        db.FillPolygon(_color, leftFlag);
    }
}
