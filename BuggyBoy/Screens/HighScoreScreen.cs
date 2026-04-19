using BuggyBoy.Data;
using BuggyBoy.Rendering;

namespace BuggyBoy.Screens;

public sealed class HighScoreScreen
{
    private static readonly string[] LevelNames  = { "FACILE", "NORMALE", "DIFFICILE", "ESPERTO" };
    private static readonly string[] LevelTimes  = { "senza limite", "60 sec", "45 sec", "30 sec" };
    private static readonly Color[]  LevelColors =
    {
        new Color(100, 215, 100),
        new Color(220, 195,  65),
        new Color(225, 130,  50),
        new Color(225,  85,  85),
    };

    private const float CycleDuration = 4f;

    private readonly HighScoreRepository _repo;
    private readonly IReadOnlyList<HighScoreEntry>[] _tables = new IReadOnlyList<HighScoreEntry>[4];

    private int   _displayLevel = 0; // indice 0-3
    private float _cycleTimer   = CycleDuration;

    public int?  LastScore { get; set; }
    public int   LastLevel { get; set; } = 1;
    public bool  WaitingResetConfirm { get; set; }

    public HighScoreScreen(HighScoreRepository repo)
    {
        _repo = repo;
        for (int i = 0; i < 4; i++)
            _tables[i] = Array.Empty<HighScoreEntry>();
        Refresh();
    }

    public void Refresh()
    {
        for (int i = 0; i < 4; i++)
            _tables[i] = _repo.GetTop(i + 1);
    }

    public void Reset()
    {
        _repo.Reset();
        LastScore           = null;
        WaitingResetConfirm = false;
        Refresh();
    }

    public void Update(float dt)
    {
        _cycleTimer -= dt;
        if (_cycleTimer <= 0f)
        {
            _displayLevel = (_displayLevel + 1) % 4;
            _cycleTimer   = CycleDuration;
        }
    }

    public void Draw(DrawBatch db, Point screen)
    {
        int w = screen.X;
        int h = screen.Y;
        float cx = w / 2f;

        var titleFont   = db.Font(32, true);
        var subFont     = db.Font(14, true);
        var headerFont  = db.Font(11, true);
        var scoreFont   = db.Font(13, true);
        var hintFont    = db.Font(13, true);
        var confirmFont = db.Font(12, true);
        var levelFont   = db.Font(12, true);

        // Sfondo
        db.FillRect(new Color(18, 18, 30), 0, 0, w, h);
        db.FillRect(new Color(30, 30, 48), 0,    0, 40, h);
        db.FillRect(new Color(30, 30, 48), w-40, 0, 40, h);
        var edgeCol = new Color(255, 200, 0, 60);
        db.DrawLine(edgeCol, 2, 40,   0, 40,   h);
        db.DrawLine(edgeCol, 2, w-40, 0, w-40, h);

        // Titolo
        db.DrawStringCX(titleFont, "BUGGY BOY", new Color(0, 0, 0, 120), cx + 3, 23);
        db.DrawStringCX(titleFont, "BUGGY BOY", new Color(255, 210, 0),   cx,     20);

        // Indicatore livello corrente con barre di avanzamento ciclo
        Color lvlCol = LevelColors[_displayLevel];
        string lvlLabel = $"★  {LevelNames[_displayLevel]}  -  {LevelTimes[_displayLevel]}  ★";
        db.DrawStringCX(subFont, lvlLabel, lvlCol, cx, 72);

        // Indicatori puntini livello (1-4)
        float dotSpacing = 18f;
        float dotStartX  = cx - dotSpacing * 1.5f;
        for (int i = 0; i < 4; i++)
        {
            float dx = dotStartX + i * dotSpacing;
            Color dc = i == _displayLevel ? LevelColors[i] : new Color(60, 60, 80);
            db.FillEllipse(dc, dx - 4, 92, 9, 9);
        }

        var sepCol = new Color(255, 200, 0, 80);
        db.DrawLine(sepCol, 1, 50, 108, w - 50, 108);

        // Intestazione colonne
        db.DrawString(headerFont, "POS",       new Color(0, 240, 255), 60,  116);
        db.DrawString(headerFont, "NOME",      new Color(0, 240, 255), 118, 116);
        db.DrawString(headerFont, "PUNTEGGIO", new Color(0, 240, 255), 178, 116);
        db.DrawString(headerFont, "DATA",      new Color(0, 240, 255), 330, 116);
        db.DrawLine(sepCol, 1, 50, 134, w - 50, 134);

        // Righe classifica
        var entries = _tables[_displayLevel];
        if (entries.Count == 0)
        {
            var emptyCol = new Color(200, 200, 220);
            db.DrawStringCX(scoreFont, "Nessun punteggio registrato.", emptyCol, cx, 200);
            db.DrawStringCX(scoreFont, "Sii il primo!",                emptyCol, cx, 230);
        }
        else
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e    = entries[i];
                float ry = 140 + i * 34f;

                bool isLast = LastScore.HasValue
                              && LastLevel == _displayLevel + 1
                              && e.Score == LastScore.Value
                              && i == IndexOfLastScore(_displayLevel);
                if (isLast)
                    db.FillRect(new Color(255, 200, 0, 50), 50, ry - 2, w - 100, 30);
                else if (i % 2 == 1)
                    db.FillRect(new Color(255, 255, 255, 20), 50, ry - 2, w - 100, 30);

                Color rankCol = i switch
                {
                    0 => new Color(255, 220,   0),
                    1 => new Color(230, 230, 240),
                    2 => new Color(220, 140,  60),
                    _ => Color.White,
                };

                db.DrawString(scoreFont, $"{i + 1,2}.",  rankCol, 60,  ry);
                db.DrawString(scoreFont, e.Name,          rankCol, 118, ry);
                db.DrawString(scoreFont, $"{e.Score:N0}", rankCol, 178, ry);
                db.DrawString(scoreFont, e.Date,          rankCol, 320, ry);

                if (isLast)
                    db.DrawString(hintFont, "<< TU", new Color(255, 200, 0), w - 90, ry);
            }
        }

        // Footer
        float footerY = Math.Max(140 + entries.Count * 34f + 14f, 490f);
        db.DrawLine(sepCol, 1, 50, footerY, w - 50, footerY);

        float hy = footerY + 16f;
        db.DrawStringCX(hintFont, "SCEGLI DIFFICOLTA':", new Color(200, 170, 0), cx, hy);

        float lx = cx - 118f;
        db.DrawString(hintFont, "[1]  FACILE     -  senza limite", LevelColors[0], lx, hy + 24f);
        db.DrawString(hintFont, "[2]  NORMALE    -  60 secondi",   LevelColors[1], lx, hy + 44f);
        db.DrawString(hintFont, "[3]  DIFFICILE  -  45 secondi",   LevelColors[2], lx, hy + 64f);
        db.DrawString(hintFont, "[4]  ESPERTO    -  30 secondi",   LevelColors[3], lx, hy + 84f);

        db.DrawLine(sepCol, 1, 50, hy + 104f, w - 50, hy + 104f);
        db.DrawStringCX(hintFont, "[R] Azzera classifica    [ESC] Esci",
                        new Color(180, 180, 180), cx, hy + 112f);

        if (WaitingResetConfirm)
        {
            float cy = Math.Min(hy + 136f, h - 44f);
            db.FillRect(new Color(40, 10, 10, 200), 60, cy, w - 120, 36);
            db.DrawStringCX(confirmFont, "Premi R di nuovo per confermare",
                            Color.OrangeRed, cx, cy + 8f);
        }
    }

    private int IndexOfLastScore(int levelIdx)
    {
        if (!LastScore.HasValue) return -1;
        var entries = _tables[levelIdx];
        for (int i = 0; i < entries.Count; i++)
            if (entries[i].Score == LastScore.Value) return i;
        return -1;
    }
}
