using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace BuggyBoy.Audio;

public sealed class SoundManager : IDisposable
{
    private const float MaxSpeed = 620f;

    private readonly byte[] _engineWav;
    private readonly byte[] _crashWav;
    private readonly byte[] _slideWav;
    private readonly byte[] _splashWav;
    private readonly byte[] _tickWav;
    private readonly byte[] _checkpointWav;
    private readonly byte[] _collectWav;
    private readonly byte[] _jumpWav;
    private readonly byte[] _bonusWav;

    private WaveOutEvent?    _engineOut;
    private EngineProvider?  _engineProvider;
    private bool _engineRunning;

    public SoundManager()
    {
        _engineWav      = SoundGenerator.GenerateEngine();
        _crashWav       = SoundGenerator.GenerateCrash();
        _slideWav       = SoundGenerator.GenerateSlide();
        _splashWav      = SoundGenerator.GenerateSplash();
        _tickWav        = SoundGenerator.GenerateTick();
        _checkpointWav  = SoundGenerator.GenerateCheckpoint();
        _collectWav     = SoundGenerator.GenerateCollect();
        _jumpWav        = SoundGenerator.GenerateJump();
        _bonusWav       = SoundGenerator.GenerateBonus();
    }

    public void StartEngine()
    {
        if (_engineRunning) return;
        _engineOut?.Dispose();

        _engineProvider = new EngineProvider(_engineWav);
        _engineOut = new WaveOutEvent { DesiredLatency = 80 };
        _engineOut.Init(_engineProvider);
        _engineOut.Play();
        _engineRunning = true;
    }

    public void StopEngine()
    {
        _engineOut?.Stop();
        _engineRunning = false;
    }

    // Chiamare ogni frame con la velocità corrente del giocatore (0..620)
    public void UpdateEngineSpeed(float speed)
    {
        if (_engineProvider == null) return;
        // rate: 0.40 a idle → 2.20 a velocità massima
        _engineProvider.TargetRate = 0.40f + (speed / MaxSpeed) * 1.80f;
    }

    public void PlayCrash()      => PlayOneShot(_crashWav);
    public void PlaySlide()      => PlayOneShot(_slideWav);
    public void PlaySplash()     => PlayOneShot(_splashWav);
    public void PlayTick()       => PlayOneShot(_tickWav);
    public void PlayCheckpoint() => PlayOneShot(_checkpointWav);
    public void PlayCollect()    => PlayOneShot(_collectWav);
    public void PlayJump()       => PlayOneShot(_jumpWav);
    public void PlayBonus()      => PlayOneShot(_bonusWav);

    private static void PlayOneShot(byte[] wav)
    {
        var ms     = new MemoryStream(wav);
        var reader = new WaveFileReader(ms);
        var output = new WaveOutEvent { DesiredLatency = 80 };
        output.Init(reader);
        output.PlaybackStopped += (s, _) =>
        {
            ((WaveOutEvent)s!).Dispose();
            reader.Dispose();
            ms.Dispose();
        };
        output.Play();
    }

    public void Dispose()
    {
        StopEngine();
        _engineOut?.Dispose();
    }

    // ------------------------------------------------------------
    // Provider a rate variabile: legge il PCM con interpolazione
    // lineare, accelerando/rallentando la lettura in base a Rate.
    // Lo smorzamento interno evita salti bruschi di pitch.
    // ------------------------------------------------------------
    private sealed class EngineProvider : ISampleProvider
    {
        private readonly float[] _pcm;
        private double _readPos;

        // Smorzamento: costante di tempo ~0.2 s @ 22050 Hz
        private float _currentRate = 1f;
        private float _targetRate  = 1f;
        private const float Smooth = 1f / (22050f * 0.20f); // ≈ 0.000227

        public WaveFormat WaveFormat { get; } =
            WaveFormat.CreateIeeeFloatWaveFormat(22050, 1);

        public float TargetRate
        {
            set => _targetRate = Math.Clamp(value, 0.25f, 2.5f);
        }

        public EngineProvider(byte[] wav)
        {
            // Salta il header WAV (44 byte) e converte PCM 16-bit → float
            int count = (wav.Length - 44) / 2;
            _pcm = new float[count];
            for (int i = 0; i < count; i++)
                _pcm[i] = BitConverter.ToInt16(wav, 44 + i * 2) / 32768f;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int len = _pcm.Length;
            for (int i = 0; i < count; i++)
            {
                // Interpolazione lineare tra campioni adiacenti
                int   idx  = (int)_readPos;
                float frac = (float)(_readPos - idx);
                int   next = (idx + 1) % len;
                buffer[offset + i] = _pcm[idx] + (_pcm[next] - _pcm[idx]) * frac;

                // Aggiorna rate con smorzamento per evitare click
                _currentRate += (_targetRate - _currentRate) * Smooth;

                _readPos += _currentRate;
                if (_readPos >= len) _readPos -= len;
            }
            return count;
        }
    }
}
