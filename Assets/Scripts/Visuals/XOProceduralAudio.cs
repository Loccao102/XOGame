using System.Collections.Generic;
using UnityEngine;

namespace XOPlayable.Visuals
{
    /// <summary>
    /// 44.1 kHz acoustic-modeled audio synthesizer:
    /// - BGM: 19.2-second Classical Felt Piano, Harp Arpeggio &amp; Warm Cello/Strings chamber serenade (no drums).
    /// - SFX: Warm wooden Gomoku stone placement, soft harp chimes, and gentle tactile UI cues.
    /// </summary>
    internal static class XOProceduralAudio
    {
        private const int SampleRate = 44100;
        private static readonly Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();

        internal static AudioClip GetSound(string key)
        {
            if (_audioClips.TryGetValue(key, out AudioClip clip) && clip != null)
                return clip;

            clip = key switch
            {
                "place_x"   => CreateWoodenStoneTap("place_x", 523.25f, 0.16f, 0.76f),
                "place_o"   => CreateWoodenStoneTap("place_o", 440.00f, 0.16f, 0.74f),
                "click"     => CreateSoftWoodClick("click", 640f, 380f, 0.048f, 0.58f),
                "undo"      => CreatePianoNotes("undo", new float[] { 587.33f, 493.88f, 392.00f }, 0.095f, 0.68f),
                "hint"      => CreatePianoNotes("hint", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.095f, 0.72f),
                "win"       => CreatePianoFanfare("win", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.13f, 0.82f),
                "lose"      => CreatePianoNotes("lose", new float[] { 392.00f, 349.23f, 329.63f, 261.63f }, 0.16f, 0.68f),
                "reward"    => CreatePianoFanfare("reward", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.10f, 0.78f),
                "bomb"      => CreateExplosion("bomb", 0.34f, 0.82f),
                "freeze"    => CreatePianoNotes("freeze", new float[] { 880.0f, 1174.66f, 1318.5f, 1760.0f }, 0.08f, 0.70f),
                "swap"      => CreatePianoNotes("swap", new float[] { 440.0f, 587.33f, 659.25f, 880.0f }, 0.075f, 0.70f),
                "lightning" => CreateZap("lightning", 0.22f, 0.76f),
                "callout"   => CreatePianoFanfare("callout", new float[] { 587.33f, 783.99f, 987.77f, 1174.66f }, 0.085f, 0.74f),
                "bot_chat"  => CreatePianoNotes("bot_chat", new float[] { 440.0f, 523.25f }, 0.06f, 0.52f),
                "chest"     => CreatePianoFanfare("chest", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f }, 0.105f, 0.82f),
                "gobble"       => CreateWoodenStoneTap("gobble", 349.23f, 0.19f, 0.80f),
                "spin_tick"    => CreateSoftWoodClick("spin_tick", 780f, 520f, 0.032f, 0.55f),
                "jackpot"      => CreatePianoFanfare("jackpot", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f, 2093.0f }, 0.115f, 0.84f),
                // Explosive Relic & Boss VFX SFX (Balatro ascending combo pings + elemental impacts)
                "relic_ping_1" => CreateRelicPing("relic_ping_1", 659.25f, 0.18f, 0.78f),
                "relic_ping_2" => CreateRelicPing("relic_ping_2", 783.99f, 0.19f, 0.82f),
                "relic_ping_3" => CreateRelicPing("relic_ping_3", 987.77f, 0.21f, 0.85f),
                "relic_ping_4" => CreateRelicPing("relic_ping_4", 1318.51f, 0.24f, 0.88f),
                "beam_whoosh"  => CreateWhoosh("beam_whoosh", 0.20f, 0.72f),
                "shatter_crunch" => CreateShatterCrunch("shatter_crunch", 0.34f, 0.86f),
                "thunder_crack"  => CreateThunderCrack("thunder_crack", 0.36f, 0.86f),
                "boss_horn"    => CreateBossHorn("boss_horn", 0.44f, 0.84f),
                "coin_fly"     => CreateRelicPing("coin_fly", 1567.98f, 0.12f, 0.64f),
                "shield"       => CreatePianoNotes("shield", new float[] { 523.25f, 783.99f, 1046.50f }, 0.06f, 0.74f),
                "powerup"      => CreatePianoFanfare("powerup", new float[] { 587.33f, 880.00f, 1174.66f, 1760.00f }, 0.07f, 0.80f),
                _              => CreateSoftWoodClick("default", 580f, 380f, 0.05f, 0.55f)
            };

            _audioClips[key] = clip;
            return clip;
        }

        /// <summary>
        /// Generates a 9.6-second Casual Bossa Nova &amp; Marimba loop (Sample 4):
        /// Syncopated two-chord sway (C6/9 &lt;-&gt; Dm9) with warm bass pulse, soft nylon/marimba comping,
        /// and cheerful wooden marimba top notes.
        /// </summary>
        internal static AudioClip GetAmbientBgmLoop()
        {
            if (_audioClips.TryGetValue("bgm_loop", out AudioClip cached) && cached != null)
                return cached;

            const float loopDuration = 9.6f;
            int totalSamples = Mathf.RoundToInt(SampleRate * loopDuration);
            float[] data = new float[totalSamples];

            void AddNote(float startSec, float durSec, float freq, float amp, float attackSec, float decayRate, float h2, float h3)
            {
                int startIdx = Mathf.RoundToInt(startSec * SampleRate);
                int noteSamples = Mathf.RoundToInt(durSec * SampleRate);
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float att = Mathf.Clamp01(t / Mathf.Max(0.001f, attackSec));
                    float rem = durSec - t;
                    float rel = rem < 0.08f ? Mathf.Clamp01(rem / 0.08f) : 1f;
                    float env = att * rel * Mathf.Exp(-decayRate * t);
                    float val = Mathf.Sin(2f * Mathf.PI * freq * t)
                              + h2 * Mathf.Sin(4f * Mathf.PI * freq * t) * Mathf.Exp(-decayRate * 0.8f * t)
                              + h3 * Mathf.Sin(6f * Mathf.PI * freq * t) * Mathf.Exp(-decayRate * 1.6f * t);
                    int idx = (startIdx + i) % totalSamples;
                    data[idx] += val * env * amp;
                }
            }

            (float t, float f)[] bassNotes =
            {
                (0.0f, 130.81f), (0.9f, 196.00f), (1.2f, 130.81f), (2.1f, 196.00f),
                (2.4f, 146.83f), (3.3f, 220.00f), (3.6f, 146.83f), (4.5f, 196.00f)
            };
            float[] compTimesC = { 0.0f, 0.6f, 1.5f, 2.1f };
            float[] chordC = { 261.63f, 329.63f, 392.00f, 440.00f };
            float[] compTimesDm = { 2.4f, 3.0f, 3.9f, 4.5f };
            float[] chordDm = { 261.63f, 349.23f, 440.00f, 523.25f };
            (float t, float f)[] marimbaTop =
            {
                (0.3f, 523.25f), (0.9f, 659.25f), (1.8f, 587.33f),
                (2.7f, 523.25f), (3.3f, 440.00f), (4.2f, 392.00f)
            };

            for (int rep = 0; rep < 2; rep++)
            {
                float off = rep * 4.8f;

                for (int i = 0; i < bassNotes.Length; i++)
                    AddNote(off + bassNotes[i].t, 0.65f, bassNotes[i].f, 0.26f, 0.008f, 4.2f, 0.15f, 0.02f);

                for (int i = 0; i < compTimesC.Length; i++)
                    for (int k = 0; k < chordC.Length; k++)
                        AddNote(off + compTimesC[i], 0.50f, chordC[k], 0.11f, 0.006f, 5.0f, 0.08f, 0.01f);

                for (int i = 0; i < compTimesDm.Length; i++)
                    for (int k = 0; k < chordDm.Length; k++)
                        AddNote(off + compTimesDm[i], 0.50f, chordDm[k], 0.11f, 0.006f, 5.0f, 0.08f, 0.01f);

                for (int i = 0; i < marimbaTop.Length; i++)
                    AddNote(off + marimbaTop[i].t, 0.45f, marimbaTop[i].f, 0.18f, 0.004f, 6.0f, 0.06f, 0.0f);
            }

            float peak = 0.0001f;
            for (int i = 0; i < totalSamples; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float norm = 0.65f / peak;
            for (int i = 0; i < totalSamples; i++) data[i] *= norm;

            AudioClip bgm = AudioClip.Create("XO_AmbientBGM", totalSamples, 1, SampleRate, false);
            bgm.SetData(data, 0);
            _audioClips["bgm_loop"] = bgm;
            return bgm;
        }

        private static AudioClip CreateWoodenStoneTap(string name, float chimeFreq, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;

                // Warm wooden board stone tap (first 28ms)
                float woodFreq = Mathf.Lerp(320f, 145f, Mathf.Clamp01(t / 0.028f));
                float woodEnv = Mathf.Exp(-55f * t);
                float wood = (Mathf.Sin(2f * Mathf.PI * woodFreq * t)
                            + 0.35f * Mathf.Sin(2f * Mathf.PI * (woodFreq * 2.3f) * t)) * woodEnv * 0.65f;

                // Soft acoustic harp/piano harmonic resonance
                float attack = Mathf.Clamp01(t / 0.008f);
                float chime = (Mathf.Sin(2f * Mathf.PI * chimeFreq * t) * Mathf.Exp(-14f * t)
                             + 0.28f * Mathf.Sin(4f * Mathf.PI * chimeFreq * t) * Mathf.Exp(-24f * t)) * attack * 0.45f;

                data[i] = Mathf.Clamp((wood + chime) * volume, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSoftWoodClick(string name, float startFreq, float endFreq, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float freq = Mathf.Lerp(startFreq, endFreq, p);
                float env = Mathf.Clamp01(p * 12f) * Mathf.Exp(-32f * t);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.2f * Mathf.Sin(4f * Mathf.PI * freq * t);
                data[i] = Mathf.Clamp(wave * env * volume, -0.90f, 0.90f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePianoNotes(string name, float[] frequencies, float noteSpacing, float volume)
        {
            int samplesPerStep = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteSpacing));
            int ringSamples = Mathf.RoundToInt(SampleRate * 0.26f);
            int totalSamples = samplesPerStep * frequencies.Length + ringSamples;
            float[] data = new float[totalSamples];

            for (int n = 0; n < frequencies.Length; n++)
            {
                float freq = frequencies[n];
                int startSample = n * samplesPerStep;

                for (int i = 0; i < ringSamples && (startSample + i) < totalSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float attack = Mathf.Clamp01(t / 0.008f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-10f * t)
                               + 0.28f * Mathf.Sin(4f * Mathf.PI * freq * t) * Mathf.Exp(-18f * t)
                               + 0.08f * Mathf.Sin(6f * Mathf.PI * freq * t) * Mathf.Exp(-28f * t);
                    data[startSample + i] = Mathf.Clamp(data[startSample + i] + wave * attack * volume * 0.62f, -0.92f, 0.92f);
                }
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePianoFanfare(string name, float[] frequencies, float noteSpacing, float volume)
        {
            int samplesPerStep = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteSpacing));
            int ringSamples = Mathf.RoundToInt(SampleRate * 0.42f);
            int totalSamples = samplesPerStep * frequencies.Length + ringSamples;
            float[] data = new float[totalSamples];

            for (int n = 0; n < frequencies.Length; n++)
            {
                float freq = frequencies[n];
                int startSample = n * samplesPerStep;
                bool isLast = (n == frequencies.Length - 1);
                int len = isLast ? ringSamples : Mathf.RoundToInt(ringSamples * 0.75f);

                for (int i = 0; i < len && (startSample + i) < totalSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float attack = Mathf.Clamp01(t / 0.010f);
                    float decayRate = isLast ? 5.5f : 9.0f;
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-decayRate * t)
                               + 0.30f * Mathf.Sin(4f * Mathf.PI * freq * t) * Mathf.Exp(-decayRate * 1.8f * t)
                               + 0.18f * Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * Mathf.Exp(-decayRate * t);
                    if (isLast)
                    {
                        wave += 0.22f * Mathf.Sin(2f * Mathf.PI * (freq * 1.25f) * t) * Mathf.Exp(-decayRate * t);
                    }
                    data[startSample + i] = Mathf.Clamp(data[startSample + i] + wave * attack * volume * 0.55f, -0.92f, 0.92f);
                }
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateExplosion(string name, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];
            uint seed = 0x9E3779B9u;
            float lp = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float env = Mathf.Exp(-8.0f * p);
                float subFreq = Mathf.Lerp(170f, 38f, Mathf.Pow(p, 0.45f));
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * 0.7f;
                float rawNoise = NextNoise(ref seed);
                lp = Mathf.Lerp(lp, rawNoise, 0.18f);
                data[i] = Mathf.Clamp((sub + lp * 0.55f) * env * volume, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateZap(string name, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float env = Mathf.Clamp01(p * 20f) * Mathf.Exp(-7.5f * p);
                float baseFreq = Mathf.Lerp(1320f, 523.25f, p);
                float wave = 0.65f * Mathf.Sin(2f * Mathf.PI * baseFreq * t)
                           + 0.35f * Mathf.Sin(4f * Mathf.PI * baseFreq * t);
                data[i] = Mathf.Clamp(wave * env * volume, -0.90f, 0.90f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateRelicPing(string name, float baseFreq, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float attack = Mathf.Clamp01(t / 0.005f);
                float env = attack * Mathf.Exp(-11.5f * t);
                float freq = baseFreq * (1f + 0.04f * Mathf.Exp(-35f * t));
                float bell = Mathf.Sin(2f * Mathf.PI * freq * t)
                           + 0.42f * Mathf.Sin(4f * Mathf.PI * freq * t) * Mathf.Exp(-14f * t)
                           + 0.22f * Mathf.Sin(6f * Mathf.PI * freq * t) * Mathf.Exp(-22f * t);
                float sparkle = Mathf.Sin(2f * Mathf.PI * (freq * 2.5f) * t) * Mathf.Exp(-28f * t) * 0.25f;
                data[i] = Mathf.Clamp((bell + sparkle) * env * volume * (1f - 0.15f * p), -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWhoosh(string name, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];
            uint seed = 0x517CC1B7u;
            float lp = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float env = Mathf.Sin(p * Mathf.PI);
                float sweepFreq = Mathf.Lerp(320f, 1480f, p * p);
                float tone = Mathf.Sin(2f * Mathf.PI * sweepFreq * t) * 0.42f;
                lp = Mathf.Lerp(lp, NextNoise(ref seed), 0.12f + 0.35f * p);
                data[i] = Mathf.Clamp((tone + lp * 0.65f) * env * volume, -0.90f, 0.90f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateShatterCrunch(string name, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];
            uint seed = 0xD1B54A35u;
            float hpPrev = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 44f, Mathf.Pow(p, 0.5f)) * t) * Mathf.Exp(-9f * p) * 0.72f;
                float n = NextNoise(ref seed);
                float hp = n - hpPrev * 0.75f;
                hpPrev = n;
                float shards = (Mathf.Sin(2f * Mathf.PI * 1920f * t) + Mathf.Sin(2f * Mathf.PI * 2680f * t)) * Mathf.Exp(-14f * t) * 0.25f;
                float crackle = hp * Mathf.Exp(-7.5f * p) * 0.58f;
                data[i] = Mathf.Clamp((sub + crackle + shards) * volume, -0.94f, 0.94f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateThunderCrack(string name, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];
            uint seed = 0xA24BAED5u;
            float lp = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float snapEnv = Mathf.Exp(-26f * p);
                float rumbleEnv = Mathf.Exp(-5.5f * p);
                float zap = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1800f, 220f, p) * t) * snapEnv * 0.65f;
                float raw = NextNoise(ref seed);
                lp = Mathf.Lerp(lp, raw, 0.10f);
                float snapNoise = raw * snapEnv * 0.55f;
                float rumble = lp * rumbleEnv * 0.75f;
                data[i] = Mathf.Clamp((zap + snapNoise + rumble) * volume, -0.94f, 0.94f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBossHorn(string name, float duration, float volume)
        {
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float p = i / (float)totalSamples;
                float attack = Mathf.Clamp01(t / 0.035f);
                float release = (p > 0.72f) ? Mathf.Clamp01((1f - p) / 0.28f) : 1f;
                float env = attack * release;
                float f1 = 146.83f; // D3 dramatic brass
                float f2 = 220.00f; // A3 fifth harmony
                float wave = 0.55f * Mathf.Sin(2f * Mathf.PI * f1 * t)
                           + 0.30f * Mathf.Sin(4f * Mathf.PI * f1 * t)
                           + 0.16f * Mathf.Sin(6f * Mathf.PI * f1 * t)
                           + 0.35f * Mathf.Sin(2f * Mathf.PI * f2 * t)
                           + 0.14f * Mathf.Sin(4f * Mathf.PI * f2 * t);
                data[i] = Mathf.Clamp(wave * env * volume * 0.75f, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("XO_" + name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return ((state & 0xFFFFu) / 32767.5f) - 1f;
        }
    }
}
