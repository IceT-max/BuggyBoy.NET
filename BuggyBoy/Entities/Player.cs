using BuggyBoy.Rendering;
using BuggyBoy.World;

namespace BuggyBoy.Entities;

public sealed class Player
{
    private record struct Particle(float X, float Y, float VX, float VY, float Life, float MaxLife, Color Col);

    private const int W = 36;
    private const int H = 52;
    private const float SteerSpeed = 230f;
    private const float Acceleration = 180f;
    private const float BrakeForce = 280f;
    private const float NaturalDecel = 40f;
    private const float MaxSpeed = 620f;
    private const float CrashAnimDuration = 1.4f;

    private readonly float _screenWidth;

    public float X { get; private set; }
    public float Y { get; }
    public float Speed { get; private set; } = 80f;
    public bool IsSliding { get; private set; }
    public bool IsJumping => _isJumping;

    public float JumpHeight => _isJumping
        ? MathF.Sin(_jumpTimer / _jumpDuration * MathF.PI) * _jumpPeak
        : 0f;

    private float _slideTimer;
    private float _slideVelX;

    private bool  _isJumping;
    private float _jumpTimer;
    private float _jumpDuration;
    private float _jumpPeak;

    private bool  _crashAnimating;
    private float _crashAnimTime;
    private float _crashAngle;
    private readonly List<Particle> _particles = new();

    public Rectangle Bounds => new((int)(X - W / 2f), (int)(Y - H / 2f), W, H);

    public Player(Point screen)
    {
        _screenWidth = screen.X;
        X = screen.X / 2f;
        Y = screen.Y - 100f;
    }

    public void StartJump(float speed)
    {
        _isJumping    = true;
        _jumpTimer    = 0f;
        float t       = speed / MaxSpeed;
        _jumpDuration = 0.4f + t * 1.0f;
        _jumpPeak     = 40f  + t * 30f;
    }

    public void Update(float dt, KeyboardState keys, Road road)
    {
        if (_isJumping)
        {
            _jumpTimer += dt;
            if (_jumpTimer >= _jumpDuration) { _isJumping = false; _jumpTimer = 0f; }
            Speed = MathF.Max(Speed - NaturalDecel * dt, 0f);
            return;
        }

        bool accel = keys.IsKeyDown(Keys.Up)   || keys.IsKeyDown(Keys.W);
        bool brake = keys.IsKeyDown(Keys.Down)  || keys.IsKeyDown(Keys.S);

        if (accel)      Speed = MathF.Min(Speed + Acceleration * dt, MaxSpeed);
        else if (brake) Speed = MathF.Max(Speed - BrakeForce * dt, 0f);
        else            Speed = MathF.Max(Speed - NaturalDecel * dt, 0f);

        if (IsSliding)
        {
            _slideTimer -= dt;
            if (_slideTimer <= 0f) { IsSliding = false; _slideVelX = 0f; }
            float dx = 0;
            if (keys.IsKeyDown(Keys.Left)  || keys.IsKeyDown(Keys.A)) dx -= 1;
            if (keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D)) dx += 1;
            X += dx * SteerSpeed * 0.20f * dt;
            X += _slideVelX * dt;
            _slideVelX *= MathF.Pow(0.08f, dt);
        }
        else
        {
            float dx = 0;
            if (keys.IsKeyDown(Keys.Left)  || keys.IsKeyDown(Keys.A)) dx -= 1;
            if (keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D)) dx += 1;
            X += dx * SteerSpeed * dt;
        }

        X = Math.Clamp(X, W / 2f + 2f, _screenWidth - W / 2f - 2f);
    }

    public void UpdateCrash(float dt)
    {
        if (!_crashAnimating) return;
        _crashAnimTime += dt;
        _crashAngle = (_crashAnimTime / CrashAnimDuration) * 720f;

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p    = _particles[i];
            float lf = p.Life - dt;
            if (lf <= 0) { _particles.RemoveAt(i); continue; }
            _particles[i] = p with
            {
                X  = p.X + p.VX * dt,
                Y  = p.Y + p.VY * dt,
                VY = p.VY + 180f * dt,
                VX = p.VX * MathF.Pow(0.3f, dt),
                Life = lf,
            };
        }

        if (_crashAnimTime >= CrashAnimDuration) _crashAnimating = false;
    }

    public void StartCrashAnimation()
    {
        _crashAnimating = true;
        _crashAnimTime  = 0f;
        _crashAngle     = 0f;
        SpawnParticles();
    }

    public void StartSlide()
    {
        Speed *= 0.55f;
        IsSliding   = true;
        _slideTimer = 1.6f;
        _slideVelX  = (Random.Shared.NextSingle() * 2f - 1f) * 110f;
    }

    public void ApplyCrashReset()
    {
        Speed = 80f;
        IsSliding = false; _slideTimer = 0; _slideVelX = 0;
        _isJumping = false; _jumpTimer = 0f;
        _crashAnimating = false;
        _particles.Clear();
        X = _screenWidth / 2f;
    }

    private void SpawnParticles()
    {
        var cols = new[] { Color.OrangeRed, Color.Yellow, Color.Gray, Color.DarkGray, Color.SaddleBrown };
        for (int i = 0; i < 14; i++)
        {
            float angle = Random.Shared.NextSingle() * MathF.PI * 2f;
            float spd   = 60f + Random.Shared.NextSingle() * 180f;
            float life  = 0.5f + Random.Shared.NextSingle() * 0.8f;
            _particles.Add(new Particle(
                X + Random.Shared.NextSingle() * 20 - 10,
                Y + Random.Shared.NextSingle() * 20 - 10,
                MathF.Cos(angle) * spd,
                MathF.Sin(angle) * spd - 60f,
                life, life,
                cols[Random.Shared.Next(cols.Length)]
            ));
        }
    }

    public void Draw(DrawBatch db, bool crashed)
    {
        foreach (var p in _particles)
        {
            float alpha = p.Life / p.MaxLife;
            db.FillRect(new Color(p.Col, (int)(alpha * 220)), p.X - 4, p.Y - 4, 8, 8);
        }

        if (_crashAnimating)
        {
            DrawAnimatedCrash(db);
            return;
        }

        if (crashed && DateTime.Now.Millisecond / 150 % 2 == 0) return;

        if (_isJumping)
        {
            float h     = JumpHeight / _jumpPeak;
            float scale = 1f + h * 0.6f;
            int   alpha = (int)(80 * (1f - h * 0.55f));
            db.FillEllipse(new Color(0, 0, 0, alpha),
                X - (W / 2f + 4) * scale,
                Y + H / 2f - 8,
                (W + 8) * scale, 14);
        }

        if (IsSliding)
        {
            db.DrawLine(new Color(20, 20, 20, 80), 3, X - 4, Y + H / 2f, X - 6, Y + H / 2f + 18);
            db.DrawLine(new Color(20, 20, 20, 80), 3, X + 4, Y + H / 2f, X + 6, Y + H / 2f + 18);
        }

        Color bodyColor = IsSliding
            ? new Color(180, 160, 40)
            : new Color(220, 185, 55);

        DrawBuggyAt(db, X, Y - JumpHeight, bodyColor);
    }

    private void DrawAnimatedCrash(DrawBatch db)
    {
        float progress = _crashAnimTime / CrashAnimDuration;
        float scale    = 1f + MathF.Sin(progress * MathF.PI) * 0.55f;
        float angleRad = _crashAngle * MathF.PI / 180f;

        db.PushTransform(new Vector2(X, Y), angleRad, scale);
        DrawBuggyAt(db, X, Y, new Color(220, 80, 40));
        db.PopTransform();
    }

    private static void DrawBuggyAt(DrawBatch db, float cx, float cy, Color bodyColor)
    {
        int bx = (int)(cx - W / 2f);
        int by = (int)(cy - H / 2f);

        // Ombra a terra
        db.FillEllipse(new Color(0, 0, 0, 55), bx - 1, by + H - 8, W + 2, 14);

        // Ruote (sotto la carrozzeria)
        DrawWheel(db, bx - 4,     by + 4);
        DrawWheel(db, bx + W - 7, by + 4);
        DrawWheel(db, bx - 4,     by + H - 20);
        DrawWheel(db, bx + W - 7, by + H - 20);

        // Carrozzeria principale (sagoma ottagonale)
        var body = new Vector2[]
        {
            new(bx + 8,     by + 2),
            new(bx + W - 8, by + 2),
            new(bx + W,     by + 11),
            new(bx + W,     by + H - 13),
            new(bx + W - 7, by + H - 2),
            new(bx + 7,     by + H - 2),
            new(bx,         by + H - 13),
            new(bx,         by + 11),
        };
        db.FillPolygon(bodyColor, body);

        // Cofano (anteriore, più chiaro)
        var hood = new Vector2[]
        {
            new(bx + 8,     by + 2),
            new(bx + W - 8, by + 2),
            new(bx + W - 7, by + 11),
            new(bx + 7,     by + 11),
        };
        db.FillPolygon(Lighten(bodyColor, 35), hood);

        // Baule (posteriore, più scuro)
        var trunk = new Vector2[]
        {
            new(bx + 8,     by + H - 11),
            new(bx + W - 8, by + H - 11),
            new(bx + W - 7, by + H - 2),
            new(bx + 7,     by + H - 2),
        };
        db.FillPolygon(Darken(bodyColor, 45), trunk);

        // Parabrezza
        var windshield = new Vector2[]
        {
            new(bx + 9,      by + 11),
            new(bx + W - 9,  by + 11),
            new(bx + W - 10, by + 22),
            new(bx + 10,     by + 22),
        };
        db.FillPolygon(new Color(70, 130, 200), windshield);
        db.FillEllipse(new Color(180, 220, 255, 110), bx + 10, by + 12, 10, 5);

        // Tetto/abitacolo (striscia scura centrale)
        db.FillRect(new Color(28, 28, 33), bx + 11, by + 22, W - 22, 8);

        // Lunotto posteriore
        var rearWin = new Vector2[]
        {
            new(bx + 10,     by + 30),
            new(bx + W - 10, by + 30),
            new(bx + W - 9,  by + H - 11),
            new(bx + 9,      by + H - 11),
        };
        db.FillPolygon(new Color(50, 100, 165), rearWin);

        // Specchietti laterali
        db.FillRect(Darken(bodyColor, 20), bx - 3,     by + 13, 4, 5);
        db.FillRect(Darken(bodyColor, 20), bx + W - 1, by + 13, 4, 5);

        // Fari anteriori
        db.FillEllipse(new Color(255, 252, 185), bx + 7,      by + 1, 8, 5);
        db.FillEllipse(new Color(255, 252, 185), bx + W - 15, by + 1, 8, 5);

        // Fanali posteriori
        db.FillEllipse(new Color(210, 20, 20), bx + 8,      by + H - 6, 7, 4);
        db.FillEllipse(new Color(210, 20, 20), bx + W - 15, by + H - 6, 7, 4);

        // Contorno carrozzeria
        db.DrawPolygon(new Color(0, 0, 0, 110), 1, body);
    }

    private static Color Lighten(Color c, int a) =>
        new(Math.Min(255, c.R + a), Math.Min(255, c.G + a), Math.Min(255, c.B + a));

    private static Color Darken(Color c, int a) =>
        new(Math.Max(0, c.R - a), Math.Max(0, c.G - a), Math.Max(0, c.B - a));

    private static void DrawWheel(DrawBatch db, int x, int y)
    {
        db.FillEllipse(new Color(22, 22, 22),    x,     y,      11, 16);
        db.FillEllipse(new Color(48, 48, 48),    x + 1, y + 1,   9,  4);
        db.FillEllipse(new Color(48, 48, 48),    x + 1, y + 11,  9,  4);
        db.FillEllipse(new Color(185, 185, 190), x + 2, y + 3,   7, 10);
        db.FillEllipse(new Color(90,  90,  100), x + 4, y + 6,   3,  4);
    }
}
