using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Todos los sonidos del juego se generan por código (síntesis sencilla), así no dependemos de
/// assets de terceros. Los efectos se reproducen en 3D (audio espacial) con un POOL de AudioSources
/// que se reutilizan en vez de crear y destruir objetos en cada golpe.
/// </summary>
public static class GameAudio
{
    public enum Sfx { Hit, Putt, Cup, Splash, Bounce, Door, Click, Pickup, Chime, Penalty, Sip, Pour, Grind, Sit, Trash, Bell, Register, TvOn }
    public enum Loop { Water, Birds, MusicA, MusicB, BarChatter, Engine, TvCrowd }

    const int Rate = 22050;
    const int PoolSize = 12;

    static readonly Dictionary<Sfx, AudioClip> sfxClips = new Dictionary<Sfx, AudioClip>();
    static readonly Dictionary<Loop, AudioClip> loopClips = new Dictionary<Loop, AudioClip>();
    static AudioSource[] pool;
    static int next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        sfxClips.Clear();
        loopClips.Clear();
        pool = null;
        next = 0;
    }

    // ---------- API ----------

    public static void Play(Sfx sfx, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        EnsurePool();
        AudioSource src = pool[next];
        next = (next + 1) % pool.Length;
        src.transform.position = position;
        src.pitch = pitch * Random.Range(0.95f, 1.05f);
        src.volume = volume;
        src.clip = Get(sfx);
        src.Play();
    }

    /// <summary>Sonido no espacial (interfaz).</summary>
    public static void PlayUI(Sfx sfx, float volume = 0.6f)
    {
        Camera cam = Camera.main;
        Play(sfx, cam != null ? cam.transform.position : Vector3.zero, volume);
    }

    public static AudioClip Get(Sfx sfx)
    {
        if (!sfxClips.TryGetValue(sfx, out AudioClip clip))
        {
            clip = BuildSfx(sfx);
            sfxClips[sfx] = clip;
        }
        return clip;
    }

    public static AudioClip Get(Loop loop)
    {
        if (!loopClips.TryGetValue(loop, out AudioClip clip))
        {
            clip = BuildLoop(loop);
            loopClips[loop] = clip;
        }
        return clip;
    }

    static void EnsurePool()
    {
        if (pool != null && pool[0] != null) return;
        var root = new GameObject("AudioPool");
        Object.DontDestroyOnLoad(root);
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("Sfx_" + i);
            go.transform.SetParent(root.transform);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;               // 3D
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = 60f;
            s.dopplerLevel = 0f;
            pool[i] = s;
        }
    }

    // ---------- Síntesis ----------

    static System.Random rng = new System.Random(7);
    static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

    static AudioClip Make(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

    static AudioClip BuildSfx(Sfx sfx)
    {
        float[] d;
        switch (sfx)
        {
            case Sfx.Hit: // "clac" seco + golpe grave
                d = Buffer(0.25f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = Noise() * Mathf.Exp(-t * 90f) * 0.9f
                         + Mathf.Sin(2 * Mathf.PI * 180f * t) * Mathf.Exp(-t * 30f) * 0.6f;
                }
                return Make("hit", d);
            case Sfx.Putt:
                d = Buffer(0.15f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = Mathf.Sin(2 * Mathf.PI * 900f * t) * Mathf.Exp(-t * 60f) * 0.5f + Noise() * Mathf.Exp(-t * 200f) * 0.3f;
                }
                return Make("putt", d);
            case Sfx.Cup: // la bola cae en el hoyo: varios "tocs"
                d = Buffer(0.6f);
                foreach (float start in new[] { 0f, 0.09f, 0.16f, 0.21f })
                {
                    int s0 = (int)(start * Rate);
                    for (int i = s0; i < d.Length; i++)
                    {
                        float t = (i - s0) / (float)Rate;
                        d[i] += Mathf.Sin(2 * Mathf.PI * (520f + start * 400f) * t) * Mathf.Exp(-t * 35f) * 0.45f;
                    }
                }
                return Make("cup", d);
            case Sfx.Splash:
                d = Buffer(0.9f);
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    lp = Mathf.Lerp(lp, Noise(), 0.25f);
                    d[i] = lp * Mathf.Exp(-t * 5f) * Mathf.Clamp01(t * 60f) * 1.4f;
                }
                return Make("splash", d);
            case Sfx.Bounce:
                d = Buffer(0.1f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = Mathf.Sin(2 * Mathf.PI * 120f * t) * Mathf.Exp(-t * 50f) * 0.7f;
                }
                return Make("bounce", d);
            case Sfx.Door: // chirrido: ruido filtrado con barrido
                d = Buffer(0.5f);
                float phase = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    phase += 2 * Mathf.PI * (300f + 250f * Mathf.Sin(t * 9f)) / Rate;
                    d[i] = (Mathf.Sin(phase) * 0.2f + Noise() * 0.05f) * Mathf.Sin(Mathf.PI * t / 0.5f);
                }
                return Make("door", d);
            case Sfx.Click:
                d = Buffer(0.05f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = Noise() * Mathf.Exp(-t * 300f) * 0.8f;
                }
                return Make("click", d);
            case Sfx.Pickup:
                d = Buffer(0.12f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(400f, 800f, t / 0.12f) * t) * Mathf.Exp(-t * 25f) * 0.35f;
                }
                return Make("pickup", d);
            case Sfx.Chime: // arpegio alegre (hoyo conseguido, misión...)
                d = Buffer(1.2f);
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int n = 0; n < notes.Length; n++)
                {
                    int s0 = (int)(n * 0.1f * Rate);
                    for (int i = s0; i < d.Length; i++)
                    {
                        float t = (i - s0) / (float)Rate;
                        d[i] += Mathf.Sin(2 * Mathf.PI * notes[n] * t) * Mathf.Exp(-t * 3f) * 0.18f;
                    }
                }
                return Make("chime", d);
            case Sfx.Sip: // trago: dos "glups" graves con un poco de aire
                d = Buffer(0.45f);
                for (int g = 0; g < 2; g++)
                {
                    int s0 = (int)((0.05f + g * 0.2f) * Rate);
                    float ph = 0f;
                    for (int i = s0; i < d.Length; i++)
                    {
                        float t = (i - s0) / (float)Rate;
                        ph += 2 * Mathf.PI * Mathf.Lerp(260f, 140f, Mathf.Clamp01(t / 0.08f)) / Rate;
                        d[i] += Mathf.Sin(ph) * Mathf.Exp(-t * 28f) * 0.5f + Noise() * Mathf.Exp(-t * 60f) * 0.05f;
                    }
                }
                return Make("sip", d);
            case Sfx.Pour: // chorro de líquido en un vaso: ruido filtrado que sube de tono al llenarse
            {
                d = Buffer(1.6f);
                float l1 = 0f, l2 = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float a = Mathf.Lerp(0.12f, 0.35f, t / 1.6f);
                    l1 = Mathf.Lerp(l1, Noise(), a);
                    l2 = Mathf.Lerp(l2, l1, a);
                    float env = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1.6f - t) * 6f);
                    d[i] = (l1 - l2) * env * 1.6f * (0.8f + 0.2f * Mathf.Sin(t * 70f));
                }
                return Make("pour", d);
            }
            case Sfx.Grind: // cafetera: molinillo (zumbido con armónicos) + vapor
            {
                d = Buffer(2.2f);
                float l1 = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float motor = t < 1.1f ? (Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 95f * t)) * 0.12f + Mathf.Sin(2 * Mathf.PI * 190f * t) * 0.1f) * (0.7f + 0.3f * Noise()) : 0f;
                    l1 = Mathf.Lerp(l1, Noise(), 0.6f);
                    float steam = t > 1.0f ? (Noise() - l1) * 0.22f * Mathf.Clamp01((t - 1f) * 5f) : 0f;
                    float env = Mathf.Clamp01(t * 20f) * Mathf.Clamp01((2.2f - t) * 5f);
                    d[i] = (motor + steam) * env;
                }
                return Make("grind", d);
            }
            case Sfx.Sit: // crujido de silla
                d = Buffer(0.35f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float tick = (i % (int)(Rate * Mathf.Lerp(0.012f, 0.03f, t / 0.35f)) < 30) ? 1f : 0f;
                    d[i] = (Noise() * 0.25f * tick + Mathf.Sin(2 * Mathf.PI * 90f * t) * 0.35f * Mathf.Exp(-t * 18f)) * Mathf.Exp(-t * 6f);
                }
                return Make("sit", d);
            case Sfx.Trash: // lata contra el fondo de la papelera
                d = Buffer(0.5f);
                foreach (float f in new[] { 1180f, 1870f, 2630f, 3410f })
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        d[i] += Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * (8f + f / 200f)) * 0.09f;
                    }
                for (int i = 0; i < d.Length; i++) d[i] += Noise() * Mathf.Exp(-i / (float)Rate * 80f) * 0.4f;
                return Make("trash", d);
            case Sfx.Bell: // timbre de recepción: campana metálica (parciales no armónicos)
                d = Buffer(1.4f);
                foreach (var p in new[] { new Vector2(2093f, 0.25f), new Vector2(5653f, 0.12f), new Vector2(3380f, 0.08f), new Vector2(7100f, 0.04f) })
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        d[i] += Mathf.Sin(2 * Mathf.PI * p.x * t) * Mathf.Exp(-t * (2.5f + p.x / 2500f)) * p.y;
                    }
                return Make("bell", d);
            case Sfx.Register: // caja registradora: cajón + "ding"
                d = Buffer(0.9f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    float drawer = t < 0.25f ? Noise() * 0.3f * Mathf.Sin(Mathf.PI * t / 0.25f) * (0.5f + 0.5f * Mathf.Sin(t * 400f)) : 0f;
                    float ding = t > 0.2f ? Mathf.Sin(2 * Mathf.PI * 1568f * (t - 0.2f)) * Mathf.Exp(-(t - 0.2f) * 6f) * 0.25f : 0f;
                    d[i] = drawer + ding;
                }
                return Make("register", d);
            case Sfx.TvOn: // "zap" de la tele al encenderse/cambiar de canal
                d = Buffer(0.25f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = (Noise() * 0.35f + Mathf.Sin(2 * Mathf.PI * 15700f * t) * 0.05f) * Mathf.Exp(-t * 18f);
                }
                return Make("tv_on", d);
            default: // Penalty: zumbido grave
                d = Buffer(0.5f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = (Mathf.Sin(2 * Mathf.PI * 110f * t) + 0.5f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 55f * t))) * 0.18f * Mathf.Exp(-t * 4f);
                }
                return Make("penalty", d);
        }
    }

    static AudioClip BuildLoop(Loop loop)
    {
        float[] d;
        switch (loop)
        {
            case Loop.Water: // agua de la fuente: ruido rosa aproximado con modulación lenta
            {
                d = Buffer(4f);
                float b0 = 0, b1 = 0, b2 = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float w = Noise();
                    b0 = 0.99765f * b0 + w * 0.0990460f;
                    b1 = 0.96300f * b1 + w * 0.2965164f;
                    b2 = 0.57000f * b2 + w * 1.0526913f;
                    float t = i / (float)Rate;
                    float mod = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * t * 0.5f);
                    d[i] = (b0 + b1 + b2 + w * 0.1848f) * 0.08f * mod;
                }
                d = Crossfade(d, 0.3f);
                return Make("water_loop", d);
            }
            case Loop.Birds:
            {
                d = Buffer(8f);
                var r = new System.Random(3);
                for (int k = 0; k < 14; k++)
                {
                    float start = (float)r.NextDouble() * 7.4f;
                    float f0 = 2200f + (float)r.NextDouble() * 1800f;
                    int s0 = (int)(start * Rate);
                    int len = (int)(0.18f * Rate);
                    float ph = 0f;
                    for (int i = 0; i < len && s0 + i < d.Length; i++)
                    {
                        float t = i / (float)Rate;
                        ph += 2 * Mathf.PI * (f0 + 900f * Mathf.Sin(t * 70f)) / Rate;
                        d[s0 + i] += Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * t / 0.18f) * 0.12f;
                    }
                }
                return Make("birds_loop", d);
            }
            case Loop.BarChatter: // murmullo de gente en el bar
            {
                d = Buffer(6f);
                float lp1 = 0, lp2 = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    lp1 = Mathf.Lerp(lp1, Noise(), 0.08f);
                    lp2 = Mathf.Lerp(lp2, lp1, 0.3f);
                    float syll = 0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * (3.1f + Mathf.Sin(t * 0.7f)) * t);
                    d[i] = lp2 * syll * 0.5f;
                }
                d = Crossfade(d, 0.4f);
                return Make("bar_loop", d);
            }
            case Loop.Engine: // motor eléctrico del carrito: zumbido agudo con algo de ruido
            {
                d = Buffer(2f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[i] = Mathf.Sin(2 * Mathf.PI * 220f * t) * 0.12f + Mathf.Sin(2 * Mathf.PI * 440f * t) * 0.06f
                         + Mathf.Sin(2 * Mathf.PI * 660f * t) * 0.03f + Noise() * 0.03f;
                }
                return Make("engine_loop", d); // 220 Hz cabe entero en 2 s: no hace falta fundido
            }
            case Loop.TvCrowd: // retransmisión: público lejano + "comentarista" (sílabas en tono de voz)
            {
                d = Buffer(6f);
                float l1 = 0f, l2 = 0f, ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    l1 = Mathf.Lerp(l1, Noise(), 0.15f);
                    l2 = Mathf.Lerp(l2, l1, 0.2f);
                    float crowd = l2 * 0.35f * (0.7f + 0.3f * Mathf.Sin(t * 0.9f));
                    float talk = Mathf.Repeat(t, 3f) < 1.8f ? Mathf.Max(0f, Mathf.Sin(2 * Mathf.PI * 4.3f * t)) : 0f;
                    ph += 2 * Mathf.PI * (125f + 25f * Mathf.Sin(t * 2.3f)) / Rate;
                    float voice = (Mathf.Sin(ph) + 0.5f * Mathf.Sin(2 * ph) + 0.3f * Mathf.Sin(3 * ph)) * talk * 0.08f;
                    d[i] = crowd + voice;
                }
                d = Crossfade(d, 0.4f);
                return Make("tv_loop", d);
            }
            default: // dos canciones sencillas para la gramola (I-vi-IV-V)
            {
                bool b = loop == Loop.MusicB;
                float bpm = b ? 96f : 120f;
                float beat = 60f / bpm;
                int bars = 8;
                d = Buffer(bars * 4 * beat);
                float[][] chords = b
                    ? new[] { new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f }, new[] { 196f, 246.94f, 293.66f }, new[] { 164.81f, 207.65f, 246.94f } }
                    : new[] { new[] { 261.63f, 329.63f, 392f }, new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f }, new[] { 196f, 246.94f, 293.66f } };
                for (int bar = 0; bar < bars; bar++)
                {
                    float[] ch = chords[bar % 4];
                    for (int step = 0; step < 8; step++)
                    {
                        float noteStart = (bar * 4 + step * 0.5f) * beat;
                        float f = ch[step % 3] * (step >= 4 ? 2f : 1f);
                        int s0 = (int)(noteStart * Rate);
                        int len = (int)(beat * 0.5f * Rate);
                        for (int i = 0; i < len && s0 + i < d.Length; i++)
                        {
                            float t = i / (float)Rate;
                            float env = Mathf.Exp(-t * (b ? 5f : 7f));
                            d[s0 + i] += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * f * t)) * env * 0.12f;
                        }
                        // bajo en cada negra
                        if (step % 2 == 0)
                        {
                            for (int i = 0; i < len && s0 + i < d.Length; i++)
                            {
                                float t = i / (float)Rate;
                                d[s0 + i] += Mathf.Sin(2 * Mathf.PI * ch[0] * 0.5f * t) * Mathf.Exp(-t * 4f) * 0.15f;
                            }
                        }
                    }
                }
                return Make(b ? "music_b" : "music_a", d);
            }
        }
    }

    /// <summary>Funde el final con el principio para que el bucle no haga "clic".</summary>
    static float[] Crossfade(float[] d, float seconds)
    {
        int n = Mathf.Min(d.Length / 2, (int)(seconds * Rate));
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n;
            int j = d.Length - n + i;
            d[i] = d[i] * a + d[j] * (1f - a);
        }
        System.Array.Resize(ref d, d.Length - n);
        return d;
    }
}
