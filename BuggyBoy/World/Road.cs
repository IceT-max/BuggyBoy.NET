using BuggyBoy.Rendering;

namespace BuggyBoy.World;

public sealed class Road
{
    private const int RoadWidth = 280;
    private const int GravelW   =  12;
    private const int Step      =   4;

    private readonly Point _screen;
    private float _scrollOffset;
    private float _distanceTraveled;

    private readonly float _a1, _a2;
    private readonly float _p1, _p2;
    private readonly float _f1, _f2;

    public Road(Point screen, Random rng)
    {
        _screen = screen;
        _a1 = 55f  + rng.NextSingle() * 45f;
        _a2 = 15f  + rng.NextSingle() * 25f;
        _p1 = 2800f + rng.NextSingle() * 2200f;
        _p2 =  900f + rng.NextSingle() *  700f;
        _f1 = rng.NextSingle() * MathF.PI * 2f;
        _f2 = rng.NextSingle() * MathF.PI * 2f;
    }

    private float CurveAt(float dist)
    {
        float off    = _a1 * MathF.Sin(dist / _p1 + _f1)
                     + _a2 * MathF.Sin(dist / _p2 + _f2);
        float maxOff = (_screen.X - RoadWidth) / 2f - 20f;
        return Math.Clamp(off, -maxOff, maxOff);
    }

    private float CenterXAt(float screenY)
    {
        float playerY   = _screen.Y - 100f;
        float distAhead = _distanceTraveled + (playerY - screenY);
        return _screen.X / 2f + CurveAt(distAhead);
    }

    public void Update(float dt, float speed)
    {
        _scrollOffset     = (_scrollOffset + speed * dt) % 240f;
        _distanceTraveled += speed * dt;
    }

    public (int left, int right) GetEdges()
    {
        int cx = (int)CenterXAt(_screen.Y - 100f);
        return (cx - RoadWidth / 2, cx + RoadWidth / 2);
    }

    public (int left, int right) GetEdgesAt(float screenY)
    {
        int cx = (int)CenterXAt(screenY);
        return (cx - RoadWidth / 2, cx + RoadWidth / 2);
    }

    public bool IsOnRoad(Rectangle pb)
    {
        var (l, r) = GetEdges();
        return pb.Left >= l + 10 && pb.Right <= r - 10;
    }

    public void Draw(DrawBatch db)
    {
        int h = _screen.Y;
        int w = _screen.X;

        int rows = h / Step + 2;
        float[] cx = new float[rows];
        for (int i = 0, y = 0; i < rows; i++, y += Step)
            cx[i] = CenterXAt(y);

        // 1. Erba base
        db.FillRect(new Color(34, 120, 34), 0, 0, w, h);

        // 2. Strisce erba alternate
        var lightGrass = new Color(45, 145, 45);
        for (float y = -40f + _scrollOffset % 80f; y < h + 40f; y += 80f)
            db.FillRect(lightGrass, 0, y, w, 40);

        // 3. Asfalto + ghiaia riga per riga
        var asphalt = new Color(88, 88, 88);
        var gravel  = new Color(148, 128, 98);

        for (int i = 0; i < rows - 1; i++)
        {
            float y     = i * Step;
            float lEdge = cx[i] - RoadWidth / 2f;
            float rEdge = cx[i] + RoadWidth / 2f;
            int   sh    = Step + 1;

            db.FillRect(asphalt, lEdge, y, RoadWidth, sh);
            db.FillRect(gravel,  lEdge, y, GravelW,   sh);
            db.FillRect(gravel,  rEdge - GravelW, y, GravelW, sh);
        }

        // 4. Linee bianche ai bordi
        var leftPts  = new Vector2[rows];
        var rightPts = new Vector2[rows];
        for (int i = 0; i < rows; i++)
        {
            leftPts[i]  = new Vector2(cx[i] - RoadWidth / 2f + GravelW, i * Step);
            rightPts[i] = new Vector2(cx[i] + RoadWidth / 2f - GravelW, i * Step);
        }
        db.DrawLines(Color.White, 2, leftPts);
        db.DrawLines(Color.White, 2, rightPts);

        // 5. Tratteggio centrale
        DrawCenterDash(db, cx, rows);
    }

    private void DrawCenterDash(DrawBatch db, float[] cx, int rows)
    {
        const float DashLen  = 30f;
        const float CycleLen = 60f;
        float phase = _scrollOffset % CycleLen;

        for (int i = 0; i < rows - 1; i++)
        {
            float y    = i * Step;
            float yRel = ((y - phase) % CycleLen + CycleLen) % CycleLen;
            if (yRel >= DashLen) continue;
            db.DrawLine(Color.Yellow, 3, cx[i], y, cx[i + 1], y + Step);
        }
    }
}
