using BuggyBoy.Rendering;

namespace BuggyBoy.Screens;

public sealed class NameEntryScreen
{
    private const int Slots = 3;

    private readonly char[] _letters = { 'A', 'A', 'A' };
    private int  _cursor;
    private bool _confirmed;

    public int    Score  { get; set; }
    public int    Level  { get; set; } = 1;
    public bool   Done   => _confirmed;
    public string Result => new(_letters);

    public void Reset(int score, int level = 1)
    {
        Score      = score;
        Level      = level;
        _cursor    = 0;
        _confirmed = false;
        _letters[0] = _letters[1] = _letters[2] = 'A';
    }

    public void HandleKey(Keys key)
    {
        if (_confirmed) return;
        switch (key)
        {
            case Keys.Up   or Keys.W: _letters[_cursor] = Prev(_letters[_cursor]); break;
            case Keys.Down or Keys.S: _letters[_cursor] = Next(_letters[_cursor]); break;
            case Keys.Left or Keys.A: if (_cursor > 0) _cursor--;                  break;
            case Keys.Right or Keys.D: AdvanceCursor();                             break;
            case Keys.Enter:           AdvanceCursor();                             break;
            case Keys.Escape:
                _letters[0] = _letters[1] = _letters[2] = '-';
                _confirmed = true;
                break;
        }
    }

    private void AdvanceCursor()
    {
        if (_cursor < Slots - 1) _cursor++;
        else _confirmed = true;
    }

    private static char Next(char c) => c == 'Z' ? 'A' : (char)(c + 1);
    private static char Prev(char c) => c == 'A' ? 'Z' : (char)(c - 1);

    public void Draw(DrawBatch db, Point screen)
    {
        int   w  = screen.X;
        int   h  = screen.Y;
        float cx = w / 2f;

        var titleFont  = db.Font(28, true);
        var subFont    = db.Font(14, true);
        var letterFont = db.Font(48, true);
        var scoreFont  = db.Font(18, true);
        var hintFont   = db.Font(11, false);

        db.FillRect(new Color(18, 18, 30), 0, 0, w, h);
        db.FillRect(new Color(30, 30, 48), 0,    0, 40, h);
        db.FillRect(new Color(30, 30, 48), w-40, 0, 40, h);
        var edgeCol = new Color(255, 200, 0, 60);
        db.DrawLine(edgeCol, 2, 40,   0, 40,   h);
        db.DrawLine(edgeCol, 2, w-40, 0, w-40, h);

        db.DrawStringCX(titleFont, "BUGGY BOY", new Color(0, 0, 0, 120), cx + 3, 28);
        db.DrawStringCX(titleFont, "BUGGY BOY", new Color(255, 210, 0),   cx,     25);
        db.DrawStringCX(subFont,   "NUOVO RECORD!", Color.White,           cx,     75);
        db.DrawStringCX(scoreFont, $"{Score:N0} punti", new Color(255, 210, 0), cx, 108);

        db.DrawLine(new Color(255, 200, 0, 80), 1, 50, 142, w - 50, 142);
        db.DrawStringCX(hintFont, "Inserisci il tuo nome (3 lettere)",
                        new Color(180, 180, 200), cx, 155);

        // Slot lettere
        const float slotW  = 60f;
        const float slotH  = 72f;
        const float slotGap = 20f;
        float totalW = Slots * slotW + (Slots - 1) * slotGap;
        float sx = cx - totalW / 2f;
        float sy = 195f;

        for (int i = 0; i < Slots; i++)
        {
            float bx     = sx + i * (slotW + slotGap);
            bool  active = (i == _cursor);

            db.FillRect(active ? new Color(255, 200, 0, 70) : new Color(255, 255, 255, 30),
                        bx, sy, slotW, slotH);
            db.DrawRect(active ? new Color(255, 200, 0) : new Color(100, 100, 120),
                        2, bx, sy, slotW, slotH);

            if (active)
            {
                DrawArrow(db, bx + slotW / 2f, sy - 18f, up: true);
                DrawArrow(db, bx + slotW / 2f, sy + slotH + 14f, up: false);
            }

            var lsz   = letterFont.MeasureString(_letters[i].ToString());
            float lx  = bx + (slotW - lsz.X) / 2f;
            float ly  = sy + (slotH - lsz.Y) / 2f;
            db.DrawString(letterFont, _letters[i].ToString(),
                          active ? Color.White : new Color(180, 180, 200), lx, ly);
        }

        // Hint tasti
        float hy = sy + slotH + 55f;
        var hintW = new Color(180, 180, 200);
        db.DrawStringCX(hintFont, "↑/W  ↓/S   cambia lettera", hintW,              cx, hy);
        db.DrawStringCX(hintFont, "←/A  →/D   sposta cursore", hintW,              cx, hy + 22f);
        db.DrawStringCX(hintFont, "[INVIO]    conferma lettera", new Color(80, 230, 80),  cx, hy + 44f);
        db.DrawStringCX(hintFont, "[ESC]      salta inserimento", new Color(230, 80, 80), cx, hy + 66f);
    }

    private static void DrawArrow(DrawBatch db, float cx, float cy, bool up)
    {
        float h = 10f, hw = 8f;
        var pts = new Vector2[]
        {
            new(cx,       up ? cy      : cy + h),
            new(cx - hw,  up ? cy + h  : cy),
            new(cx + hw,  up ? cy + h  : cy),
        };
        db.FillPolygon(new Color(255, 200, 0), pts);
    }
}
