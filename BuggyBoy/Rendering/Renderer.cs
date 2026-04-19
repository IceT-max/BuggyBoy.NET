using BuggyBoy.Core;
using BuggyBoy.Entities;
using BuggyBoy.World;

namespace BuggyBoy.Rendering;

public sealed class Renderer
{
    private readonly Point _screen;
    private Road _road;
    private Player _player;
    private readonly List<Obstacle>  _obstacles;
    private readonly List<Flag>      _flags;
    private readonly List<Bumper>    _bumpers;
    private readonly List<BonusFlag> _bonusFlags;
    private readonly GameEngine _engine;

    public Renderer(Point screen, Road road, Player player,
                    List<Obstacle> obstacles, List<Flag> flags,
                    List<Bumper> bumpers, List<BonusFlag> bonusFlags, GameEngine engine)
    {
        _screen     = screen;
        _road       = road;
        _player     = player;
        _obstacles  = obstacles;
        _flags      = flags;
        _bumpers    = bumpers;
        _bonusFlags = bonusFlags;
        _engine     = engine;
    }

    public void UpdateReferences(Road road, Player player)
    {
        _road   = road;
        _player = player;
    }

    public void Draw(DrawBatch db)
    {
        _road.Draw(db);

        foreach (var bumper    in _bumpers)    bumper.Draw(db);
        foreach (var bonusFlag in _bonusFlags) bonusFlag.Draw(db);
        foreach (var flag      in _flags)      flag.Draw(db);
        foreach (var obs       in _obstacles)  obs.Draw(db);

        _player.Draw(db, _engine.Phase == GamePhase.Crashed);

        DrawHud(db);

        if (_engine.Phase == GamePhase.Crashed) DrawCrashOverlay(db);
        if (_engine.Phase == GamePhase.GameOver) DrawGameOver(db);
        DrawBonusNotification(db);
    }

    private void DrawHud(DrawBatch db)
    {
        var hudFont   = db.Font(14, true);
        var smallFont = db.Font(12, false);
        var tinyFont  = db.Font(13, true);

        db.FillRect(new Color(0, 0, 0, 170), 0, 0, _screen.X, 58);

        g_DrawString(db, hudFont, $"SCORE: {_engine.Score:D6}", Color.White, 8, 6);

        string hearts = string.Concat(Enumerable.Repeat("♥ ", Math.Max(0, _engine.Lives)));
        g_DrawString(db, hudFont, hearts, Color.Yellow, _screen.X / 2f - 38, 6);

        int kmh = (int)(_engine.PlayerSpeed * 200f / 620f);
        g_DrawString(db, hudFont, $"{kmh} km/h", Color.Cyan, _screen.X - 95f, 6);

        DrawFlagCounters(db, tinyFont);

        if (_engine.Difficulty > 1)
        {
            int secs = (int)MathF.Ceiling(_engine.CheckpointTimer);
            Color timerCol = secs > 15 ? Color.White
                           : secs >  8 ? Color.Yellow
                           : new Color(255, 60, 60);
            g_DrawString(db, hudFont, $"T:{secs,3}s", timerCol, _screen.X - 92f, 24f);
        }

        if (_engine.PlayerJumping)
            db.DrawStringCX(smallFont, "↑ SALTO!", Color.DeepSkyBlue, _screen.X / 2f, 62);
        else if (_engine.PlayerSliding)
            db.DrawStringCX(smallFont, "! SCIVOLATA!", Color.Orange, _screen.X / 2f, 62);
    }

    private void DrawFlagCounters(DrawBatch db, DynamicSpriteFont tinyFont)
    {
        const float spacing = 44f;
        float startX = _screen.X / 2f - spacing * 2f;

        for (int i = 0; i < 5; i++)
        {
            int   count = _engine.FlagCounts[i];
            Color col   = BonusFlag.DrawColors[i];
            float tx    = startX + i * spacing;

            db.FillRect(col,                  tx, 38f, 11f, 11f);
            db.DrawRect(new Color(90, 90, 90), 1, tx, 38f, 11f, 11f);
            g_DrawString(db, tinyFont, $"{count}/5", new Color(220, 220, 220), tx + 13f, 37f);
        }
    }

    private void DrawBonusNotification(DrawBatch db)
    {
        if (_engine.BonusText is null) return;
        var bigFont = db.Font(30, true);
        float cx = _screen.X / 2f;
        float cy = _screen.Y / 2f - 80f;
        db.DrawStringCX(bigFont, _engine.BonusText, new Color(0, 0, 0, 160), cx + 2, cy + 2);
        db.DrawStringCX(bigFont, _engine.BonusText, _engine.BonusColor, cx, cy);
    }

    private void DrawCrashOverlay(DrawBatch db)
    {
        db.FillRect(new Color(255, 40, 0, 110), 0, 0, _screen.X, _screen.Y);
        var bigFont = db.Font(30, true);
        string msg = _engine.TimerExpired ? "TEMPO ESAURITO" : "CRASH!";
        db.DrawStringCX(bigFont, msg, Color.White, _screen.X / 2f, _screen.Y / 2f - 22);
    }

    private void DrawGameOver(DrawBatch db)
    {
        db.FillRect(new Color(0, 0, 0, 185), 0, 0, _screen.X, _screen.Y);
        var bigFont   = db.Font(30, true);
        var hudFont   = db.Font(14, true);
        var smallFont = db.Font(12, false);
        float cx = _screen.X / 2f;
        float cy = _screen.Y / 2f;

        db.DrawStringCX(bigFont,   "GAME OVER",                            Color.OrangeRed, cx, cy - 50);
        db.DrawStringCX(hudFont,   $"SCORE: {_engine.Score:D6}",           Color.White,     cx, cy +  8);
        db.DrawStringCX(smallFont, "Premi INVIO per la classifica",         Color.White,     cx, cy + 46);
        db.DrawStringCX(smallFont, "↑/W accelera  ↓/S frena  ←/→ sterza", Color.White,     cx, cy + 70);
    }

    // Helper: draws text at (x, y) top-left (no horizontal centering)
    private static void g_DrawString(DrawBatch db, DynamicSpriteFont font,
                                     string text, Color color, float x, float y)
        => db.DrawString(font, text, color, x, y);
}
