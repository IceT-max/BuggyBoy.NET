using BuggyBoy.Rendering;

namespace BuggyBoy.Entities;

public sealed class Bumper
{
    private const int W = 52;
    private const int H = 22;

    public float X { get; }
    public float Y { get; private set; }

    public Rectangle Bounds => new((int)(X - W / 2f), (int)(Y - H / 2f), W, H);

    public Bumper(float x, float y) { X = x; Y = y; }

    public void Update(float dt, float speed) => Y += speed * dt;

    public void Draw(DrawBatch db)
    {
        var b = Bounds;

        db.FillEllipse(new Color(0, 0, 0, 55), b.X + 3, b.Bottom - 4, b.Width, 10);

        var ramp = new Vector2[]
        {
            new(b.X,          b.Bottom),
            new(b.Right,      b.Bottom),
            new(b.Right - 10, b.Y),
            new(b.X  + 10,   b.Y),
        };
        db.FillPolygon(new Color(255, 215, 20), ramp);

        var stripe = new Vector2[]
        {
            new(b.X + 12,     b.Bottom),
            new(b.X + 26,     b.Bottom),
            new(b.Right - 16, b.Y),
            new(b.Right - 30, b.Y),
        };
        db.FillPolygon(new Color(230, 95, 0), stripe);

        db.DrawPolygon(new Color(190, 120, 0), 2, ramp);

        int cx = b.X + b.Width / 2;
        db.DrawLine(Color.White, 2, cx, b.Y + 3,  cx, b.Bottom - 5);
        db.DrawLine(Color.White, 2, cx, b.Y + 3,  cx - 5, b.Y + 10);
        db.DrawLine(Color.White, 2, cx, b.Y + 3,  cx + 5, b.Y + 10);
    }
}
