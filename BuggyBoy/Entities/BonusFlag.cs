using BuggyBoy.Rendering;

namespace BuggyBoy.Entities;

public enum FlagTier { Red, White, Purple, Blue, Green }

public sealed class BonusFlag
{
    public static readonly int[]   Points  = { 100, 200, 300, 400, 500 };
    public static readonly int[]   Bonuses = { 1000, 2000, 3000, 4000, 5000 };
    public static readonly float[] Weights = { 40f, 25f, 18f, 12f, 5f };

    public static readonly Color[] DrawColors =
    {
        new Color(220,  50,  50),
        new Color(240, 240, 240),
        new Color(155,  55, 200),
        new Color( 45, 105, 220),
        new Color( 35, 175,  60),
    };

    public static readonly string[] Names = { "ROSSO", "BIANCO", "VIOLA", "BLU", "VERDE" };

    private const int PoleH = 24;

    public float X { get; }
    public float Y { get; private set; }
    public FlagTier Tier { get; }

    public Rectangle Bounds => new((int)X, (int)Y - PoleH - 2, 14, 13);

    public BonusFlag(float x, float y, FlagTier tier) { X = x; Y = y; Tier = tier; }

    public void Update(float dt, float speed) => Y += speed * dt;

    public void Draw(DrawBatch db)
    {
        int px = (int)X;
        int py = (int)Y;
        Color tc = DrawColors[(int)Tier];

        db.FillEllipse(new Color(0, 0, 0, 40), px - 3, py + 2, 10, 6);
        db.FillRect(new Color(80, 80, 80), px - 1, py - PoleH, 2, PoleH + 4);

        var flag = new Vector2[]
        {
            new(px + 1,  py - PoleH),
            new(px + 15, py - PoleH + 6),
            new(px + 1,  py - PoleH + 12),
        };
        db.FillPolygon(tc, flag);
        db.DrawPolygon(new Color(70, 70, 70), 1, flag);

        if (Tier is FlagTier.Green or FlagTier.Blue)
            db.FillEllipse(new Color(tc, 45), px - 10, py - PoleH - 6, 34, 26);
    }
}
