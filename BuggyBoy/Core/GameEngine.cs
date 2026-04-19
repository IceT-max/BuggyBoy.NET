using BuggyBoy.Audio;
using BuggyBoy.Entities;
using BuggyBoy.Rendering;
using BuggyBoy.World;

namespace BuggyBoy.Core;

public enum GamePhase { Playing, Crashed, GameOver }

public sealed class GameEngine
{
    private readonly Point _screen;
    private readonly SoundManager _sounds;
    private Road _road;
    private Player _player;
    private readonly List<Obstacle>  _obstacles   = new();
    private readonly List<Flag>      _flags       = new();
    private readonly List<Bumper>    _bumpers     = new();
    private readonly List<BonusFlag> _bonusFlags  = new();
    private readonly Renderer _renderer;
    private readonly Random _rng = new();

    private float _nextObstacleAt  = 200f;
    private float _nextFlagAt      = 600f;
    private float _nextBumperAt    = 1000f;
    private float _nextBonusFlagAt = 180f;
    private float _crashTimer;
    private float _distanceTraveled;
    private float _bonusTimer;

    private readonly int[] _flagCounts = new int[5];

    private static readonly Color[] BonusColors =
    {
        new Color(255,  90,  90),
        Color.White,
        new Color(190, 100, 255),
        new Color( 90, 160, 255),
        new Color( 80, 230, 100),
    };

    public int   Score           { get; private set; }
    public int   Lives           { get; private set; } = 3;
    public GamePhase Phase       { get; private set; } = GamePhase.Playing;
    public int   Difficulty      { get; private set; } = 1;
    public float CheckpointTimer { get; private set; }
    public bool  TimerExpired    { get; private set; }
    public float PlayerSpeed     => _player.Speed;
    public bool  PlayerSliding   => _player.IsSliding;
    public bool  PlayerJumping   => _player.IsJumping;

    private float CheckpointTimeLimit => Difficulty switch { 2 => 60f, 3 => 45f, 4 => 30f, _ => 0f };

    public string? BonusText  { get; private set; }
    public Color   BonusColor { get; private set; }

    public IReadOnlyList<int> FlagCounts => _flagCounts;

    public GameEngine(Point screen, SoundManager sounds)
    {
        _screen = screen;
        _sounds = sounds;
        _road   = new Road(screen, _rng);
        _player = new Player(screen);
        _renderer = new Renderer(screen, _road, _player, _obstacles, _flags, _bumpers, _bonusFlags, this);
    }

    public void Reset(int difficulty = 1)
    {
        Difficulty      = Math.Clamp(difficulty, 1, 4);
        Score           = 0;
        Lives           = 3;
        Phase           = GamePhase.Playing;
        TimerExpired    = false;
        CheckpointTimer = CheckpointTimeLimit;
        _distanceTraveled  = 0f;
        _nextObstacleAt    = 200f;
        _nextFlagAt        = 3500f;
        _nextBumperAt      = 1000f;
        _nextBonusFlagAt   = 180f;
        _bonusTimer        = 0f;
        BonusText          = null;
        Array.Clear(_flagCounts, 0, _flagCounts.Length);
        _obstacles.Clear();
        _bumpers.Clear();
        _bonusFlags.Clear();
        _flags.Clear();
        _road   = new Road(_screen, _rng);
        _player = new Player(_screen);
        _renderer.UpdateReferences(_road, _player);
        _sounds.StartEngine();
    }

    public void Update(float dt, KeyboardState keys)
    {
        if (Phase == GamePhase.GameOver) return;

        if (Phase == GamePhase.Crashed)
        {
            _player.UpdateCrash(dt);
            _crashTimer -= dt;
            if (_crashTimer <= 0f)
            {
                Phase = Lives > 0 ? GamePhase.Playing : GamePhase.GameOver;
                if (Phase == GamePhase.Playing)
                {
                    _player.ApplyCrashReset();
                    _sounds.StartEngine();
                    if (TimerExpired) CheckpointTimer = CheckpointTimeLimit;
                    TimerExpired = false;
                }
            }
            return;
        }

        if (Difficulty > 1)
        {
            float prev = CheckpointTimer;
            CheckpointTimer -= dt;
            if (CheckpointTimer <= 0f) { TimerExpired = true; DoCrash(); return; }

            // Tick negli ultimi 5 secondi ad ogni secondo intero
            if (CheckpointTimer <= 5f)
            {
                if ((int)prev != (int)CheckpointTimer)
                    _sounds.PlayTick();
            }
        }

        if (_bonusTimer > 0f)
        {
            _bonusTimer -= dt;
            if (_bonusTimer <= 0f) BonusText = null;
        }

        float worldSpeed = _player.Speed;
        _distanceTraveled += worldSpeed * dt;
        _sounds.UpdateEngineSpeed(worldSpeed);
        _road.Update(dt, worldSpeed);
        _player.Update(dt, keys, _road);
        Score += (int)(worldSpeed * dt * 0.06f);

        SpawnEntities(dt);
        UpdateEntities(dt, worldSpeed);
        CheckCollisions();
    }

    private void SpawnEntities(float dt)
    {
        if (_distanceTraveled >= _nextObstacleAt)
        {
            SpawnObstacle();
            float gap = MathF.Max(70f, 240f - _distanceTraveled * 0.0015f);
            _nextObstacleAt = _distanceTraveled + gap * (0.7f + _rng.NextSingle() * 0.6f);
        }

        if (_distanceTraveled >= _nextFlagAt)
        {
            _flags.Add(new Flag(_road, -120));
            _nextFlagAt = _distanceTraveled + 4500f + _rng.NextSingle() * 4000f;
        }

        if (_distanceTraveled >= _nextBumperAt)
        {
            (int left, int right) = _road.GetEdgesAt(-60f);
            float bx = left + 30 + _rng.NextSingle() * (right - left - 60);
            _bumpers.Add(new Bumper(bx, -60));
            _nextBumperAt = _distanceTraveled + 1800f + _rng.NextSingle() * 2200f;
        }

        if (_distanceTraveled >= _nextBonusFlagAt)
        {
            SpawnBonusFlag();
            _nextBonusFlagAt = _distanceTraveled + 250f + _rng.NextSingle() * 350f;
        }
    }

    private void SpawnBonusFlag()
    {
        float r = _rng.NextSingle() * 100f;
        float acc = 0f;
        var tier = FlagTier.Green;
        for (int i = 0; i < BonusFlag.Weights.Length; i++)
        {
            acc += BonusFlag.Weights[i];
            if (r < acc) { tier = (FlagTier)i; break; }
        }
        (int left, int right) = _road.GetEdgesAt(-60f);
        float x = left + 20 + _rng.NextSingle() * (right - left - 40);
        _bonusFlags.Add(new BonusFlag(x, -60, tier));
    }

    private void SpawnObstacle()
    {
        (int left, int right) = _road.GetEdgesAt(-60f);
        float x = left + 22 + _rng.NextSingle() * (right - left - 44);

        ObstacleType type = _rng.NextSingle() switch
        {
            < 0.22f => ObstacleType.Rock,
            < 0.44f => ObstacleType.Log,
            < 0.55f => ObstacleType.Barrel,
            < 0.78f => ObstacleType.Puddle,
            _       => ObstacleType.Oil,
        };
        _obstacles.Add(new Obstacle(x, -60, type));
    }

    private void UpdateEntities(float dt, float speed)
    {
        for (int i = _obstacles.Count - 1; i >= 0; i--)
        {
            _obstacles[i].Update(dt, speed);
            if (_obstacles[i].Y > _screen.Y + 80) _obstacles.RemoveAt(i);
        }
        for (int i = _flags.Count - 1; i >= 0; i--)
        {
            _flags[i].Update(dt, speed);
            if (_flags[i].Y > _screen.Y + 80) _flags.RemoveAt(i);
        }
        for (int i = _bumpers.Count - 1; i >= 0; i--)
        {
            _bumpers[i].Update(dt, speed);
            if (_bumpers[i].Y > _screen.Y + 80) _bumpers.RemoveAt(i);
        }
        for (int i = _bonusFlags.Count - 1; i >= 0; i--)
        {
            _bonusFlags[i].Update(dt, speed);
            if (_bonusFlags[i].Y > _screen.Y + 80) _bonusFlags.RemoveAt(i);
        }
    }

    private void CheckCollisions()
    {
        if (_player.IsJumping) return;

        Rectangle pb = _player.Bounds;

        if (!_road.IsOnRoad(pb)) { DoCrash(); return; }

        for (int i = _bumpers.Count - 1; i >= 0; i--)
        {
            if (!_bumpers[i].Bounds.Intersects(pb)) continue;
            _player.StartJump(_player.Speed);
            _sounds.PlayJump();
            _bumpers.RemoveAt(i);
            return;
        }

        for (int i = _obstacles.Count - 1; i >= 0; i--)
        {
            var obs = _obstacles[i];
            if (!obs.Bounds.Intersects(pb)) continue;
            if (obs.IsSolid) { DoCrash(); return; }
            else if (!_player.IsSliding)
            {
                _player.StartSlide();
                if (obs.Type == ObstacleType.Puddle)
                    _sounds.PlaySplash();
                else
                    _sounds.PlaySlide();
                _obstacles.RemoveAt(i);
            }
        }

        for (int i = _flags.Count - 1; i >= 0; i--)
        {
            if (_flags[i].GateBounds.Intersects(pb))
            {
                Score += 500;
                _sounds.PlayCheckpoint();
                CheckpointTimer = CheckpointTimeLimit;
                _flags.RemoveAt(i);
            }
        }

        for (int i = _bonusFlags.Count - 1; i >= 0; i--)
        {
            if (!_bonusFlags[i].Bounds.Intersects(pb)) continue;
            CollectBonusFlag((int)_bonusFlags[i].Tier);
            _bonusFlags.RemoveAt(i);
        }
    }

    private void CollectBonusFlag(int t)
    {
        Score += BonusFlag.Points[t];
        _flagCounts[t]++;
        if (_flagCounts[t] >= 5)
        {
            _flagCounts[t] = 0;
            Score     += BonusFlag.Bonuses[t];
            BonusText  = $"+{BonusFlag.Bonuses[t]:N0}  BONUS {BonusFlag.Names[t]}!";
            BonusColor = BonusColors[t];
            _bonusTimer = 2.5f;
            _sounds.PlayBonus();
        }
        else _sounds.PlayCollect();
    }

    private void DoCrash()
    {
        Lives--;
        Phase = GamePhase.Crashed;
        _crashTimer = 2.0f;
        _obstacles.Clear();
        _player.StartCrashAnimation();
        _sounds.StopEngine();
        _sounds.PlayCrash();
    }

    public void Render(DrawBatch db) => _renderer.Draw(db);
}
