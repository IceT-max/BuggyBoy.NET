using BuggyBoy.Audio;
using BuggyBoy.Core;
using BuggyBoy.Data;
using BuggyBoy.Rendering;
using BuggyBoy.Screens;

namespace BuggyBoy;

public sealed class BuggyBoyGame : Game
{
    private enum AppState { HighScore, NameEntry, Playing }

    public static readonly Point ScreenSize = new(480, 640);

    private readonly GraphicsDeviceManager _graphics;
    private DrawBatch _draw = null!;

    private readonly GameEngine          _engine;
    private readonly SoundManager        _sounds;
    private readonly HighScoreRepository _repo;
    private readonly HighScoreScreen     _hsScreen;
    private readonly NameEntryScreen     _nameEntry = new();

    private AppState     _state = AppState.HighScore;
    private bool         _scoreSaved;
    private float        _resetTimer;
    private int          _playedDifficulty = 1;
    private KeyboardState _prevKeys;

    public BuggyBoyGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth  = ScreenSize.X,
            PreferredBackBufferHeight = ScreenSize.Y,
        };
        Content.RootDirectory    = "Content";
        IsMouseVisible           = false;
        Window.Title             = "Buggy Boy";
        Window.AllowUserResizing = false;

        _sounds   = new SoundManager();
        _repo     = new HighScoreRepository();
        _engine   = new GameEngine(ScreenSize, _sounds);
        _hsScreen = new HighScoreScreen(_repo);
    }

    protected override void LoadContent()
    {
        _draw = new DrawBatch(GraphicsDevice);
    }

    protected override void Update(GameTime gt)
    {
        var keys = Keyboard.GetState();
        float dt = MathF.Min((float)gt.ElapsedGameTime.TotalSeconds, 0.05f);

        var pressed = NewlyPressed(_prevKeys, keys);

        switch (_state)
        {
            case AppState.Playing:
                _engine.Update(dt, keys);

                if (_engine.Phase == GamePhase.GameOver && !_scoreSaved)
                {
                    _scoreSaved = true;
                    int score = _engine.Score;
                    int diff  = _playedDifficulty;
                    if (_repo.IsTopScore(score, diff))
                    {
                        _nameEntry.Reset(score, diff);
                        _state = AppState.NameEntry;
                    }
                    else
                    {
                        _repo.Save(score, "---", diff);
                        _hsScreen.LastScore = score;
                        _hsScreen.LastLevel = diff;
                        _hsScreen.Refresh();
                        _state = AppState.HighScore;
                    }
                }

                foreach (var k in pressed)
                {
                    if (k == Keys.Escape) { Exit(); return; }
                    if (_engine.Phase == GamePhase.GameOver &&
                        k is Keys.Enter or Keys.R)
                    { _hsScreen.Refresh(); _state = AppState.HighScore; }
                }
                break;

            case AppState.NameEntry:
                foreach (var k in pressed)
                {
                    if (k == Keys.Escape)
                    {
                        _repo.Save(_nameEntry.Score, "---", _nameEntry.Level);
                        _hsScreen.LastScore = _nameEntry.Score;
                        _hsScreen.LastLevel = _nameEntry.Level;
                        _hsScreen.Refresh();
                        _state = AppState.HighScore;
                        goto doneUpdate;
                    }
                    _nameEntry.HandleKey(k);
                }
                if (_nameEntry.Done)
                {
                    _repo.Save(_nameEntry.Score, _nameEntry.Result, _nameEntry.Level);
                    _hsScreen.LastScore = _nameEntry.Score;
                    _hsScreen.LastLevel = _nameEntry.Level;
                    _hsScreen.Refresh();
                    _state = AppState.HighScore;
                }
                break;

            case AppState.HighScore:
                _hsScreen.Update(dt);
                if (_hsScreen.WaitingResetConfirm)
                {
                    _resetTimer -= dt;
                    if (_resetTimer <= 0f) _hsScreen.WaitingResetConfirm = false;
                }
                foreach (var k in pressed)
                {
                    if (k == Keys.Escape) { Exit(); return; }
                    if (k == Keys.D1) { StartGame(1); break; }
                    if (k == Keys.D2) { StartGame(2); break; }
                    if (k == Keys.D3) { StartGame(3); break; }
                    if (k == Keys.D4) { StartGame(4); break; }
                    if (k == Keys.R)
                    {
                        if (_hsScreen.WaitingResetConfirm) _hsScreen.Reset();
                        else { _hsScreen.WaitingResetConfirm = true; _resetTimer = 3f; }
                    }
                }
                break;
        }

        doneUpdate:
        _prevKeys = keys;
        base.Update(gt);
    }

    protected override void Draw(GameTime gt)
    {
        GraphicsDevice.Clear(Color.Black);
        _draw.Begin();

        switch (_state)
        {
            case AppState.HighScore: _hsScreen.Draw(_draw, ScreenSize);  break;
            case AppState.NameEntry: _nameEntry.Draw(_draw, ScreenSize); break;
            default:                 _engine.Render(_draw);               break;
        }

        _draw.End();
        base.Draw(gt);
    }

    protected override void UnloadContent()
    {
        _draw.Dispose();
        _sounds.Dispose();
        base.UnloadContent();
    }

    private void StartGame(int difficulty = 1)
    {
        _scoreSaved       = false;
        _playedDifficulty = difficulty;
        _state            = AppState.Playing;
        _engine.Reset(difficulty);
    }

    private static Keys[] NewlyPressed(KeyboardState prev, KeyboardState curr)
        => curr.GetPressedKeys().Where(k => prev.IsKeyUp(k)).ToArray();
}
