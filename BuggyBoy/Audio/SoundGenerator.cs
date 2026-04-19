using System.Text;

namespace BuggyBoy.Audio;

public static class SoundGenerator
{
    private const int SampleRate = 22050;

    // Motore: impulsi di scarico a 30 Hz (4 cil., 4-tempi, ~900 RPM) + loop seamless
    public static byte[] GenerateEngine()
    {
        // frequenza di scoppio = RPM/60 * cilindri/2 = 900/60 * 4/2 = 30 Hz
        const float firingFreq  = 30f;
        const float exhaustFreq = 160f; // risonanza tromba di scarico

        int period = (int)Math.Round(SampleRate / firingFreq); // 735 campioni
        const int  cycles = 6;
        int total = period * cycles;

        var buf = new float[total];
        var rng = new Random(42);

        // Ogni scoppio: impulso breve con decadimento rapido (decay 120 → <0.2% dopo 1 periodo)
        for (int fire = 0; fire < cycles; fire++)
        {
            int start = fire * period;
            int len   = Math.Min(period, total - start);
            for (int k = 0; k < len; k++)
            {
                float t   = (float)k / SampleRate;
                float env = MathF.Exp(-t * 120f);
                // Componente armonica di scarico + colpo meccanico grave
                float puff = env * (
                    MathF.Sin(2 * MathF.PI * exhaustFreq       * t) * 0.70f +
                    MathF.Sin(2 * MathF.PI * exhaustFreq * 2f  * t) * 0.35f +
                    MathF.Sin(2 * MathF.PI * 70f               * t) * 0.55f
                );
                buf[start + k] += puff;
            }
        }

        // Ronzio continuo di base + minimo rumore meccanico
        for (int i = 0; i < total; i++)
        {
            float t = (float)i / SampleRate;
            buf[i] += MathF.Sin(2 * MathF.PI * firingFreq * t) * 0.18f;
            buf[i] += (float)(rng.NextDouble() * 2.0 - 1.0)    * 0.012f;
        }

        // Normalizzazione
        float peak = 0.001f;
        for (int i = 0; i < total; i++)
            if (MathF.Abs(buf[i]) > peak) peak = MathF.Abs(buf[i]);

        var samples = new short[total];
        for (int i = 0; i < total; i++)
            samples[i] = (short)(Math.Clamp(buf[i] / peak, -1f, 1f) * 13000);

        return BuildWav(samples);
    }

    // Crash: impatto pesante con crepitio legno/metallo e risonanza telaio
    public static byte[] GenerateCrash()
    {
        int total = (int)(SampleRate * 0.85f);
        var samples = new short[total];
        var rng = new Random(7);

        for (int i = 0; i < total; i++)
        {
            float ts = (float)i / SampleRate;

            // Tump grave iniziale (impatto)
            float thud =
                MathF.Sin(2 * MathF.PI * 42f  * ts) * MathF.Exp(-ts * 9f)  * 0.90f +
                MathF.Sin(2 * MathF.PI * 26f  * ts) * MathF.Exp(-ts * 6f)  * 0.60f;

            // Crepitio legno/metallo (rumore filtrato con attacco istantaneo)
            float noise  = (float)(rng.NextDouble() * 2.0 - 1.0);
            float crunch = noise * MathF.Exp(-ts * 5.5f) * MathF.Min(1f, ts * 120f);

            // Risonanza del telaio (frequenza media, decade veloce)
            float body = MathF.Sin(2 * MathF.PI * 115f * ts) * MathF.Exp(-ts * 14f) * 0.38f;

            // Scricchiolio finale (alta freq, brevissimo)
            float splinter = noise * MathF.Sin(2 * MathF.PI * 1800f * ts) * MathF.Exp(-ts * 22f) * 0.18f;

            float v = thud * 0.75f + crunch * 0.52f + body + splinter;
            samples[i] = (short)(Math.Clamp(v, -1f, 1f) * 30000);
        }

        return BuildWav(samples);
    }

    // Scivolata: stridio con vibrato (un solo Random riusato)
    public static byte[] GenerateSlide()
    {
        int total = (int)(SampleRate * 1.4f);
        var samples = new short[total];
        var rng = new Random(13);

        for (int i = 0; i < total; i++)
        {
            float t = (float)i / SampleRate;
            float env = MathF.Min(1f, MathF.Min(t * 6f, (1.4f - t) * 3f));
            float freq = 800f + MathF.Sin(t * 18f) * 130f + MathF.Sin(t * 7f) * 65f;
            float v = MathF.Sin(2 * MathF.PI * freq * t) * 0.7f;
            v += (float)(rng.NextDouble() * 2.0 - 1.0) * 0.07f; // leggero rumore
            samples[i] = (short)(Math.Clamp(v, -1f, 1f) * env * 24000);
        }

        return BuildWav(samples);
    }

    // Fanfara bonus combo: quattro note ascendenti C5-E5-G5-C6
    public static byte[] GenerateBonus()
    {
        float[] freqs    = { 523f, 659f, 784f, 1047f };
        float   noteDur  = 0.11f;
        int     noteLen  = (int)(SampleRate * noteDur);
        int     total    = noteLen * freqs.Length;
        var     samples  = new short[total];

        for (int n = 0; n < freqs.Length; n++)
        {
            int start = n * noteLen;
            for (int k = 0; k < noteLen; k++)
            {
                float t   = (float)k / SampleRate;
                float env = MathF.Min(1f, t * 35f) * MathF.Max(0f, 1f - t * 7f);
                float v   = MathF.Sin(2 * MathF.PI * freqs[n] * t) * 0.65f
                          + MathF.Sin(2 * MathF.PI * freqs[n] * 2f * t) * 0.22f;
                samples[start + k] = (short)(Math.Clamp(v, -1f, 1f) * env * 27000);
            }
        }

        return BuildWav(samples);
    }

    // Salto: glissando ascendente (whoosh)
    public static byte[] GenerateJump()
    {
        int total = (int)(SampleRate * 0.45f);
        var samples = new short[total];

        for (int i = 0; i < total; i++)
        {
            float t    = (float)i / SampleRate;
            float env  = MathF.Min(1f, (0.45f - t) * 6f);
            float freq = 250f + t * 2800f;                 // glissando 250 Hz → ~1500 Hz
            float v    = MathF.Sin(2 * MathF.PI * freq * t) * 0.65f;
            v         += MathF.Sin(2 * MathF.PI * freq * 2f * t) * 0.20f;
            samples[i] = (short)(Math.Clamp(v, -1f, 1f) * env * 24000);
        }

        return BuildWav(samples);
    }

    // Tick orologio: click secco breve
    public static byte[] GenerateTick()
    {
        int total = (int)(SampleRate * 0.055f);
        var samples = new short[total];
        var rng = new Random(55);

        for (int i = 0; i < total; i++)
        {
            float ts  = (float)i / SampleRate;
            float env = MathF.Exp(-ts * 90f);
            float v   = MathF.Sin(2 * MathF.PI * 1100f * ts) * 0.55f
                      + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
            samples[i] = (short)(Math.Clamp(v * env, -1f, 1f) * 26000);
        }

        return BuildWav(samples);
    }

    // Splash acqua: cavità d'aria discendente (blooop) + spray ad alta freq
    public static byte[] GenerateSplash()
    {
        int total = (int)(SampleRate * 0.50f);
        var samples = new short[total];
        var rng = new Random(99);

        // Fase di integrazione per pitch discendente
        double phase = 0.0;
        for (int i = 0; i < total; i++)
        {
            float ts = (float)i / SampleRate;

            // Cavità/bolla: frequenza scende esponenzialmente 800→230 Hz (blooop)
            float freq = 800f * MathF.Exp(-ts * 16f) + 230f;
            phase += freq / SampleRate;
            float bubble = (float)Math.Sin(2 * Math.PI * phase) * MathF.Exp(-ts * 9f);

            // Spray (rumore bianco leggero, decade veloce)
            float noise  = (float)(rng.NextDouble() * 2.0 - 1.0);
            float spray  = noise * MathF.Min(1f, ts * 80f) * MathF.Exp(-ts * 14f);

            // Goccioline (scintille ad alta frequenza)
            float droplet = noise * MathF.Sin(2 * MathF.PI * 2400f * ts)
                          * MathF.Exp(-ts * 28f);

            float v = bubble * 0.72f + spray * 0.38f + droplet * 0.18f;
            samples[i] = (short)(Math.Clamp(v, -1f, 1f) * 27000);
        }

        return BuildWav(samples);
    }

    // Checkpoint: fanfara rapida 3 note E5-A5-D6 con armoniche (effetto tromba)
    public static byte[] GenerateCheckpoint()
    {
        float[] freqs   = { 659f, 880f, 1175f };
        float   noteDur = 0.10f;
        int     noteLen = (int)(SampleRate * noteDur);
        int     total   = noteLen * freqs.Length;
        var     samples = new short[total];

        for (int n = 0; n < freqs.Length; n++)
        {
            int start = n * noteLen;
            for (int k = 0; k < noteLen; k++)
            {
                float t   = (float)k / SampleRate;
                float env = MathF.Min(1f, t * 55f) * MathF.Max(0f, 1f - t * 8f);
                float v   = MathF.Sin(2 * MathF.PI * freqs[n]       * t) * 0.58f
                          + MathF.Sin(2 * MathF.PI * freqs[n] * 2f  * t) * 0.26f
                          + MathF.Sin(2 * MathF.PI * freqs[n] * 3f  * t) * 0.11f;
                samples[start + k] = (short)(Math.Clamp(v, -1f, 1f) * env * 28000);
            }
        }

        return BuildWav(samples);
    }

    // Raccolta bandiera: due toni ascendenti
    public static byte[] GenerateCollect()
    {
        int total = (int)(SampleRate * 0.2f);
        var samples = new short[total];

        for (int i = 0; i < total; i++)
        {
            float t = (float)i / SampleRate;
            float freq = t < 0.1f ? 880f : 1320f;
            float env = MathF.Min(1f, (0.2f - t) * 16f);
            samples[i] = (short)(MathF.Sin(2 * MathF.PI * freq * t) * env * 26000);
        }

        return BuildWav(samples);
    }

    private static byte[] BuildWav(short[] samples)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);

        int dataSize = samples.Length * 2;

        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + dataSize);
        bw.Write(Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1);           // PCM
        bw.Write((short)1);           // mono
        bw.Write(SampleRate);
        bw.Write(SampleRate * 2);     // byte rate
        bw.Write((short)2);           // block align
        bw.Write((short)16);          // bit depth
        bw.Write(Encoding.ASCII.GetBytes("data"));
        bw.Write(dataSize);

        foreach (short s in samples) bw.Write(s);

        return ms.ToArray();
    }
}
