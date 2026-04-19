namespace BuggyBoy.Rendering;

public sealed class DrawBatch : IDisposable
{
    private readonly GraphicsDevice _gd;
    private readonly SpriteBatch    _sb;
    private readonly BasicEffect    _fx;
    private readonly Texture2D      _pixel;
    private readonly Texture2D      _circle;
    private readonly FontSystem     _fontBold;
    private readonly FontSystem     _fontReg;
    private bool    _sbActive;
    private Matrix? _currentTransform;

    public DrawBatch(GraphicsDevice gd)
    {
        _gd    = gd;
        _sb    = new SpriteBatch(gd);
        _fx    = new BasicEffect(gd) { VertexColorEnabled = true, LightingEnabled = false };
        _pixel = new Texture2D(gd, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _circle = MakeCircle(gd, 64);

        string sys = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        _fontBold = LoadFS(Path.Combine(sys, "courbd.ttf"), Path.Combine(sys, "arial.ttf"));
        _fontReg  = LoadFS(Path.Combine(sys, "cour.ttf"),  Path.Combine(sys, "arial.ttf"));
    }

    private static FontSystem LoadFS(string pref, string fallback)
    {
        var fs   = new FontSystem();
        string p = File.Exists(pref) ? pref : File.Exists(fallback) ? fallback : string.Empty;
        if (p.Length > 0) fs.AddFont(File.ReadAllBytes(p));
        return fs;
    }

    public DynamicSpriteFont Font(float size, bool bold = false)
        => (bold ? _fontBold : _fontReg).GetFont(size);

    // ── Frame ─────────────────────────────────────────────────────────────

    public void Begin()
    {
        _sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp);
        _sbActive = true;
    }

    public void End()
    {
        if (_sbActive) { _sb.End(); _sbActive = false; }
    }

    // ── Filled shapes ─────────────────────────────────────────────────────

    public void FillRect(Color c, float x, float y, float w, float h)
        => _sb.Draw(_pixel, new Rectangle((int)x, (int)y, (int)w, (int)h), c);

    public void FillRect(Color c, Rectangle r)
        => _sb.Draw(_pixel, r, c);

    public void FillEllipse(Color c, float x, float y, float w, float h)
        => _sb.Draw(_circle, new Rectangle((int)x, (int)y, (int)w, (int)h), c);

    // ── Outlined shapes ───────────────────────────────────────────────────

    public void DrawRect(Color c, float t, float x, float y, float w, float h)
    {
        FillRect(c, x,         y,         w, t);
        FillRect(c, x,         y + h - t, w, t);
        FillRect(c, x,         y,         t, h);
        FillRect(c, x + w - t, y,         t, h);
    }

    // ── Lines ─────────────────────────────────────────────────────────────

    public void DrawLine(Color c, float t, float x1, float y1, float x2, float y2)
    {
        var d = new Vector2(x2 - x1, y2 - y1);
        float len = d.Length();
        if (len < 0.5f) return;
        _sb.Draw(_pixel, new Vector2(x1, y1), null, c,
                 MathF.Atan2(d.Y, d.X),
                 new Vector2(0f, 0.5f),
                 new Vector2(len, t),
                 SpriteEffects.None, 0f);
    }

    public void DrawLines(Color c, float t, Vector2[] pts)
    {
        for (int i = 0; i < pts.Length - 1; i++)
            DrawLine(c, t, pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y);
    }

    public void DrawPolygon(Color c, float t, Vector2[] pts)
    {
        for (int i = 0; i < pts.Length; i++)
        {
            int j = (i + 1) % pts.Length;
            DrawLine(c, t, pts[i].X, pts[i].Y, pts[j].X, pts[j].Y);
        }
    }

    // ── Polygon fill (uses BasicEffect — flushes SpriteBatch) ─────────────

    public void FillPolygon(Color c, Vector2[] pts)
    {
        if (pts.Length < 3) return;
        if (_sbActive) { _sb.End(); _sbActive = false; }

        _gd.BlendState        = BlendState.NonPremultiplied;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState   = RasterizerState.CullNone;

        int triCount = pts.Length - 2;
        var verts    = new VertexPositionColor[triCount * 3];
        for (int i = 0; i < triCount; i++)
        {
            verts[i * 3 + 0] = V(pts[0],     c);
            verts[i * 3 + 1] = V(pts[i + 1], c);
            verts[i * 3 + 2] = V(pts[i + 2], c);
        }

        _fx.Projection = Matrix.CreateOrthographicOffCenter(
            0, _gd.Viewport.Width, _gd.Viewport.Height, 0, 0, 1);
        _fx.View = _fx.World = Matrix.Identity;
        foreach (var pass in _fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            _gd.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, triCount);
        }

        _sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied,
                  SamplerState.LinearClamp, null, null, null, _currentTransform);
        _sbActive = true;
    }

    // ── Text ──────────────────────────────────────────────────────────────

    public void DrawString(DynamicSpriteFont font, string text, Color c, float x, float y)
        => _sb.DrawString(font, text, new Vector2(x, y), c);

    // Center text horizontally at cx; y is the top of the text
    public void DrawStringCX(DynamicSpriteFont font, string text, Color c, float cx, float y)
    {
        var sz = font.MeasureString(text);
        _sb.DrawString(font, text, new Vector2(cx - sz.X * 0.5f, y), c);
    }

    // ── Transform (crash animation) ───────────────────────────────────────

    public void PushTransform(Vector2 pivot, float angleRad, float scale)
    {
        if (_sbActive) _sb.End();
        _currentTransform =
            Matrix.CreateTranslation(-pivot.X, -pivot.Y, 0) *
            Matrix.CreateRotationZ(angleRad) *
            Matrix.CreateScale(scale) *
            Matrix.CreateTranslation(pivot.X, pivot.Y, 0);
        _sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied,
                  SamplerState.LinearClamp, null, null, null, _currentTransform);
        _sbActive = true;
    }

    public void PopTransform()
    {
        _sb.End();
        _currentTransform = null;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp);
        _sbActive = true;
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static VertexPositionColor V(Vector2 v, Color c) =>
        new(new Vector3(v.X, v.Y, 0), c);

    private static Texture2D MakeCircle(GraphicsDevice gd, int size)
    {
        var tex  = new Texture2D(gd, size, size);
        var data = new Color[size * size];
        float r  = size / 2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = MathF.Sqrt((x - r) * (x - r) + (y - r) * (y - r));
            byte  a = (byte)(Math.Clamp(r - d, 0f, 1f) * 255);
            data[y * size + x] = new Color(255, 255, 255, (int)a);
        }
        tex.SetData(data);
        return tex;
    }

    public void Dispose()
    {
        End();
        _sb.Dispose();
        _fx.Dispose();
        _pixel.Dispose();
        _circle.Dispose();
        _fontBold.Dispose();
        _fontReg.Dispose();
    }
}
