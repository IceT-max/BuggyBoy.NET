using BuggyBoy.Rendering;

namespace BuggyBoy.Entities;

public enum ObstacleType { Rock, Log, Barrel, Puddle, Oil }

public sealed class Obstacle
{
    private static readonly Point[] Sizes =
    {
        new(42, 30),  // Rock
        new(62, 20),  // Log
        new(24, 34),  // Barrel
        new(52, 28),  // Puddle
        new(58, 32),  // Oil
    };

    public float X { get; }
    public float Y { get; private set; }
    public ObstacleType Type { get; }
    public bool IsSolid => Type is ObstacleType.Rock or ObstacleType.Log or ObstacleType.Barrel;

    private Point ObstacleSize => Sizes[(int)Type];
    public Rectangle Bounds => new((int)(X - ObstacleSize.X / 2f), (int)(Y - ObstacleSize.Y / 2f),
                                    ObstacleSize.X, ObstacleSize.Y);

    public Obstacle(float x, float y, ObstacleType type) { X = x; Y = y; Type = type; }

    public void Update(float dt, float speed) => Y += speed * dt;

    public void Draw(DrawBatch db)
    {
        var b = Bounds;
        switch (Type)
        {
            case ObstacleType.Rock:   DrawRock(db, b);   break;
            case ObstacleType.Log:    DrawLog(db, b);    break;
            case ObstacleType.Barrel: DrawBarrel(db, b); break;
            case ObstacleType.Puddle: DrawPuddle(db, b); break;
            case ObstacleType.Oil:    DrawOil(db, b);    break;
        }
    }

    private static void DrawRock(DrawBatch db, Rectangle b)
    {
        // Ombra
        db.FillEllipse(new Color(0, 0, 0, 55), b.X + 5, b.Y + b.Height - 4, b.Width, 10);

        // Corpo irregolare (poligono convesso ~7 vertici)
        var body = new Vector2[]
        {
            new(b.X + 10,        b.Y + 2),
            new(b.X + b.Width*2/3, b.Y),
            new(b.Right - 2,     b.Y + 7),
            new(b.Right,         b.Y + b.Height*2/3),
            new(b.Right - 8,     b.Bottom),
            new(b.X + b.Width/3, b.Bottom),
            new(b.X,             b.Y + b.Height/2),
        };
        db.FillPolygon(new Color(92, 87, 78), body);

        // Zona in luce (faccia superiore-sinistra)
        var lit = new Vector2[]
        {
            new(b.X + 10,  b.Y + 2),
            new(b.X + 24,  b.Y + 1),
            new(b.X + 26,  b.Y + 11),
            new(b.X + 14,  b.Y + 13),
            new(b.X + 4,   b.Y + 8),
        };
        db.FillPolygon(new Color(138, 132, 120), lit);

        // Zona d'ombra (angolo basso-destra)
        db.FillEllipse(new Color(55, 52, 46, 180),
            b.X + b.Width / 2, b.Y + b.Height / 2, b.Width / 2, b.Height / 2);
    }

    private static void DrawLog(DrawBatch db, Rectangle b)
    {
        // Corpo corteccia centrale
        db.FillRect(new Color(98, 60, 20),   b.X + 18, b.Y,     b.Width - 36, b.Height);
        // Fascia luminosa (effetto cilindro visto dall'alto)
        db.FillRect(new Color(148, 94, 36),  b.X + 18, b.Y + 2, b.Width - 36, b.Height - 8);
        db.FillRect(new Color(168, 112, 48), b.X + 18, b.Y + 3, b.Width - 36, b.Height / 2 - 2);

        // Venature orizzontali della corteccia
        var gd = new Color(70, 42, 12);
        var gl = new Color(122, 78, 28);
        for (int dy = 4; dy < b.Height - 1; dy += 4)
            db.DrawLine(dy % 8 == 4 ? gd : gl, 1, b.X + 22, b.Y + dy, b.Right - 22, b.Y + dy);

        // Sezioni trasversali con anelli annuali
        DrawLogEnd(db, b.X,          b.Y, b.Height);
        DrawLogEnd(db, b.Right - 22, b.Y, b.Height);
    }

    private static void DrawLogEnd(DrawBatch db, int x, int y, int h)
    {
        db.FillEllipse(new Color(65,  38,  10),  x,      y,      22, h);
        db.FillEllipse(new Color(148, 94,  38),  x +  2, y +  2, 18, h -  4);
        db.FillEllipse(new Color(85,  50,  14),  x +  4, y +  4, 14, h -  8);
        db.FillEllipse(new Color(172, 116, 50),  x +  6, y +  5, 10, h - 10);
        db.FillEllipse(new Color(92,  56,  18),  x +  8, y +  7,  6, h - 14);
        db.FillEllipse(new Color(202, 152, 76),  x +  9, y +  8,  4, h - 16);
    }

    private static void DrawBarrel(DrawBatch db, Rectangle b)
    {
        // Corpo: gradiente rosso laterale → centro più chiaro
        db.FillRect(new Color(145, 35, 20), b);
        int hw = b.Width / 3;
        db.FillRect(new Color(205, 60, 38), b.X + hw / 2,     b.Y, hw * 2, b.Height);
        db.FillRect(new Color(225, 80, 55), b.X + hw,         b.Y + 2, hw, b.Height - 4);

        // Fasce metalliche (con highlight superiore)
        var band  = new Color(65, 58, 44);
        var bandH = new Color(105, 95, 72);
        int[] bandY = { b.Y + 4, b.Y + b.Height / 2 - 2, b.Bottom - 9 };
        foreach (int by in bandY)
        {
            db.FillRect(band,  b.X, by,     b.Width, 5);
            db.FillRect(bandH, b.X, by,     b.Width, 2);
        }

        // Tappo superiore (ellisse 3D)
        db.FillEllipse(new Color(170, 48, 30), b.X,     b.Y - 3,  b.Width, 9);
        db.FillEllipse(new Color(200, 65, 45), b.X + 2, b.Y - 2,  b.Width - 4, 7);
        db.FillEllipse(new Color(225, 90, 60), b.X + 4, b.Y - 1,  b.Width - 8, 4);

        // Tappo inferiore
        db.FillEllipse(new Color(120, 28, 15), b.X, b.Bottom - 5, b.Width, 8);

        // Boccaporto centrale
        int cx2 = b.X + b.Width / 2;
        int my  = b.Y + b.Height / 2;
        db.FillEllipse(new Color(55, 48, 36),  cx2 - 4, my - 4, 8, 8);
        db.FillEllipse(new Color(95, 85, 64),  cx2 - 3, my - 3, 6, 6);
        db.FillEllipse(new Color(130, 118, 90), cx2 - 1, my - 2, 3, 3);
    }

    private static void DrawPuddle(DrawBatch db, Rectangle b)
    {
        // Ombra
        db.FillEllipse(new Color(0, 0, 0, 50), b.X + 4, b.Y + 4, b.Width, b.Height);

        // Strati acqua (scuro bordo → chiaro centro)
        db.FillEllipse(new Color(18, 45, 100, 235), b.X,      b.Y,      b.Width,      b.Height);
        db.FillEllipse(new Color(32, 68, 148, 210), b.X + 3,  b.Y + 2,  b.Width - 6,  b.Height - 4);
        db.FillEllipse(new Color(50, 95, 185, 185), b.X + 7,  b.Y + 4,  b.Width - 14, b.Height - 8);
        db.FillEllipse(new Color(72, 118, 210, 155), b.X + 11, b.Y + 6,  b.Width - 22, b.Height - 12);

        // Riflesso cielo ampio
        db.FillEllipse(new Color(115, 175, 240, 120), b.X + 5,  b.Y + 2,  b.Width * 3 / 5, b.Height / 2);

        // Luccichio speculare
        db.FillEllipse(new Color(210, 235, 255, 200), b.X + 8,  b.Y + 3,  b.Width / 5,  b.Height / 4);
        db.FillEllipse(new Color(245, 250, 255, 230), b.X + 10, b.Y + 4,  b.Width / 9,  b.Height / 6);
    }

    private static void DrawOil(DrawBatch db, Rectangle b)
    {
        // Forma irregolare: tre ellissi nere sfasate che si sovrappongono
        db.FillEllipse(new Color(12, 10, 14, 240), b.X,           b.Y,           b.Width,      b.Height);
        db.FillEllipse(new Color(12, 10, 14, 240), b.X + 6,       b.Y - 3,       b.Width - 8,  b.Height + 2);
        db.FillEllipse(new Color(12, 10, 14, 240), b.X - 4,       b.Y + 2,       b.Width - 6,  b.Height - 4);

    }
}
