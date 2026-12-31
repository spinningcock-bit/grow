using System;
using UnityEngine;

namespace Grow.Audio
{
    /// <summary>
    /// Procedural loops that share a garden harmonic palette so day / night / title / battle blend cleanly.
    /// </summary>
    public static class GrowProceduralGardenMusic
    {
        const int SampleRate = 44100;

        // Shared pentatonic-ish palette (Hz) around C / G / A — cozy outdoor feel.
        static readonly float[] SoftPad =
            { 65.41f, 98.00f, 130.81f, 164.81f, 196.00f };

        // Title: airy major, relaxed plucks
        static readonly float[] TitleDegrees =
            { 196.00f, 246.94f, 261.63f, 293.66f, 329.63f, 261.63f, 220.00f, 196.00f };

        // Day phrases (longer arcs, not a short 4-step riff on repeat).
        // C5 G4 A4 E5 | D5 B4 G4 C5 | E5 D5 C5 A4 | G4 A4 C5 E5 ...
        static readonly float[] DayPhraseA =
            { 261.63f, 196.00f, 220.00f, 329.63f, 293.66f, 246.94f, 196.00f, 261.63f };

        static readonly float[] DayPhraseB =
            { 329.63f, 293.66f, 261.63f, 220.00f, 246.94f, 293.66f, 349.23f, 329.63f,
              261.63f, 220.00f, 196.00f, 164.81f, 196.00f, 246.94f, 293.66f, 261.63f };

        static readonly float[] DayPhraseC =
            { 392.00f, 329.63f, 293.66f, 261.63f, 293.66f, 349.23f, 329.63f, 261.63f,
              220.00f, 246.94f, 293.66f, 329.63f, 392.00f, 349.23f, 293.66f, 246.94f };

        // Soft answering notes (sparse)
        static readonly float[] DayAnswer =
            { 164.81f, 196.00f, 220.00f, 196.00f, 146.83f, 174.61f, 196.00f, 164.81f };

        static readonly float[] NightDegrees =
            { 130.81f, 164.81f, 196.00f, 220.00f, 261.63f, 196.00f, 164.81f, 130.81f };

        static readonly float[] BattleDegrees =
            { 196.00f, 246.94f, 293.66f, 349.23f, 392.00f, 349.23f, 293.66f, 246.94f };

        /// <summary>Current in-play garden bed — used for night.</summary>
        public static AudioClip CreateClip() => CreateNightClip();

        public static AudioClip CreateTitleClip()
        {
            // Bright + relaxed: floating pads, gentle half-time feel.
            return BuildLoop(
                name: "TitleMusic_Runtime_v2",
                durationSeconds: 40f,
                seed: 17,
                droneAmps: new[] { 0.048f, 0.052f, 0.04f, 0.032f, 0.024f },
                droneLfo: new[] { 0.01f, 0.013f, 0.016f, 0.015f, 0.018f },
                degrees: TitleDegrees,
                beat: 3.0f,
                pluckSpacing: 0.42f,
                pluckAmp: 0.072f,
                breeze: 0.022f,
                softPulseEvery: 1.5f,
                softPulseAmp: 0.022f,
                pulseBright: true);
        }

        public static AudioClip CreateDayClip()
        {
            // Long evolving garden day — sections A/B/C, not a short hook looping forever.
            return BuildDayLoop();
        }

        public static AudioClip CreateNightClip()
        {
            // Long sparse night bed (same cozy palette as old garden night, more form).
            return BuildNightLoop();
        }

        public static AudioClip CreateBattleClip()
        {
            // Long continuous battle bed — no quiet gaps at the loop point.
            return BuildBattleLoop();
        }

        /// <summary>
        /// Day bed with multi-section form (~72s) so it breathes and develops instead of
        /// repeating the same 8-note walk like a theme intro on loop.
        /// </summary>
        static AudioClip BuildDayLoop()
        {
            const float durationSeconds = 72f;
            const int seed = 83;
            int sampleCount = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] samples = new float[sampleCount];
            var rng = new System.Random(seed);

            // Warm but not overpowering pad
            float[] droneAmps = { 0.036f, 0.04f, 0.032f, 0.024f, 0.016f };
            float[] droneLfo = { 0.012f, 0.015f, 0.018f, 0.016f, 0.02f };
            for (int d = 0; d < SoftPad.Length && d < droneAmps.Length; d++)
            {
                AddDrone(samples, SoftPad[d], droneAmps[d], droneLfo[d], d * 1.3f);
                if (d < 2)
                {
                    AddDrone(samples, SoftPad[d] * 2f, droneAmps[d] * 0.18f, droneLfo[d] * 1.1f, d * 0.7f);
                }
            }

            // Form: A A B A' C B' A  (phrase-led, with rests between phrases)
            // Each "bar" ~2.8s — a hair quicker than night, not double-time.
            const float bar = 2.8f;
            float t = 1.0f;

            // Section map: which phrase, how many notes, note spacing, amplitude scale, answer?
            void PlayPhrase(float[] phrase, float noteSpacing, float amp, bool withAnswer, ref float time)
            {
                for (int i = 0; i < phrase.Length; i++)
                {
                    // Occasional held rest so it doesn't feel relentless.
                    if (i == 4 || i == 12)
                    {
                        time += noteSpacing * 0.55f;
                    }

                    if (time >= durationSeconds - 0.8f)
                    {
                        return;
                    }

                    float ampScale = amp * (0.85f + 0.15f * Mathf.Sin(i * 0.7f));
                    AddPluck(samples, phrase[i], time, ampScale);

                    // Sparse low answer under odd notes of B/C style phrases
                    if (withAnswer && i % 3 == 1 && i < DayAnswer.Length)
                    {
                        AddPluck(samples, DayAnswer[i % DayAnswer.Length], time + 0.12f, ampScale * 0.38f);
                    }

                    time += noteSpacing;
                }

                // Breath between phrases
                time += bar * 0.35f;
            }

            // A
            PlayPhrase(DayPhraseA, 0.4f, 0.084f, false, ref t);
            PlayPhrase(DayPhraseA, 0.38f, 0.08f, false, ref t);
            // B (longer, answering voice)
            PlayPhrase(DayPhraseB, 0.36f, 0.086f, true, ref t);
            // A' slightly faster release
            PlayPhrase(DayPhraseA, 0.36f, 0.082f, false, ref t);
            // C lift / peak
            PlayPhrase(DayPhraseC, 0.34f, 0.09f, true, ref t);
            // Soft pulse bed only in peak section (not under whole track)
            float peakStart = t - bar * 6f;
            if (peakStart < 1f)
            {
                peakStart = durationSeconds * 0.4f;
            }

            for (float pulseT = Mathf.Max(1f, peakStart); pulseT < Mathf.Min(durationSeconds - 1f, peakStart + bar * 8f); pulseT += bar * 0.5f)
            {
                AddSoftPulse(samples, pulseT, 0.028f, bright: true);
            }

            // B' wind-down
            PlayPhrase(DayPhraseB, 0.4f, 0.078f, true, ref t);
            // Final A — gentle close, leaves space before loop
            PlayPhrase(DayPhraseA, 0.42f, 0.076f, false, ref t);

            // Very light high chime motifs every ~11s (not a marching beat)
            for (float chime = 4.5f; chime < durationSeconds - 2f; chime += 11.2f)
            {
                AddPluck(samples, 523.25f, chime, 0.028f);
                AddPluck(samples, 392.00f, chime + 0.55f, 0.022f);
            }

            // Soft breeze
            float noise = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)SampleRate;
                noise = noise * 0.988f + ((float)rng.NextDouble() * 2f - 1f) * 0.012f;
                float gust = 0.45f + 0.55f * Mathf.Sin((Mathf.PI * 2f * 0.028f * time) + Mathf.Sin(Mathf.PI * 2f * 0.008f * time));
                samples[i] += noise * 0.015f * gust;
            }

            // Gentle pad swell over full form so loop feels whole
            for (int i = 0; i < sampleCount; i++)
            {
                float u = i / (float)(sampleCount - 1);
                float arch = 0.88f + 0.12f * Mathf.Sin(u * Mathf.PI);
                samples[i] *= arch;
            }

            Normalize(samples, 0.78f);
            SmoothLoopSeam(samples, 0.45f);

            AudioClip clip = AudioClip.Create("GardenDay_Runtime_v4", sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static readonly float[] NightPhraseA =
            { 130.81f, 164.81f, 196.00f, 220.00f, 196.00f, 164.81f, 146.83f, 130.81f };

        static readonly float[] NightPhraseB =
            { 196.00f, 164.81f, 130.81f, 164.81f, 220.00f, 196.00f, 164.81f, 130.81f,
              146.83f, 174.61f, 196.00f, 174.61f, 146.83f, 130.81f, 110.00f, 130.81f };

        static readonly float[] BattlePhraseA =
            { 196.00f, 246.94f, 293.66f, 349.23f, 293.66f, 246.94f, 220.00f, 196.00f };

        static readonly float[] BattlePhraseB =
            { 246.94f, 293.66f, 349.23f, 392.00f, 349.23f, 293.66f, 246.94f, 220.00f,
              196.00f, 246.94f, 293.66f, 349.23f, 392.00f, 349.23f, 293.66f, 246.94f };

        static AudioClip BuildNightLoop()
        {
            const float durationSeconds = 72f;
            int sampleCount = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] samples = new float[sampleCount];
            var rng = new System.Random(41);

            float[] droneAmps = { 0.05f, 0.055f, 0.04f, 0.028f, 0.02f };
            float[] droneLfo = { 0.011f, 0.014f, 0.018f, 0.016f, 0.02f };
            for (int d = 0; d < SoftPad.Length && d < droneAmps.Length; d++)
            {
                AddDrone(samples, SoftPad[d], droneAmps[d], droneLfo[d], d * 1.3f);
            }

            const float bar = 3.5f;
            float t = 1.2f;

            void NightPhrase(float[] phrase, float spacing, float amp, ref float time)
            {
                for (int i = 0; i < phrase.Length; i++)
                {
                    if (i == 3 || i == 7)
                    {
                        time += spacing * 0.7f;
                    }

                    if (time >= durationSeconds - 1f)
                    {
                        return;
                    }

                    AddPluck(samples, phrase[i], time, amp);
                    time += spacing;
                }

                time += bar * 0.45f;
            }

            NightPhrase(NightPhraseA, 0.48f, 0.078f, ref t);
            NightPhrase(NightPhraseA, 0.5f, 0.074f, ref t);
            NightPhrase(NightPhraseB, 0.44f, 0.08f, ref t);
            NightPhrase(NightPhraseA, 0.52f, 0.072f, ref t);
            NightPhrase(NightPhraseB, 0.46f, 0.076f, ref t);
            NightPhrase(NightPhraseA, 0.5f, 0.07f, ref t);

            // Soft chimes very sparse
            for (float chime = 8f; chime < durationSeconds - 2f; chime += 14f)
            {
                AddPluck(samples, 261.63f, chime, 0.03f);
                AddPluck(samples, 196.00f, chime + 0.9f, 0.024f);
            }

            float noise = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)SampleRate;
                noise = noise * 0.988f + ((float)rng.NextDouble() * 2f - 1f) * 0.012f;
                float gust = 0.45f + 0.55f * Mathf.Sin((Mathf.PI * 2f * 0.03f * time) + Mathf.Sin(Mathf.PI * 2f * 0.007f * time));
                samples[i] += noise * 0.024f * gust;
            }

            // Keep energy through the end so the loop doesn't drop to silence.
            for (int i = 0; i < sampleCount; i++)
            {
                float u = i / (float)(sampleCount - 1);
                // Slight dip mid-form, never near zero at ends.
                float arch = 0.92f + 0.08f * Mathf.Sin(u * Mathf.PI);
                samples[i] *= arch;
            }

            Normalize(samples, 0.78f);
            // Crossfade-ish loop seam: blend last 0.4s into first 0.4s amplitudes already continuous via drones.
            SmoothLoopSeam(samples, 0.5f);

            AudioClip clip = AudioClip.Create("GardenNight_Runtime_v2", sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildBattleLoop()
        {
            const float durationSeconds = 64f;
            int sampleCount = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] samples = new float[sampleCount];
            var rng = new System.Random(73);

            float[] droneAmps = { 0.042f, 0.048f, 0.042f, 0.036f, 0.03f };
            float[] droneLfo = { 0.02f, 0.025f, 0.03f, 0.028f, 0.032f };
            for (int d = 0; d < SoftPad.Length && d < droneAmps.Length; d++)
            {
                AddDrone(samples, SoftPad[d], droneAmps[d], droneLfo[d], d * 1.2f);
                AddDrone(samples, SoftPad[d] * 2f, droneAmps[d] * 0.22f, droneLfo[d] * 1.3f, d * 0.6f);
            }

            // Continuous pulse for whole track so loop never feels empty.
            const float pulseEvery = 0.5f;
            for (float pulseT = 0.15f; pulseT < durationSeconds - 0.1f; pulseT += pulseEvery)
            {
                AddSoftPulse(samples, pulseT, 0.048f, bright: true);
                AddSoftPulse(samples, pulseT + 0.25f, 0.028f, bright: true);
            }

            const float bar = 1.4f;
            float t = 0.4f;

            void BattlePhrase(float[] phrase, float spacing, float amp, ref float time, bool doubleHits)
            {
                for (int i = 0; i < phrase.Length; i++)
                {
                    if (time >= durationSeconds - 0.5f)
                    {
                        return;
                    }

                    AddPluck(samples, phrase[i], time, amp);
                    if (doubleHits && i % 2 == 0)
                    {
                        AddPluck(samples, phrase[i] * 1.5f, time + 0.06f, amp * 0.32f);
                    }

                    time += spacing;
                }

                time += bar * 0.15f;
            }

            // Dense multi-section form — always something happening.
            while (t < durationSeconds - 2f)
            {
                BattlePhrase(BattlePhraseA, 0.2f, 0.092f, ref t, true);
                if (t >= durationSeconds - 2f)
                {
                    break;
                }

                BattlePhrase(BattlePhraseB, 0.18f, 0.095f, ref t, true);
                if (t >= durationSeconds - 2f)
                {
                    break;
                }

                BattlePhrase(BattlePhraseA, 0.22f, 0.088f, ref t, false);
            }

            float noise = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)SampleRate;
                noise = noise * 0.985f + ((float)rng.NextDouble() * 2f - 1f) * 0.015f;
                samples[i] += noise * 0.014f * (0.6f + 0.4f * Mathf.Sin(time * 2.2f));
            }

            // Keep level flat across the loop (no quiet ending).
            for (int i = 0; i < sampleCount; i++)
            {
                samples[i] *= 0.97f;
            }

            Normalize(samples, 0.84f);
            SmoothLoopSeam(samples, 0.35f);

            AudioClip clip = AudioClip.Create("GardenBattle_Runtime_v2", sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Blend end into start so looping doesn't click or drop to quiet.</summary>
        static void SmoothLoopSeam(float[] samples, float seamSeconds)
        {
            int seam = Mathf.Clamp(Mathf.RoundToInt(seamSeconds * SampleRate), 8, samples.Length / 4);
            for (int i = 0; i < seam; i++)
            {
                float t = i / (float)(seam - 1);
                // Ease end down / start up crossfade into each other.
                float endIdx = samples.Length - seam + i;
                float a = samples[(int)endIdx];
                float b = samples[i];
                float w = t * t * (3f - 2f * t);
                float blended = a * (1f - w) + b * w;
                samples[(int)endIdx] = blended;
                samples[i] = blended;
            }
        }

        static AudioClip BuildLoop(
            string name,
            float durationSeconds,
            int seed,
            float[] droneAmps,
            float[] droneLfo,
            float[] degrees,
            float beat,
            float pluckSpacing,
            float pluckAmp,
            float breeze,
            float softPulseEvery,
            float softPulseAmp,
            bool pulseBright,
            bool battleEdge = false)
        {
            int sampleCount = Mathf.RoundToInt(SampleRate * durationSeconds);
            float[] samples = new float[sampleCount];
            var rng = new System.Random(seed);

            for (int d = 0; d < SoftPad.Length && d < droneAmps.Length; d++)
            {
                AddDrone(samples, SoftPad[d], droneAmps[d], droneLfo[d], d * 1.3f);
                if (pulseBright && d < 3)
                {
                    // Extra high shimmer for day/title/battle.
                    AddDrone(samples, SoftPad[d] * 2f, droneAmps[d] * 0.28f, droneLfo[d] * 1.2f, d * 0.7f);
                }
            }

            int patternIndex = 0;
            for (float time = 0.6f; time < durationSeconds - 1f; time += beat)
            {
                for (int step = 0; step < degrees.Length; step++)
                {
                    float pluckTime = time + step * pluckSpacing;
                    if (pluckTime >= durationSeconds - 0.4f)
                    {
                        break;
                    }

                    float freq = degrees[patternIndex % degrees.Length];
                    AddPluck(samples, freq, pluckTime, pluckAmp * (battleEdge ? 1.08f : 1f));
                    if (battleEdge && step % 2 == 0)
                    {
                        AddPluck(samples, freq * 1.5f, pluckTime + 0.05f, pluckAmp * 0.35f);
                    }

                    patternIndex++;
                }
            }

            if (softPulseEvery > 0.05f && softPulseAmp > 0f)
            {
                for (float time = 0.2f; time < durationSeconds - 0.2f; time += softPulseEvery)
                {
                    AddSoftPulse(samples, time, softPulseAmp, bright: pulseBright);
                    if (battleEdge)
                    {
                        AddSoftPulse(samples, time + softPulseEvery * 0.5f, softPulseAmp * 0.55f, bright: true);
                    }
                }
            }

            // Soft breeze / soil bed.
            float noise = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                noise = noise * 0.988f + ((float)rng.NextDouble() * 2f - 1f) * 0.012f;
                float gust = 0.45f + 0.55f * Mathf.Sin((Mathf.PI * 2f * 0.035f * t) + Mathf.Sin(Mathf.PI * 2f * 0.009f * t));
                samples[i] += noise * breeze * gust;
            }

            Normalize(samples, battleEdge ? 0.82f : 0.78f);

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static void AddDrone(float[] samples, float frequency, float amplitude, float lfoHz, float phase)
        {
            int count = samples.Length;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float lfo = 0.55f + 0.45f * Mathf.Sin((Mathf.PI * 2f * lfoHz * t) + phase);
                samples[i] += amplitude * lfo * Mathf.Sin(Mathf.PI * 2f * frequency * t);
            }
        }

        static void AddPluck(float[] samples, float frequency, float startTime, float amplitude)
        {
            int start = Mathf.RoundToInt(startTime * SampleRate);
            int length = Mathf.RoundToInt(2.2f * SampleRate);
            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index < 0 || index >= samples.Length)
                {
                    continue;
                }

                float localTime = i / (float)SampleRate;
                float attack = Mathf.Clamp01(localTime * 16f);
                float decay = Mathf.Exp(-localTime * 1.15f);
                float body = Mathf.Sin(Mathf.PI * 2f * frequency * localTime);
                float harm = Mathf.Sin(Mathf.PI * 2f * frequency * 2.01f * localTime) * 0.22f;
                samples[index] += amplitude * attack * decay * (body + harm);
            }
        }

        static void AddSoftPulse(float[] samples, float startTime, float amplitude, bool bright)
        {
            int start = Mathf.RoundToInt(startTime * SampleRate);
            int length = Mathf.RoundToInt(0.12f * SampleRate);
            float baseFreq = bright ? 88f : 70f;
            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index < 0 || index >= samples.Length)
                {
                    continue;
                }

                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 28f);
                float pitch = Mathf.Lerp(baseFreq * 1.35f, baseFreq, Mathf.Clamp01(t * 18f));
                float tone = Mathf.Sin(Mathf.PI * 2f * pitch * t);
                float click = (i < 40 ? (1f - i / 40f) : 0f) * 0.35f * ((i % 3) - 1);
                samples[index] += (tone * 0.7f + click) * env * amplitude;
            }
        }

        static void Normalize(float[] samples, float targetPeak)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }

            if (peak <= 0.0001f)
            {
                return;
            }

            float scale = targetPeak / peak;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= scale;
            }
        }
    }
}
