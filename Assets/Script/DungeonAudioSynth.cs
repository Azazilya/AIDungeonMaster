using System;
using UnityEngine;

/// <summary>
/// Mesin Synthesizer & Komposisi Audio Dark-Gothic Prosedural (Zero-Dependency):
/// Menghasilkan musik latar (BGM) stereo berlapis (pipe organ, harpsichord petik, cello ostinato,
/// war taiko drum, brass boss, cathedral hall reverb sirkular bebas-klik) serta 35+ SFX foley
/// ber-filter (tebasan darah, pecahan kristal berkeping-keping, benturan batu/kayu/besi/tulang,
/// klik kelas musuh, tombol batu gothic, balik halaman buku, tempa Masterwork, dll).
/// </summary>
public static class DungeonAudioSynth
{
#if UNITY_WEBGL && !UNITY_EDITOR
    private const int BgmSampleRate = 16000;
#else
    private const int BgmSampleRate = 22050;
#endif
    private const int SfxSampleRate = 44100;

    #region Musical Pitch & DSP Helpers

    private static float MidiToFreq(float midi)
    {
        return 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
    }

    private static float NextNoise(ref uint state)
    {
        state = state * 1664525u + 1013904223u;
        return ((state >> 8) * (1f / 8388608f)) - 1f;
    }

    private static float SoftClip(float x, float drive = 1.0f)
    {
        float v = x * drive;
        return (float)Math.Tanh(v);
    }

    /// <summary>
    /// Filter low-pass satu kutub hangat untuk melenyapkan desis/buzz digital kasar.
    /// </summary>
    private static void ApplyLowPass(float[] data, int sampleRate, float cutoffHz)
    {
        float rc = 1f / (2f * Mathf.PI * Mathf.Max(40f, cutoffHz));
        float dt = 1f / sampleRate;
        float alpha = dt / (rc + dt);
        float prev = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            prev += alpha * (data[i] - prev);
            data[i] = prev;
        }
    }

    /// <summary>
    /// Menambahkan reverb katedral stereo melingkar (circular wrap) agar loop BGM 100% mulus tanpa klik!
    /// </summary>
    private static float[] ApplyCircularStereoReverb(float[] monoL, float[] monoR, int sampleRate, float wet = 0.30f)
    {
        int n = monoL.Length;
        float[] revL = new float[n];
        float[] revR = new float[n];

        int[] tapsL = { (int)(0.037f * sampleRate), (int)(0.073f * sampleRate), (int)(0.131f * sampleRate), (int)(0.217f * sampleRate), (int)(0.349f * sampleRate) };
        int[] tapsR = { (int)(0.043f * sampleRate), (int)(0.089f * sampleRate), (int)(0.149f * sampleRate), (int)(0.241f * sampleRate), (int)(0.379f * sampleRate) };
        float[] gains = { 0.42f, 0.32f, 0.24f, 0.17f, 0.11f };

        for (int i = 0; i < n; i++)
        {
            float accL = 0f;
            float accR = 0f;
            for (int t = 0; t < tapsL.Length; t++)
            {
                int idxL = (i - tapsL[t] + n) % n;
                int idxR = (i - tapsR[t] + n) % n;
                accL += (monoL[idxL] * 0.72f + monoR[idxL] * 0.28f) * gains[t];
                accR += (monoR[idxR] * 0.72f + monoL[idxR] * 0.28f) * gains[t];
            }
            revL[i] = accL;
            revR[i] = accR;
        }

        ApplyLowPass(revL, sampleRate, 2400f);
        ApplyLowPass(revR, sampleRate, 2400f);

        float[] interleaved = new float[n * 2];
        float dry = 1f - wet * 0.45f;
        for (int i = 0; i < n; i++)
        {
            interleaved[i * 2] = SoftClip((monoL[i] * dry + revL[i] * wet) * 0.88f, 1.05f);
            interleaved[i * 2 + 1] = SoftClip((monoR[i] * dry + revR[i] * wet) * 0.88f, 1.05f);
        }
        return interleaved;
    }

    private static void AddPluckedNote(float[] bufL, float[] bufR, int sampleRate, float startSec, float durSec, float freq, float amp, float pan, float brightness = 1f)
    {
        int n = bufL.Length;
        int startIdx = (int)(startSec * sampleRate);
        int len = (int)(durSec * sampleRate);
        float panL = Mathf.Cos((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float panR = Mathf.Sin((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float invSr = 1f / sampleRate;

        for (int i = 0; i < len; i++)
        {
            float t = i * invSr;
            float env = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * (2.6f / Mathf.Max(0.25f, durSec)));
            float h2Decay = Mathf.Exp(-t * 5.2f);
            float h3Decay = Mathf.Exp(-t * 9.5f);

            // Nada harpsichord / dark lute kaya harmonik namun halus di telinga
            float w = Mathf.Sin(2f * Mathf.PI * freq * t)
                    + 0.46f * brightness * h2Decay * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)
                    + 0.24f * brightness * h3Decay * Mathf.Sin(2f * Mathf.PI * freq * 3f * t)
                    + 0.11f * brightness * h3Decay * Mathf.Sin(2f * Mathf.PI * freq * 4f * t);

            float sample = w * env * amp * 0.55f;
            int idx = (startIdx + i) % n;
            bufL[idx] += sample * panL;
            bufR[idx] += sample * panR;
        }
    }

    private static void AddOrganPadNote(float[] bufL, float[] bufR, int sampleRate, float startSec, float durSec, float freq, float amp, float pan, float attackSec = 0.22f, float releaseSec = 0.35f)
    {
        int n = bufL.Length;
        int startIdx = (int)(startSec * sampleRate);
        int len = (int)(durSec * sampleRate);
        float panL = Mathf.Cos((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float panR = Mathf.Sin((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float invSr = 1f / sampleRate;

        for (int i = 0; i < len; i++)
        {
            float t = i * invSr;
            float env = 1f;
            if (t < attackSec) env = Mathf.SmoothStep(0f, 1f, t / attackSec);
            else if (t > durSec - releaseSec) env = Mathf.SmoothStep(1f, 0f, (t - (durSec - releaseSec)) / releaseSec);

            // Pipe organ / bowed cello dengan sedikit detune katedral
            float vib = 1f + 0.0025f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
            float w = Mathf.Sin(2f * Mathf.PI * freq * vib * t) * 0.62f
                    + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.24f
                    + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.10f
                    + Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.22f;

            float sample = w * env * amp * 0.55f;
            int idx = (startIdx + i) % n;
            bufL[idx] += sample * panL;
            bufR[idx] += sample * panR;
        }
    }

    private static void AddBrassStab(float[] bufL, float[] bufR, int sampleRate, float startSec, float durSec, float freq, float amp, float pan)
    {
        int n = bufL.Length;
        int startIdx = (int)(startSec * sampleRate);
        int len = (int)(durSec * sampleRate);
        float panL = Mathf.Cos((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float panR = Mathf.Sin((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float invSr = 1f / sampleRate;

        for (int i = 0; i < len; i++)
        {
            float t = i * invSr;
            float atk = Mathf.Clamp01(t / 0.055f);
            float rel = t > durSec - 0.12f ? Mathf.Clamp01((durSec - t) / 0.12f) : 1f;
            float env = atk * rel * (0.75f + 0.25f * Mathf.Exp(-t * 3.5f));

            // Harmonik brass perang (1..5) dengan saturasi hangat
            float w = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.58f
                    + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.34f
                    + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.22f
                    + Mathf.Sin(2f * Mathf.PI * freq * 4f * t) * 0.12f
                    + Mathf.Sin(2f * Mathf.PI * freq * 5f * t) * 0.06f;

            float sample = SoftClip(w * 1.4f) * env * amp * 0.48f;
            int idx = (startIdx + i) % n;
            bufL[idx] += sample * panL;
            bufR[idx] += sample * panR;
        }
    }

    private static void AddWarDrum(float[] bufL, float[] bufR, int sampleRate, float startSec, float amp, bool isHeavyBoom, ref uint rng)
    {
        int n = bufL.Length;
        int startIdx = (int)(startSec * sampleRate);
        float dur = isHeavyBoom ? 0.36f : 0.14f;
        int len = (int)(dur * sampleRate);
        float invSr = 1f / sampleRate;
        float lp = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = i * invSr;
            float p = t / dur;
            float freq = isHeavyBoom ? Mathf.Lerp(108f, 40f, Mathf.Pow(p, 0.55f)) : Mathf.Lerp(210f, 92f, p);
            float body = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * (isHeavyBoom ? 9.5f : 24f));

            float rawNoise = NextNoise(ref rng);
            lp += (isHeavyBoom ? 0.16f : 0.34f) * (rawNoise - lp);
            float skin = lp * Mathf.Exp(-t * (isHeavyBoom ? 28f : 42f)) * (isHeavyBoom ? 0.45f : 0.65f);

            float s = (body + skin) * amp;
            int idx = (startIdx + i) % n;
            bufL[idx] += s * 0.72f;
            bufR[idx] += s * 0.72f;
        }
    }

    private static void AddAnvilStrike(float[] bufL, float[] bufR, int sampleRate, float startSec, float amp, float pan)
    {
        int n = bufL.Length;
        int startIdx = (int)(startSec * sampleRate);
        float dur = 0.45f;
        int len = (int)(dur * sampleRate);
        float panL = Mathf.Cos((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float panR = Mathf.Sin((pan * 0.5f + 0.5f) * Mathf.PI * 0.5f);
        float invSr = 1f / sampleRate;

        for (int i = 0; i < len; i++)
        {
            float t = i * invSr;
            float env = Mathf.Exp(-t * 9.5f);
            // Inharmonic metallic partials (anvil clang)
            float w = Mathf.Sin(2f * Mathf.PI * 698f * t) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 1047f * t) * 0.35f
                    + Mathf.Sin(2f * Mathf.PI * 1621f * t) * 0.25f
                    + Mathf.Sin(2f * Mathf.PI * 2418f * t) * 0.16f;
            float s = w * env * amp;
            int idx = (startIdx + i) % n;
            bufL[idx] += s * panL;
            bufR[idx] += s * panR;
        }
    }

    #endregion

    #region 3 Full Dark-Gothic Stereo Musical BGM Loops

    /// <summary>
    /// BGM 1 — Main Menu: "Throne of the Obsidian Keep" (D Harmonic Minor, 75 BPM, 8 Bars = 25.6s Stereo Loop).
    /// Pipe organ katedral + arpeggio harpsichord gothic yang menghantui + choir pad stereo + genderang jauh.
    /// </summary>
    public static AudioClip CreateMainMenuBGM()
    {
        int sr = BgmSampleRate;
        float beat = 60f / 75f; // 0.80s per ketukan
        float totalDur = beat * 32f; // 8 bar x 4 ketukan = 25.6s
        int n = (int)(sr * totalDur);
        float[] L = new float[n];
        float[] R = new float[n];
        uint rng = 13371u;

        // Progresi akor 8 bar: Dm | Bb | Gm | A7 | Dm | C | Bb | A7
        int[][] chords =
        {
            new[] { 38, 50, 53, 57, 62 }, // Dm (D2, D3, F3, A3, D4)
            new[] { 34, 46, 50, 53, 58 }, // Bb
            new[] { 43, 50, 55, 58, 62 }, // Gm
            new[] { 33, 45, 49, 55, 57 }, // A7 (C# = 49!)
            new[] { 38, 50, 53, 57, 62 }, // Dm
            new[] { 36, 48, 52, 55, 60 }, // C
            new[] { 34, 46, 50, 53, 58 }, // Bb
            new[] { 33, 45, 49, 52, 57 }  // A7
        };

        // Melodi harpsichord/bell melankolis di atas akor
        int[] melodyTop =
        {
            69, 65, 62, 65,  // bar 1 (A4 F4 D4 F4)
            67, 65, 62, 58,  // bar 2 (G4 F4 D4 Bb3)
            67, 70, 69, 67,  // bar 3 (G4 Bb4 A4 G4)
            69, 64, 61, 64,  // bar 4 (A4 E4 C#4 E4)
            74, 72, 69, 65,  // bar 5 (D5 C5 A4 F4)
            72, 67, 64, 67,  // bar 6 (C5 G4 E4 G4)
            70, 69, 65, 62,  // bar 7 (Bb4 A4 F4 D4)
            64, 67, 69, 61   // bar 8 (E4 G4 A4 C#4 -> resolve back to D!)
        };

        for (int bar = 0; bar < 8; bar++)
        {
            float barStart = bar * 4f * beat;
            int[] ch = chords[bar];

            // 1. Pipe Organ / Cello Bass hangat di dasar akor
            AddOrganPadNote(L, R, sr, barStart, 4f * beat, MidiToFreq(ch[0]), 0.30f, 0f, 0.35f, 0.45f);
            AddOrganPadNote(L, R, sr, barStart, 4f * beat, MidiToFreq(ch[2]), 0.14f, -0.35f, 0.55f, 0.55f);
            AddOrganPadNote(L, R, sr, barStart, 4f * beat, MidiToFreq(ch[3]), 0.13f, 0.35f, 0.55f, 0.55f);

            // 2. Arpeggio Harpsichord Gothic 8th-note (pola naik-turun misterius)
            int[] arpOrder = { 1, 2, 3, 4, 3, 2, 3, 4 };
            for (int step = 0; step < 8; step++)
            {
                float tNote = barStart + step * 0.5f * beat;
                int midi = ch[arpOrder[step]];
                float pan = (step % 2 == 0) ? -0.28f : 0.28f;
                AddPluckedNote(L, R, sr, tNote, 1.15f, MidiToFreq(midi), 0.18f, pan, 0.85f);
            }

            // 3. Melodi utama lembut di ketukan 1, 2, 3, 4
            for (int b = 0; b < 4; b++)
            {
                float tMel = barStart + b * beat;
                int mNote = melodyTop[bar * 4 + b];
                AddPluckedNote(L, R, sr, tMel, 1.6f, MidiToFreq(mNote), 0.21f, 0.15f, 0.95f);
            }

            // 4. Genderang katedral jauh di ketukan 1 tiap 2 bar
            if (bar % 2 == 0)
            {
                AddWarDrum(L, R, sr, barStart, 0.28f, isHeavyBoom: true, ref rng);
            }
        }

        // Angin gua bawah tanah sangat halus
        float lpWind = 0f;
        for (int i = 0; i < n; i++)
        {
            float raw = NextNoise(ref rng);
            lpWind += 0.015f * (raw - lpWind);
            float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (i / (float)n) * 2f);
            L[i] += lpWind * 0.08f * swell;
            R[i] += lpWind * 0.08f * (1.3f - swell * 0.5f);
        }

        float[] stereo = ApplyCircularStereoReverb(L, R, sr, wet: 0.38f);
        AudioClip clip = AudioClip.Create("BGM_MainMenu_ObsidianKeep", n, 2, sr, false);
        clip.SetData(stereo, 0);
        return clip;
    }

    /// <summary>
    /// BGM 2 — Gameplay Wave: "March Against the Gate" (D Minor, 100 BPM, 8 Bars = 19.2s Stereo Loop).
    /// Ostinato string rendah yang taktis + ritme war frame drum + melodi harpsichord/bell gothic.
    /// </summary>
    public static AudioClip CreateGameplayBGM()
    {
        int sr = BgmSampleRate;
        float beat = 60f / 100f; // 0.60s per ketukan
        float totalDur = beat * 32f; // 8 bar x 4 ketukan = 19.2s
        int n = (int)(sr * totalDur);
        float[] L = new float[n];
        float[] R = new float[n];
        uint rng = 42421u;

        // Progresi pertahanan benteng: Dm | Dm | C | Bb | Gm | Dm | Eb | A7
        int[] rootNotes = { 38, 38, 36, 34, 43, 38, 39, 33 };
        int[][] triads =
        {
            new[] { 50, 53, 57, 62 }, // Dm
            new[] { 50, 53, 57, 65 }, // Dm (high F)
            new[] { 48, 52, 55, 60 }, // C
            new[] { 46, 50, 53, 58 }, // Bb
            new[] { 43, 50, 55, 58 }, // Gm
            new[] { 50, 53, 57, 62 }, // Dm
            new[] { 51, 55, 58, 63 }, // Eb (dark Neapolitan tension!)
            new[] { 45, 49, 55, 57 }  // A7 (resolves strongly to Dm!)
        };

        int[] leadPhrase =
        {
            62, 65, 69, 65,  // Dm
            70, 69, 65, 62,  // Dm
            67, 64, 60, 64,  // C
            65, 62, 58, 62,  // Bb
            67, 70, 69, 67,  // Gm
            69, 65, 62, 65,  // Dm
            67, 63, 58, 63,  // Eb
            64, 67, 69, 61   // A7
        };

        for (int bar = 0; bar < 8; bar++)
        {
            float barStart = bar * 4f * beat;
            int root = rootNotes[bar];
            int[] tri = triads[bar];

            // 1. Dark Atmospheric String Pad di latar
            AddOrganPadNote(L, R, sr, barStart, 4f * beat, MidiToFreq(root), 0.24f, 0f, 0.18f, 0.25f);
            AddOrganPadNote(L, R, sr, barStart, 4f * beat, MidiToFreq(tri[1]), 0.10f, -0.4f, 0.30f, 0.30f);

            // 2. Rhythmic Low Cello / Bass Ostinato (8th-note driving pulse)
            for (int e = 0; e < 8; e++)
            {
                float tOst = barStart + e * 0.5f * beat;
                int ostNote = (e == 0 || e == 3 || e == 6) ? root + 12 : (e == 4 ? tri[2] : root + 12);
                float accent = (e == 0 || e == 3 || e == 6) ? 0.24f : 0.14f;
                AddPluckedNote(L, R, sr, tOst, 0.42f, MidiToFreq(ostNote), accent, -0.22f, 0.65f);
            }

            // 3. Medieval Frame Drum / War Taiko Groove (boom - tap - boom-boom - tap)
            AddWarDrum(L, R, sr, barStart + 0.0f * beat, 0.34f, isHeavyBoom: true, ref rng);
            AddWarDrum(L, R, sr, barStart + 1.0f * beat, 0.22f, isHeavyBoom: false, ref rng);
            AddWarDrum(L, R, sr, barStart + 2.0f * beat, 0.28f, isHeavyBoom: true, ref rng);
            AddWarDrum(L, R, sr, barStart + 2.5f * beat, 0.22f, isHeavyBoom: true, ref rng);
            AddWarDrum(L, R, sr, barStart + 3.0f * beat, 0.24f, isHeavyBoom: false, ref rng);
            if (bar == 3 || bar == 7)
            {
                // Fill kecil di akhir 4 bar
                AddWarDrum(L, R, sr, barStart + 3.5f * beat, 0.24f, isHeavyBoom: false, ref rng);
            }

            // 4. Gothic Harpsichord Lead Motif (di bar 0,1,2,3,4,5,6,7)
            for (int b = 0; b < 4; b++)
            {
                float tMel = barStart + b * beat;
                int note = leadPhrase[bar * 4 + b];
                AddPluckedNote(L, R, sr, tMel, 0.92f, MidiToFreq(note), 0.20f, 0.26f, 0.95f);
                // Harmoni oktaf tipis di bar 4-7 agar terasa makin epik
                if (bar >= 4 && (b == 0 || b == 2))
                {
                    AddPluckedNote(L, R, sr, tMel, 0.85f, MidiToFreq(note - 12), 0.11f, -0.32f, 0.7f);
                }
            }
        }

        float[] stereo = ApplyCircularStereoReverb(L, R, sr, wet: 0.28f);
        AudioClip clip = AudioClip.Create("BGM_Gameplay_MarchAgainstGate", n, 2, sr, false);
        clip.SetData(stereo, 0);
        return clip;
    }

    /// <summary>
    /// BGM 3 — Boss Battle: "Siege of the Overlord" (D Phrygian Dominant, 128 BPM, 8 Bars = 15.0s Stereo Loop).
    /// Timpani double-time + hantaman anvil besi + low brass stabs mencekam + arpeggio organ gothic kencang!
    /// </summary>
    public static AudioClip CreateBossBGM()
    {
        int sr = BgmSampleRate;
        float beat = 60f / 128f; // 0.46875s per ketukan
        float totalDur = beat * 32f; // 8 bar x 4 ketukan = 15.0s tepat!
        int n = (int)(sr * totalDur);
        float[] L = new float[n];
        float[] R = new float[n];
        uint rng = 99991u;

        // Progresi Boss D Phrygian: D | Eb | F | Eb | D | C | Bb | A7
        int[] bossRoots = { 38, 39, 41, 39, 38, 36, 34, 33 };
        int[][] bossArps =
        {
            new[] { 50, 53, 57, 62 }, // Dm
            new[] { 51, 55, 58, 63 }, // Eb (menacing Phrygian II!)
            new[] { 53, 57, 60, 65 }, // F
            new[] { 51, 55, 58, 63 }, // Eb
            new[] { 50, 53, 57, 62 }, // Dm
            new[] { 48, 52, 55, 60 }, // C
            new[] { 46, 50, 53, 58 }, // Bb
            new[] { 45, 49, 55, 61 }  // A7 (sharp leading tone!)
        };

        for (int bar = 0; bar < 8; bar++)
        {
            float barStart = bar * 4f * beat;
            int root = bossRoots[bar];
            int[] arp = bossArps[bar];

            // 1. Menacing Dark Brass Stabs (ketukan 1, 2.5, 4)
            AddBrassStab(L, R, sr, barStart + 0.0f * beat, 1.35f * beat, MidiToFreq(root), 0.42f, -0.2f);
            AddBrassStab(L, R, sr, barStart + 0.0f * beat, 1.35f * beat, MidiToFreq(root + 7), 0.28f, 0.2f);
            AddBrassStab(L, R, sr, barStart + 2.0f * beat, 0.90f * beat, MidiToFreq(root + 12), 0.30f, 0.25f);
            AddBrassStab(L, R, sr, barStart + 3.0f * beat, 0.85f * beat, MidiToFreq(root), 0.34f, -0.25f);

            // 2. Relentless War Timpani + Anvil Strike
            for (int b = 0; b < 4; b++)
            {
                AddWarDrum(L, R, sr, barStart + b * beat, b == 0 ? 0.44f : 0.32f, isHeavyBoom: true, ref rng);
                AddWarDrum(L, R, sr, barStart + (b + 0.5f) * beat, 0.20f, isHeavyBoom: false, ref rng);
            }
            // Dentuman anvil logam di ketukan 2 dan 4!
            AddAnvilStrike(L, R, sr, barStart + 1.0f * beat, 0.14f, -0.45f);
            AddAnvilStrike(L, R, sr, barStart + 3.0f * beat, 0.16f, 0.45f);

            // 3. Urgent 16th-note / 8th-note Gothic Organ Arpeggio
            for (int s = 0; s < 8; s++)
            {
                float tArp = barStart + s * 0.5f * beat;
                int note = arp[s % 4] + (s >= 4 ? 12 : 0);
                float pan = (s % 2 == 0) ? -0.38f : 0.38f;
                AddPluckedNote(L, R, sr, tArp, 0.36f, MidiToFreq(note), 0.20f, pan, 1.15f);
            }

            // 4. Choir / Organ Drone Sub-Bass
            AddOrganPadNote(L, R, sr, barStart, 4f * beat, MidiToFreq(root), 0.22f, 0f, 0.08f, 0.12f);
        }

        float[] stereo = ApplyCircularStereoReverb(L, R, sr, wet: 0.24f);
        AudioClip clip = AudioClip.Create("BGM_Boss_SiegeOfOverlord", n, 2, sr, false);
        clip.SetData(stereo, 0);
        return clip;
    }

    #endregion

    #region Weapon Launch SFX (6 Distinctive Profiles)

    public static AudioClip CreateShootSFX(WeaponShootSoundType type)
    {
        switch (type)
        {
            case WeaponShootSoundType.ThrowHeavy: return SynthShootThrowHeavy();
            case WeaponShootSoundType.ThrowLight: return SynthShootThrowLight();
            case WeaponShootSoundType.Blade: return SynthShootBlade();
            case WeaponShootSoundType.Bow: return SynthShootBow();
            case WeaponShootSoundType.Crystal: return SynthShootCrystal();
            default: return SynthShootArcane();
        }
    }

    private static AudioClip SynthShootArcane()
    {
        int sr = SfxSampleRate;
        float dur = 0.16f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 101u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float freq = Mathf.Lerp(620f, 240f, Mathf.Pow(p, 0.7f));
            float env = Mathf.Sin(Mathf.Min(1f, p * 4f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - p, 1.8f);
            float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.50f
                       + Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.25f;
            float air = NextNoise(ref rng);
            lp += 0.18f * (air - lp);
            d[i] = (tone + lp * 0.45f) * env * 0.65f;
        }
        return MakeMonoClip("SFX_Shoot_Arcane", d, sr);
    }

    private static AudioClip SynthShootThrowHeavy()
    {
        int sr = SfxSampleRate;
        float dur = 0.19f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 102u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = Mathf.Sin(p * Mathf.PI) * (1f - p * 0.35f);
            float air = NextNoise(ref rng);
            float alpha = Mathf.Lerp(0.05f, 0.22f, Mathf.Sin(p * Mathf.PI));
            lp += alpha * (air - lp);
            float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(190f, 75f, p) * t) * Mathf.Exp(-t * 18f);
            d[i] = SoftClip((lp * 1.6f + body * 0.45f) * env, 1.2f) * 0.75f;
        }
        return MakeMonoClip("SFX_Shoot_ThrowHeavy", d, sr);
    }

    private static AudioClip SynthShootThrowLight()
    {
        int sr = SfxSampleRate;
        float dur = 0.11f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 103u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = Mathf.Sin(p * Mathf.PI);
            float air = NextNoise(ref rng);
            lp += 0.35f * (air - lp);
            float whip = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 1180f, p) * t) * 0.25f;
            d[i] = (lp * 1.1f + whip) * env * 0.62f;
        }
        return MakeMonoClip("SFX_Shoot_ThrowLight", d, sr);
    }

    private static AudioClip SynthShootBlade()
    {
        int sr = SfxSampleRate;
        float dur = 0.16f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 104u;
        float prev = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = Mathf.Pow(1f - p, 1.5f) * Mathf.Min(1f, t / 0.012f);
            // Shing baja tipis + sayatan angin
            float steel = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2100f, 3400f, p) * t) * 0.22f
                        + Mathf.Sin(2f * Mathf.PI * 1480f * t) * 0.18f;
            float noise = NextNoise(ref rng);
            float hp = noise - prev * 0.85f;
            prev = noise;
            d[i] = (steel * Mathf.Exp(-t * 16f) + hp * 0.55f) * env * 0.68f;
        }
        return MakeMonoClip("SFX_Shoot_Blade", d, sr);
    }

    private static AudioClip SynthShootBow()
    {
        int sr = SfxSampleRate;
        float dur = 0.18f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 105u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            // Petikan tali busur (twang 280->145Hz) + desingan anak panah
            float twangFreq = Mathf.Lerp(320f, 155f, Mathf.Pow(p, 0.45f));
            float twang = (Mathf.Sin(2f * Mathf.PI * twangFreq * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * twangFreq * 2f * t)) * Mathf.Exp(-t * 22f);
            float air = NextNoise(ref rng);
            lp += 0.28f * (air - lp);
            float zip = lp * Mathf.Sin(p * Mathf.PI) * 0.65f;
            d[i] = (twang * 0.70f + zip) * 0.72f;
        }
        return MakeMonoClip("SFX_Shoot_Bow", d, sr);
    }

    private static AudioClip SynthShootCrystal()
    {
        int sr = SfxSampleRate;
        float dur = 0.22f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 106u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = Mathf.Exp(-t * 14f) * Mathf.Min(1f, t / 0.006f);
            // Denting kristal prismatik (E6 + B6 + F#7)
            float chime = Mathf.Sin(2f * Mathf.PI * 1318f * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * 1975f * t) * 0.30f
                        + Mathf.Sin(2f * Mathf.PI * 2960f * t) * 0.16f;
            float air = NextNoise(ref rng);
            lp += 0.25f * (air - lp);
            d[i] = (chime * env + lp * Mathf.Sin(p * Mathf.PI) * 0.28f) * 0.65f;
        }
        return MakeMonoClip("SFX_Shoot_Crystal", d, sr);
    }

    #endregion

    #region Material Impact SFX (Blood Slash, Crystal Shatter, Stone, Wood, Metal, Bone, Arcane, Crit)

    public static AudioClip CreateHitSFX(WeaponHitSoundType type)
    {
        switch (type)
        {
            case WeaponHitSoundType.BloodSlash: return SynthHitBloodSlash();
            case WeaponHitSoundType.CrystalShatter: return SynthHitCrystalShatter();
            case WeaponHitSoundType.CrystalBlood: return SynthHitCrystalBlood();
            case WeaponHitSoundType.StoneCrack: return SynthHitStoneCrack();
            case WeaponHitSoundType.WoodSmash: return SynthHitWoodSmash();
            case WeaponHitSoundType.MetalClang: return SynthHitMetalClang();
            case WeaponHitSoundType.BoneCrack: return SynthHitBoneCrack();
            default: return SynthHitArcane();
        }
    }

    /// <summary>
    /// Suara tebasan daging & cipratan darah tajam (Pedang Melayang, Belati, Kapak, Cleaver, Sabit, Tombak).
    /// </summary>
    private static AudioClip SynthHitBloodSlash()
    {
        int sr = SfxSampleRate;
        float dur = 0.22f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 201u;
        float lpWet = 0f;
        float prev = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;

            // 1. Hentakan daging rendah (body thump)
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(155f, 48f, p) * t) * Mathf.Exp(-t * 24f) * 0.72f;

            // 2. Sayatan tajam di 50ms awal (razor cut high-pass)
            float raw = NextNoise(ref rng);
            float hp = raw - prev * 0.80f;
            prev = raw;
            float slice = hp * Mathf.Exp(-t * 36f) * 0.65f;

            // 3. Cipratan basah (wet splatter modulated band-pass noise)
            lpWet += 0.20f * (raw - lpWet);
            float wetMod = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 58f * t);
            float splatter = lpWet * wetMod * Mathf.Exp(-Mathf.Max(0f, t - 0.02f) * 16f) * 0.65f;

            d[i] = SoftClip(thump + slice + splatter, 1.3f) * 0.80f;
        }
        return MakeMonoClip("SFX_Hit_BloodSlash", d, sr);
    }

    /// <summary>
    /// Suara pecahan kristal / kaca berkeping-keping yang jernih & magis (Kristal, Bola Kristal, Obsidian).
    /// </summary>
    private static AudioClip SynthHitCrystalShatter()
    {
        int sr = SfxSampleRate;
        float dur = 0.36f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 202u;

        // 10 kepingan kaca/kristal dengan frekuensi tinggi inharmonic dan waktu jatuh sedikit berjenjang!
        float[] shardFreqs = { 2180f, 2790f, 3420f, 4120f, 4890f, 5420f, 3150f, 3860f, 4560f, 5980f };
        float[] shardDelays = { 0f, 0.005f, 0.014f, 0.026f, 0.040f, 0.058f, 0.075f, 0.095f, 0.120f, 0.150f };
        float[] shardAmps = { 0.42f, 0.38f, 0.36f, 0.32f, 0.28f, 0.24f, 0.22f, 0.18f, 0.15f, 0.12f };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;

            // Retakan awal tajam (crisp initial fracture burst)
            if (t < 0.045f)
            {
                float cr = NextNoise(ref rng) * Mathf.Exp(-t * 85f);
                sum += cr * 0.65f;
            }

            // Resonansi denting kepingan-kepingan kristal berjatuhan
            for (int k = 0; k < shardFreqs.Length; k++)
            {
                float dt = t - shardDelays[k];
                if (dt >= 0f)
                {
                    float env = Mathf.Exp(-dt * (16f + k * 1.4f));
                    sum += Mathf.Sin(2f * Mathf.PI * shardFreqs[k] * dt) * env * shardAmps[k];
                }
            }

            // Sub-impact ringan agar tetap terasa bertenaga
            sum += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(240f, 70f, t / dur) * t) * Mathf.Exp(-t * 32f) * 0.32f;

            d[i] = SoftClip(sum, 1.15f) * 0.78f;
        }
        return MakeMonoClip("SFX_Hit_CrystalShatter", d, sr);
    }

    /// <summary>
    /// Kombo Pedang Kristal & Tombak Aether: tebasan daging + pecahan kristal!
    /// </summary>
    private static AudioClip SynthHitCrystalBlood()
    {
        AudioClip blood = SynthHitBloodSlash();
        AudioClip crystal = SynthHitCrystalShatter();
        int n = Mathf.Max(blood.samples, crystal.samples);
        float[] b = new float[blood.samples];
        float[] c = new float[crystal.samples];
        blood.GetData(b, 0);
        crystal.GetData(c, 0);

        float[] mix = new float[n];
        for (int i = 0; i < n; i++)
        {
            float vb = i < b.Length ? b[i] * 0.72f : 0f;
            float vc = i < c.Length ? c[i] * 0.78f : 0f;
            mix[i] = SoftClip(vb + vc, 1.1f);
        }
        return MakeMonoClip("SFX_Hit_CrystalBlood", mix, SfxSampleRate);
    }

    private static AudioClip SynthHitStoneCrack()
    {
        int sr = SfxSampleRate;
        float dur = 0.22f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 203u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 52f, p) * t) * Mathf.Exp(-t * 20f) * 0.80f;
            float raw = NextNoise(ref rng);
            lp += 0.28f * (raw - lp);
            // Suara kerikil terpental di 40ms dan 90ms
            float pebble = (t > 0.04f ? Mathf.Exp(-(t - 0.04f) * 45f) * 0.40f : 0f)
                         + (t > 0.09f ? Mathf.Exp(-(t - 0.09f) * 50f) * 0.28f : 0f);
            float crunch = lp * (Mathf.Exp(-t * 34f) + pebble);
            d[i] = SoftClip(thud + crunch * 0.9f, 1.25f) * 0.80f;
        }
        return MakeMonoClip("SFX_Hit_StoneCrack", d, sr);
    }

    private static AudioClip SynthHitWoodSmash()
    {
        int sr = SfxSampleRate;
        float dur = 0.20f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 204u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Resonansi kayu berongga (~310 Hz & ~640 Hz) + patah serpihan
            float knock = (Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * 635f * t) * 0.35f) * Mathf.Exp(-t * 28f);
            float raw = NextNoise(ref rng);
            lp += 0.42f * (raw - lp);
            float snap = lp * Mathf.Exp(-t * 38f) * 0.75f;
            d[i] = SoftClip(knock + snap, 1.2f) * 0.78f;
        }
        return MakeMonoClip("SFX_Hit_WoodSmash", d, sr);
    }

    private static AudioClip SynthHitMetalClang()
    {
        int sr = SfxSampleRate;
        float dur = 0.32f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 205u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float ring = Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.42f
                       + Mathf.Sin(2f * Mathf.PI * 1340f * t) * 0.32f
                       + Mathf.Sin(2f * Mathf.PI * 2170f * t) * 0.22f
                       + Mathf.Sin(2f * Mathf.PI * 3410f * t) * 0.14f;
            float env = Mathf.Exp(-t * 11f);
            float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 55f, t / dur) * t) * Mathf.Exp(-t * 28f) * 0.60f;
            float spark = NextNoise(ref rng) * Mathf.Exp(-t * 60f) * 0.35f;
            d[i] = SoftClip(ring * env + punch + spark, 1.15f) * 0.76f;
        }
        return MakeMonoClip("SFX_Hit_MetalClang", d, sr);
    }

    private static AudioClip SynthHitBoneCrack()
    {
        int sr = SfxSampleRate;
        float dur = 0.18f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 206u;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Clack tulang kering (dua hentakan cepat ~780Hz & ~1180Hz)
            float clack1 = (Mathf.Sin(2f * Mathf.PI * 780f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1490f * t)) * Mathf.Exp(-t * 48f);
            float dt2 = t - 0.032f;
            float clack2 = dt2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 640f * dt2) + 0.45f * Mathf.Sin(2f * Mathf.PI * 1220f * dt2)) * Mathf.Exp(-dt2 * 42f) * 0.75f : 0f;
            float snap = NextNoise(ref rng) * Mathf.Exp(-t * 65f) * 0.45f;
            d[i] = SoftClip(clack1 + clack2 + snap, 1.2f) * 0.76f;
        }
        return MakeMonoClip("SFX_Hit_BoneCrack", d, sr);
    }

    private static AudioClip SynthHitArcane()
    {
        int sr = SfxSampleRate;
        float dur = 0.24f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 207u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 65f, p) * t) * Mathf.Exp(-t * 18f) * 0.65f;
            float shimmer = (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 1318f * t) * 0.25f) * Mathf.Exp(-t * 14f);
            float raw = NextNoise(ref rng);
            lp += 0.26f * (raw - lp);
            d[i] = SoftClip(sub + shimmer + lp * Mathf.Exp(-t * 20f) * 0.55f, 1.15f) * 0.74f;
        }
        return MakeMonoClip("SFX_Hit_Arcane", d, sr);
    }

    public static AudioClip CreateCritOverlaySFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.36f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 9.5f);
            // Denting baja emas + deep crit punch (D6 + A6 + F#7)
            float chime = Mathf.Sin(2f * Mathf.PI * 1174.6f * t) * 0.46f
                        + Mathf.Sin(2f * Mathf.PI * 1760.0f * t) * 0.34f
                        + Mathf.Sin(2f * Mathf.PI * 2349.3f * t) * 0.22f;
            float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 45f, t / dur) * t) * Mathf.Exp(-t * 26f) * 0.60f;
            d[i] = SoftClip(chime * env + punch, 1.15f) * 0.72f;
        }
        return MakeMonoClip("SFX_Hit_CritOverlay", d, sr);
    }

    #endregion

    #region Enemy Click & Death SFX

    public static AudioClip CreateEnemyClickSFX(EnemyArchetype archetype, bool isBoss)
    {
        if (isBoss) return SynthEnemyClickBoss();
        switch (archetype)
        {
            case EnemyArchetype.Rogue: return SynthEnemyClickRogue();
            case EnemyArchetype.Mage: return SynthEnemyClickMage();
            default: return SynthEnemyClickMelee();
        }
    }

    private static AudioClip SynthEnemyClickMelee()
    {
        int sr = SfxSampleRate;
        float dur = 0.24f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 301u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Clank pelat zirah + geraman pendek prajurit
            float armor = (Mathf.Sin(2f * Mathf.PI * 610f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 1120f * t) * 0.25f) * Mathf.Exp(-t * 28f);
            float fGrunt = Mathf.Lerp(145f, 108f, t / dur);
            float grunt = (Mathf.Sin(2f * Mathf.PI * fGrunt * t) + 0.55f * Mathf.Sin(2f * Mathf.PI * fGrunt * 2f * t)) * Mathf.Sin(Mathf.Min(1f, t / dur) * Mathf.PI) * 0.42f;
            lp += 0.14f * (NextNoise(ref rng) - lp);
            d[i] = SoftClip(armor + grunt + lp * 0.35f * Mathf.Exp(-t * 14f), 1.25f) * 0.72f;
        }
        return MakeMonoClip("SFX_EnemyClick_Melee", d, sr);
    }

    private static AudioClip SynthEnemyClickRogue()
    {
        int sr = SfxSampleRate;
        float dur = 0.20f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 302u;
        float prev = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Desing dua belati cepat + desir kulit
            float blade = (Mathf.Sin(2f * Mathf.PI * 2450f * t) * 0.28f + Mathf.Sin(2f * Mathf.PI * 3680f * t) * 0.20f) * Mathf.Exp(-t * 22f);
            float raw = NextNoise(ref rng);
            float hp = raw - prev * 0.85f;
            prev = raw;
            float leather = hp * Mathf.Sin((t / dur) * Mathf.PI) * 0.40f;
            d[i] = SoftClip(blade + leather, 1.1f) * 0.68f;
        }
        return MakeMonoClip("SFX_EnemyClick_Rogue", d, sr);
    }

    private static AudioClip SynthEnemyClickMage()
    {
        int sr = SfxSampleRate;
        float dur = 0.28f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Sin(Mathf.Min(1f, t / 0.04f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 10f);
            // Dengungan mistis kultis (D5 + Ab5 tritone eerie!)
            float w = Mathf.Sin(2f * Mathf.PI * 587.3f * t) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 830.6f * t) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * 1174.6f * t) * 0.20f;
            d[i] = w * env * 0.60f;
        }
        return MakeMonoClip("SFX_EnemyClick_Mage", d, sr);
    }

    private static AudioClip SynthEnemyClickBoss()
    {
        int sr = SfxSampleRate;
        float dur = 0.48f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 304u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = Mathf.Min(1f, t / 0.03f) * Mathf.Pow(1f - p, 1.4f);
            // Geraman berat berlapis baja + nada brass rendah mencekam
            float freq = Mathf.Lerp(92f, 64f, p);
            float growl = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.62f
                        + Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.36f
                        + Mathf.Sin(2f * Mathf.PI * freq * 2.02f * t) * 0.25f;
            lp += 0.10f * (NextNoise(ref rng) - lp);
            d[i] = SoftClip((growl + lp * 0.7f) * 1.4f) * env * 0.80f;
        }
        return MakeMonoClip("SFX_EnemyClick_Boss", d, sr);
    }

    public static AudioClip CreateEnemyDeathSFX(bool isBoss)
    {
        int sr = SfxSampleRate;
        float dur = isBoss ? 1.15f : 0.32f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = isBoss ? 306u : 305u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float raw = NextNoise(ref rng);
            lp += (isBoss ? 0.08f : 0.18f) * (raw - lp);

            if (isBoss)
            {
                // Gong katedral + raungan tumbang
                float gong = (Mathf.Sin(2f * Mathf.PI * 82.4f * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * 123.5f * t) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.22f) * Mathf.Exp(-t * 2.8f);
                float roar = lp * Mathf.Pow(1f - p, 1.3f) * 0.85f;
                d[i] = SoftClip(gong + roar, 1.3f) * 0.85f;
            }
            else
            {
                // Jiwa tercabut + jatuh ringan
                float soul = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(340f, 110f, p) * t) * Mathf.Exp(-t * 11f) * 0.45f;
                float puff = lp * Mathf.Sin(p * Mathf.PI) * 0.55f;
                d[i] = SoftClip(soul + puff, 1.1f) * 0.65f;
            }
        }
        return MakeMonoClip(isBoss ? "SFX_BossDeath" : "SFX_EnemyDeath", d, sr);
    }

    #endregion

    #region UI, Inventory, Crafting, & Atmosphere SFX

    public static AudioClip CreateUIHoverSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.032f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 401u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 120f);
            float tick = Mathf.Sin(2f * Mathf.PI * 980f * t) * 0.35f;
            lp += 0.35f * (NextNoise(ref rng) - lp);
            d[i] = (tick + lp * 0.35f) * env * 0.42f;
        }
        return MakeMonoClip("SFX_UI_Hover", d, sr);
    }

    public static AudioClip CreateUIButtonClickSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.075f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 402u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Klik batu gothic + kunci kuningan renyah (hangat, tidak nyaring menyakitkan)
            float stone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 130f, t / dur) * t) * Mathf.Exp(-t * 58f) * 0.68f;
            float latch = Mathf.Sin(2f * Mathf.PI * 1420f * t) * Mathf.Exp(-t * 95f) * 0.28f;
            lp += 0.30f * (NextNoise(ref rng) - lp);
            float tap = lp * Mathf.Exp(-t * 85f) * 0.38f;
            d[i] = SoftClip(stone + latch + tap, 1.1f) * 0.72f;
        }
        return MakeMonoClip("SFX_UI_Click", d, sr);
    }

    public static AudioClip CreateUILockedSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.22f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Dua hentakan gembok besi ("thunk-thunk")
            float b1 = (Mathf.Sin(2f * Mathf.PI * 180f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 265f * t)) * Mathf.Exp(-t * 36f);
            float dt2 = t - 0.085f;
            float b2 = dt2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 145f * dt2) + 0.4f * Mathf.Sin(2f * Mathf.PI * 210f * dt2)) * Mathf.Exp(-dt2 * 34f) : 0f;
            d[i] = SoftClip(b1 + b2, 1.2f) * 0.65f;
        }
        return MakeMonoClip("SFX_UI_Locked", d, sr);
    }

    public static AudioClip CreateUIPanelOpenSFX(bool isOpen)
    {
        int sr = SfxSampleRate;
        float dur = isOpen ? 0.22f : 0.16f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = isOpen ? 404u : 405u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = Mathf.Sin(p * Mathf.PI);
            float raw = NextNoise(ref rng);
            lp += (isOpen ? Mathf.Lerp(0.08f, 0.28f, p) : Mathf.Lerp(0.28f, 0.06f, p)) * (raw - lp);
            float wood = Mathf.Sin(2f * Mathf.PI * (isOpen ? Mathf.Lerp(180f, 310f, p) : Mathf.Lerp(280f, 130f, p)) * t) * env * 0.30f;
            d[i] = (lp * 1.25f + wood) * env * 0.65f;
        }
        return MakeMonoClip(isOpen ? "SFX_UI_PanelOpen" : "SFX_UI_PanelClose", d, sr);
    }

    public static AudioClip CreateUIPageTurnSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.20f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 406u;
        float lp = 0f;
        float prev = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            // Suara kertas perkamen dibalik halus (band-pass rustle)
            float raw = NextNoise(ref rng);
            lp += 0.32f * (raw - lp);
            float bp = lp - prev * 0.72f;
            prev = lp;
            float env = Mathf.Sin(p * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(p * Mathf.PI * 3f));
            d[i] = bp * env * 1.15f;
        }
        return MakeMonoClip("SFX_UI_PageTurn", d, sr);
    }

    public static AudioClip CreateUIItemDragSFX(bool isPlace, bool isEquipSlot)
    {
        int sr = SfxSampleRate;
        float dur = isEquipSlot ? 0.14f : 0.08f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = (uint)(isPlace ? (isEquipSlot ? 409 : 408) : 407);
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            if (!isPlace)
            {
                // Pickup ringan naik
                float s = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(320f, 560f, p) * t) * Mathf.Exp(-t * 48f);
                d[i] = s * 0.50f;
            }
            else if (isEquipSlot)
            {
                // Equip di Grid Crafting: clack + clink baja halus
                float thock = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 110f, p) * t) * Mathf.Exp(-t * 36f) * 0.60f;
                float clink = (Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.32f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.22f) * Mathf.Exp(-t * 22f);
                d[i] = SoftClip(thock + clink, 1.1f) * 0.68f;
            }
            else
            {
                // Drop di slot Storage: clack kayu/kulit padat
                float clack = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(340f, 140f, p) * t) * Mathf.Exp(-t * 50f) * 0.65f;
                lp += 0.25f * (NextNoise(ref rng) - lp);
                d[i] = (clack + lp * Mathf.Exp(-t * 65f) * 0.35f) * 0.62f;
            }
        }
        return MakeMonoClip(isEquipSlot ? "SFX_UI_Equip" : (isPlace ? "SFX_UI_Place" : "SFX_UI_Pickup"), d, sr);
    }

    public static AudioClip CreateUIAutoSortSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.28f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        float[] freqs = { 440f, 523.2f, 587.3f, 659.2f, 784.0f };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float dt = t - k * 0.042f;
                if (dt >= 0f)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * dt) * Mathf.Exp(-dt * 38f) * 0.42f;
                }
            }
            d[i] = SoftClip(sum, 1.05f) * 0.68f;
        }
        return MakeMonoClip("SFX_UI_AutoSort", d, sr);
    }

    public static AudioClip CreateUIRecycleSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.30f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 411u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float raw = NextNoise(ref rng);
            lp += 0.24f * (raw - lp);
            float crackle = Mathf.Abs(raw) > 0.88f ? raw * 0.6f : 0f;
            float fire = (lp * 1.1f + crackle) * Mathf.Sin(p * Mathf.PI);
            float drop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 75f, p) * t) * Mathf.Exp(-t * 16f) * 0.42f;
            d[i] = SoftClip(fire + drop, 1.2f) * 0.72f;
        }
        return MakeMonoClip("SFX_UI_Recycle", d, sr);
    }

    public static AudioClip CreateUIToggleSFX(bool turnedOn)
    {
        int sr = SfxSampleRate;
        float dur = 0.14f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        float f1 = turnedOn ? 523.2f : 659.2f;
        float f2 = turnedOn ? 784.0f : 440.0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float s1 = Mathf.Sin(2f * Mathf.PI * f1 * t) * Mathf.Exp(-t * 36f) * 0.50f;
            float dt2 = t - 0.045f;
            float s2 = dt2 > 0f ? Mathf.Sin(2f * Mathf.PI * f2 * dt2) * Mathf.Exp(-dt2 * 28f) * 0.55f : 0f;
            d[i] = (s1 + s2) * 0.68f;
        }
        return MakeMonoClip(turnedOn ? "SFX_UI_ToggleOn" : "SFX_UI_ToggleOff", d, sr);
    }

    public static AudioClip CreateMergeSFX(bool isMasterworkTier3)
    {
        int sr = SfxSampleRate;
        float dur = isMasterworkTier3 ? 1.15f : 0.72f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        // Nada harpa/lonceng tempa D-minor -> D-major heroic shimmer!
        float[] notes = isMasterworkTier3
            ? new[] { 293.66f, 440.00f, 587.33f, 739.99f, 880.00f, 1174.66f }
            : new[] { 293.66f, 440.00f, 587.33f, 880.00f };
        float step = isMasterworkTier3 ? 0.075f : 0.068f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;

            // 1. Dentuman anvil pandai besi di t = 0
            float anvil = (Mathf.Sin(2f * Mathf.PI * 698f * t) * 0.42f
                         + Mathf.Sin(2f * Mathf.PI * 1047f * t) * 0.30f
                         + Mathf.Sin(2f * Mathf.PI * 1650f * t) * 0.18f) * Mathf.Exp(-t * 14f);
            float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 48f, Mathf.Min(1f, t * 4f)) * t) * Mathf.Exp(-t * 18f) * 0.45f;
            sum += anvil + sub;

            // 2. Arpeggio kilau magis naik
            for (int k = 0; k < notes.Length; k++)
            {
                float dt = t - (0.04f + k * step);
                if (dt >= 0f)
                {
                    float env = Mathf.Exp(-dt * (isMasterworkTier3 ? 3.8f : 6.2f));
                    float tone = Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.42f
                               + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.16f;
                    sum += tone * env;
                }
            }

            d[i] = SoftClip(sum * 0.75f, 1.15f) * 0.85f;
        }
        return MakeMonoClip(isMasterworkTier3 ? "SFX_Merge_Masterwork" : "SFX_Merge_Tier2", d, sr);
    }

    public static AudioClip CreateCodexUnlockSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.65f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        float[] notes = { 587.33f, 880.00f, 1174.66f }; // D5 -> A5 -> D6

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float dt = t - k * 0.09f;
                if (dt >= 0f)
                {
                    float env = Mathf.Min(1f, dt / 0.01f) * Mathf.Exp(-dt * 5.2f);
                    sum += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.50f + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.18f) * env;
                }
            }
            d[i] = SoftClip(sum, 1.05f) * 0.72f;
        }
        return MakeMonoClip("SFX_CodexUnlock", d, sr);
    }

    public static AudioClip CreateLootDropSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.14f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float b1 = Mathf.Sin(2f * Mathf.PI * 1320f * t) * Mathf.Exp(-t * 45f) * 0.35f;
            float dt2 = t - 0.055f;
            float b2 = dt2 > 0f ? Mathf.Sin(2f * Mathf.PI * 1650f * dt2) * Mathf.Exp(-dt2 * 52f) * 0.22f : 0f;
            d[i] = (b1 + b2) * 0.65f;
        }
        return MakeMonoClip("SFX_LootDrop", d, sr);
    }

    public static AudioClip CreateLootCollectSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.24f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Dua nada kristal emas naik cepat (A5 -> E6)
            float n1 = Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 28f) * 0.50f;
            float dt2 = t - 0.055f;
            float n2 = dt2 > 0f ? (Mathf.Sin(2f * Mathf.PI * 1318.5f * dt2) * 0.52f + Mathf.Sin(2f * Mathf.PI * 2637f * dt2) * 0.16f) * Mathf.Exp(-dt2 * 16f) : 0f;
            d[i] = SoftClip(n1 + n2, 1.05f) * 0.72f;
        }
        return MakeMonoClip("SFX_LootCollect", d, sr);
    }

    public static AudioClip CreatePotionSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.68f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;

            // 1. Tutup gabus botol dicabut ("POP!")
            if (t < 0.07f)
            {
                float pt = t / 0.07f;
                sum += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 680f, pt) * t) * Mathf.Sin(pt * Mathf.PI) * 0.65f;
            }

            // 2. Tegukan cair halus + glissando harpa penyembuhan zamrud (F5 -> A5 -> C6 -> F6)
            float[] healNotes = { 698.46f, 880.00f, 1046.50f, 1396.91f };
            for (int k = 0; k < healNotes.Length; k++)
            {
                float dt = t - (0.09f + k * 0.075f);
                if (dt >= 0f)
                {
                    float env = Mathf.Min(1f, dt / 0.015f) * Mathf.Exp(-dt * 5.8f);
                    sum += (Mathf.Sin(2f * Mathf.PI * healNotes[k] * dt) * 0.40f
                          + Mathf.Sin(2f * Mathf.PI * healNotes[k] * 2f * dt) * 0.12f) * env;
                }
            }

            d[i] = SoftClip(sum, 1.05f) * 0.78f;
        }
        return MakeMonoClip("SFX_PotionDrink", d, sr);
    }

    public static AudioClip CreateGateHitSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.42f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 420u;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            // Hantaman kayu gerbang raksasa + gemerincing rantai besi
            float slam = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(82f, 32f, p) * t) * Mathf.Exp(-t * 8.5f) * 0.85f;
            float raw = NextNoise(ref rng);
            lp += 0.24f * (raw - lp);
            float woodCrack = lp * Mathf.Exp(-t * 16f) * 0.85f;
            float chain = (Mathf.Sin(2f * Mathf.PI * 1950f * t) + Mathf.Sin(2f * Mathf.PI * 2840f * t)) * Mathf.Exp(-Mathf.Max(0f, t - 0.03f) * 20f) * 0.14f;
            d[i] = SoftClip(slam + woodCrack + chain, 1.35f) * 0.85f;
        }
        return MakeMonoClip("SFX_GateHit", d, sr);
    }

    public static AudioClip CreateLowHpHeartbeatSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.55f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            // Lub-dub detak jantung dalam (55 Hz & 48 Hz)
            float lub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(64f, 40f, Mathf.Min(1f, t / 0.14f)) * t) * Mathf.Exp(-t * 18f) * 0.75f;
            float dt2 = t - 0.19f;
            float dub = dt2 > 0f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(56f, 36f, Mathf.Min(1f, dt2 / 0.16f)) * dt2) * Mathf.Exp(-dt2 * 16f) * 0.55f : 0f;
            d[i] = SoftClip(lub + dub, 1.15f) * 0.70f;
        }
        return MakeMonoClip("SFX_LowHpHeartbeat", d, sr);
    }

    public static AudioClip CreateWaveStartHornSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.85f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = p < 0.18f ? Mathf.SmoothStep(0f, 1f, p / 0.18f) : Mathf.Pow(1f - (p - 0.18f) / 0.82f, 1.25f);
            // Terompet panggilan wave (D3 -> A3)
            float f = t < 0.24f ? 146.83f : 220.00f;
            float horn = Mathf.Sin(2f * Mathf.PI * f * t) * 0.58f
                       + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.30f
                       + Mathf.Sin(2f * Mathf.PI * f * 3f * t) * 0.16f;
            d[i] = SoftClip(horn * 1.25f) * env * 0.68f;
        }
        return MakeMonoClip("SFX_WaveStartHorn", d, sr);
    }

    public static AudioClip CreateWaveClearChimeSFX()
    {
        int sr = SfxSampleRate;
        float dur = 0.85f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        float[] notes = { 440.00f, 587.33f, 739.99f, 880.00f }; // A4 D5 F#5 A5 (resolusi lega!)

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float dt = t - k * 0.085f;
                if (dt >= 0f)
                {
                    float env = Mathf.Min(1f, dt / 0.015f) * Mathf.Exp(-dt * 4.2f);
                    sum += (Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.14f) * env;
                }
            }
            d[i] = SoftClip(sum, 1.05f) * 0.72f;
        }
        return MakeMonoClip("SFX_WaveClear", d, sr);
    }

    public static AudioClip CreateBossHornSFX()
    {
        int sr = SfxSampleRate;
        float dur = 1.65f;
        int n = (int)(sr * dur);
        float[] d = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;
            float env = p < 0.20f ? Mathf.SmoothStep(0f, 1f, p / 0.20f)
                      : (p < 0.65f ? 1f : Mathf.Pow(1f - (p - 0.65f) / 0.35f, 1.4f));

            // Terompet perang maut multi-oktaf (D2 73.4Hz + A2 110Hz + Eb3 155.6Hz dissonant dread!)
            float vib = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
            float h = Mathf.Sin(2f * Mathf.PI * 73.42f * vib * t) * 0.60f
                    + Mathf.Sin(2f * Mathf.PI * 110.0f * vib * t) * 0.44f
                    + Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.34f
                    + Mathf.Sin(2f * Mathf.PI * 220.0f * t) * 0.22f
                    + Mathf.Sin(2f * Mathf.PI * 311.13f * t) * 0.10f;

            d[i] = SoftClip(h * 1.45f) * env * 0.85f;
        }
        return MakeMonoClip("SFX_BossHorn", d, sr);
    }

    public static AudioClip CreateDefeatSFX()
    {
        int sr = SfxSampleRate;
        float dur = 2.4f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        // Lonceng katedral duka turun (A3 -> F3 -> D3)
        float[] bellNotes = { 220.0f, 174.61f, 146.83f };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;

            // Gong duka rendah
            float gong = (Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * 87.31f * t) * 0.32f
                        + Mathf.Sin(2f * Mathf.PI * 110.0f * t) * 0.26f) * Mathf.Exp(-t * 1.4f);
            sum += gong;

            for (int k = 0; k < bellNotes.Length; k++)
            {
                float dt = t - k * 0.42f;
                if (dt >= 0f)
                {
                    float env = Mathf.Min(1f, dt / 0.012f) * Mathf.Exp(-dt * 2.4f);
                    sum += (Mathf.Sin(2f * Mathf.PI * bellNotes[k] * dt) * 0.38f
                          + Mathf.Sin(2f * Mathf.PI * bellNotes[k] * 2.0f * dt) * 0.16f
                          + Mathf.Sin(2f * Mathf.PI * bellNotes[k] * 2.4f * dt) * 0.08f) * env;
                }
            }

            d[i] = SoftClip(sum * 0.82f, 1.15f) * 0.85f;
        }
        return MakeMonoClip("SFX_Defeat", d, sr);
    }

    public static AudioClip CreateVictorySFX()
    {
        int sr = SfxSampleRate;
        float dur = 2.1f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        // Fanfare kemenangan megah (D4 -> F#4 -> A4 -> D5 chord!)
        float[] notes = { 293.66f, 369.99f, 440.00f, 587.33f };
        float[] starts = { 0.0f, 0.18f, 0.36f, 0.56f };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float sum = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float dt = t - starts[k];
                if (dt >= 0f)
                {
                    float decay = k == 3 ? 1.55f : 3.2f;
                    float env = Mathf.Min(1f, dt / 0.025f) * Mathf.Exp(-dt * decay);
                    float brass = Mathf.Sin(2f * Mathf.PI * notes[k] * dt) * 0.50f
                                + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * dt) * 0.26f
                                + Mathf.Sin(2f * Mathf.PI * notes[k] * 3f * dt) * 0.12f;
                    sum += brass * env;
                }
            }
            // Chord akhir D major penuh
            float dtFinal = t - 0.56f;
            if (dtFinal >= 0f)
            {
                float envF = Mathf.Min(1f, dtFinal / 0.04f) * Mathf.Exp(-dtFinal * 1.35f);
                sum += (Mathf.Sin(2f * Mathf.PI * 146.83f * dtFinal) * 0.35f
                      + Mathf.Sin(2f * Mathf.PI * 739.99f * dtFinal) * 0.22f
                      + Mathf.Sin(2f * Mathf.PI * 880.00f * dtFinal) * 0.20f) * envF;
            }
            d[i] = SoftClip(sum * 0.72f, 1.15f) * 0.85f;
        }
        return MakeMonoClip("SFX_Victory", d, sr);
    }

    /// <summary>
    /// Raungan batu Gargoyle + semburan api ungu dahsyat (Active Skill Gargoyle Breath)!
    /// </summary>
    public static AudioClip CreateGargoyleBreathSFX()
    {
        int sr = SfxSampleRate;
        float dur = 1.65f;
        int n = (int)(sr * dur);
        float[] d = new float[n];
        uint rng = 7771u;
        float lpFire = 0f;
        float lpBass = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float p = t / dur;

            // 1. Raungan Gargoyle awal (0.0 - 0.55s)
            float roar = 0f;
            if (t < 0.65f)
            {
                float rp = t / 0.65f;
                float rFreq = Mathf.Lerp(118f, 62f, rp) * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 24f * t));
                float rEnv = Mathf.Min(1f, rp * 6f) * Mathf.Pow(1f - rp, 1.3f);
                roar = (Mathf.Sin(2f * Mathf.PI * rFreq * t) * 0.6f
                      + Mathf.Sin(2f * Mathf.PI * rFreq * 1.5f * t) * 0.35f
                      + Mathf.Sin(2f * Mathf.PI * rFreq * 2.5f * t) * 0.20f) * rEnv;
            }

            // 2. Semburan api ungu deras (0.08 - 1.65s) dengan turbulensi bara
            float fireEnv = t < 0.12f ? Mathf.SmoothStep(0f, 1f, t / 0.12f)
                          : (t < 0.95f ? 1f : Mathf.Pow(1f - (t - 0.95f) / 0.70f, 1.4f));
            float raw = NextNoise(ref rng);
            float cutoffAlpha = Mathf.Lerp(0.28f, 0.12f, p);
            lpFire += cutoffAlpha * (raw - lpFire);
            lpBass += 0.05f * (raw - lpBass);
            float flutter = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 19f * t);
            float crackle = Mathf.Abs(raw) > 0.92f ? raw * 0.45f : 0f;
            float fire = (lpFire * 1.35f + lpBass * 1.5f + crackle) * flutter * fireEnv;

            // 3. Resonansi sihir ungu (D3 + A3 arcane hum)
            float arcane = (Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.14f + Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.10f) * fireEnv * Mathf.Exp(-t * 1.5f);

            d[i] = SoftClip((roar * 0.95f + fire * 0.85f + arcane) * 1.15f) * 0.88f;
        }
        return MakeMonoClip("SFX_GargoyleBreath", d, sr);
    }

    private static AudioClip MakeMonoClip(string clipName, float[] samples, int sampleRate)
    {
        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    #endregion
}
