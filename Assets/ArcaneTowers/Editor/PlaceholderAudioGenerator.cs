using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class PlaceholderAudioGenerator
    {
        private const string Root = "Assets/ArcaneTowers/Audio/Generated";
        private const int SampleRate = 44100;
        private const int SeedBase = 918273;

        private readonly struct ToneSpec
        {
            public readonly string file;
            public readonly string kind;
            public readonly float seconds;
            public readonly float pitch;
            public readonly float endPitch;
            public readonly float gain;
            public readonly int seed;
            public ToneSpec(string file, string kind, float seconds, float pitch, float endPitch, float gain, int seed)
            { this.file = file; this.kind = kind; this.seconds = seconds; this.pitch = pitch; this.endPitch = endPitch; this.gain = gain; this.seed = seed; }
        }

        [MenuItem("Arcane Towers/Generate Placeholder Audio")]
        public static void Generate()
        {
            var specs = new List<ToneSpec>
            {
                new ToneSpec("SFX/QueueBell.wav", "bell", .34f, 880, 1320, .54f, SeedBase + 1),
                new ToneSpec("SFX/BallistaShot.wav", "ballista", .48f, 490, 1450, .68f, SeedBase + 2),
                new ToneSpec("SFX/ArrowHit.wav", "impact", .22f, 220, 90, .62f, SeedBase + 3),
                new ToneSpec("SFX/CannonShot.wav", "cannon", .58f, 88, 48, .78f, SeedBase + 4),
                new ToneSpec("SFX/CannonExplosion.wav", "explosion", .92f, 180, 35, .88f, SeedBase + 5),
                new ToneSpec("SFX/HealArpeggio.wav", "heal", .9f, 523.25f, 1046.5f, .48f, SeedBase + 6),
                new ToneSpec("SFX/GolemAttack_01.wav", "golem", .38f, 135, 75, .68f, SeedBase + 7),
                new ToneSpec("SFX/GolemAttack_02.wav", "golem", .4f, 165, 80, .65f, SeedBase + 8),
                new ToneSpec("SFX/GolemAttack_03.wav", "golem", .36f, 115, 70, .7f, SeedBase + 9),
                new ToneSpec("SFX/WizardAttack_01.wav", "wizard", .34f, 510, 860, .46f, SeedBase + 10),
                new ToneSpec("SFX/WizardAttack_02.wav", "wizard", .38f, 620, 960, .42f, SeedBase + 11),
                new ToneSpec("SFX/DragonAttack_01.wav", "roar", .52f, 310, 125, .6f, SeedBase + 12),
                new ToneSpec("SFX/DragonAttack_02.wav", "roar", .48f, 360, 145, .58f, SeedBase + 13),
                new ToneSpec("SFX/BatAttack_01.wav", "chirp", .24f, 1250, 620, .42f, SeedBase + 14),
                new ToneSpec("SFX/BatAttack_02.wav", "chirp", .28f, 1450, 700, .4f, SeedBase + 15),
                new ToneSpec("SFX/UnitDeath.wav", "death", .52f, 360, 85, .62f, SeedBase + 16),
                new ToneSpec("SFX/SmallTowerDeath.wav", "collapse", .82f, 190, 48, .7f, SeedBase + 17),
                new ToneSpec("SFX/FortressDeath.wav", "collapse", 1.18f, 145, 32, .9f, SeedBase + 18),
                new ToneSpec("SFX/OvertimeStinger.wav", "stinger", 1.1f, 392, 523.25f, .62f, SeedBase + 19)
            };

            foreach (ToneSpec spec in specs)
            {
                string assetPath = Root + "/" + spec.file;
                string fullPath = ToFullPath(assetPath);
                if (File.Exists(fullPath)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                WriteWav(fullPath, Synthesize(spec));
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            }

            string musicPath = Root + "/Music/OvertimeMusic.wav";
            if (!File.Exists(ToFullPath(musicPath)))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ToFullPath(musicPath)));
                AudioClip arena = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ArcaneTowers/Resources/Audio/ArenaMusic.wav");
                int tonic = DetectTonic(arena, out bool major);
                WriteWav(ToFullPath(musicPath), SynthesizeOvertime(tonic, major, 40f, SeedBase + 32));
                AssetDatabase.ImportAsset(musicPath, ImportAssetOptions.ForceSynchronousImport);
            }
            AssetDatabase.Refresh();
            Debug.Log("Placeholder audio generated. Existing files were preserved.");
        }

        private static float[] Synthesize(ToneSpec spec)
        {
            int count = Mathf.CeilToInt(spec.seconds * SampleRate);
            float[] samples = new float[count];
            var random = new System.Random(spec.seed);
            float filter = 0, phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float normalized = t / spec.seconds;
                float frequency = Mathf.Lerp(spec.pitch, spec.endPitch, normalized);
                float notePhase = 0;
                if (spec.kind == "heal")
                {
                    float[] semitones = { 0f, 4f, 7f, 12f };
                    int note = Mathf.Min(semitones.Length - 1, Mathf.FloorToInt(normalized * semitones.Length));
                    frequency = spec.pitch * Mathf.Pow(2f, semitones[note] / 12f);
                    notePhase = Mathf.Repeat(normalized * semitones.Length, 1f);
                }
                phase += 2 * Mathf.PI * frequency / SampleRate;
                float sine = Mathf.Sin(phase);
                float saw = 2f * Mathf.Repeat(phase / (2 * Mathf.PI), 1f) - 1f;
                float noise = (float)(random.NextDouble() * 2 - 1);
                float source = sine;
                switch (spec.kind)
                {
                    case "bell": source = Mathf.Sin(phase) + .36f * Mathf.Sin(phase * 2.76f); break;
                    case "ballista": source = .6f * saw * Mathf.Exp(-t * 24f) + .4f * noise * Mathf.Exp(-t * 5f); break;
                    case "impact": source = .58f * sine + .42f * noise; break;
                    case "cannon": source = .62f * sine + .38f * noise; break;
                    case "explosion": source = noise; break;
                    case "heal": source = (sine + .32f * Mathf.Sin(phase * 2f)) * Mathf.Clamp01(notePhase / .06f); break;
                    case "wizard": source = sine + .25f * Mathf.Sin(phase * 2f); break;
                    case "golem": source = .65f * saw + .35f * noise; break;
                    case "roar": source = .68f * saw + .32f * noise; break;
                    case "chirp": source = sine + .15f * Mathf.Sin(phase * 3f); break;
                    case "death": source = .65f * saw + .35f * noise; break;
                    case "collapse": source = .35f * sine + .65f * noise; break;
                    case "stinger": source = sine + .28f * Mathf.Sin(phase * 1.5f) + .15f * Mathf.Sin(phase * 2f); break;
                }

                float attackTime = spec.kind == "bell" || spec.kind == "heal" ? .025f : .008f;
                float decayTime = spec.kind == "bell" ? .12f : .07f;
                float releaseTime = spec.kind == "bell" ? .11f : .06f;
                float sustain = spec.kind == "bell" || spec.kind == "explosion" ? .08f : .58f;
                float release = Mathf.Clamp01((spec.seconds - t) / releaseTime);
                float envelope = t < attackTime ? t / attackTime :
                    t < attackTime + decayTime ? Mathf.Lerp(1f, sustain, (t - attackTime) / decayTime) :
                    t > spec.seconds - releaseTime ? sustain * Mathf.Clamp01((spec.seconds - t) / releaseTime) : sustain;
                if (spec.kind == "explosion") envelope *= Mathf.Exp(-t * 3.1f);
                float cutoff = Mathf.Lerp(.035f, .7f, release);
                filter += (source - filter) * cutoff;
                samples[i] = Mathf.Clamp(filter * envelope * spec.gain, -1f, 1f);
            }
            return samples;
        }

        private static int DetectTonic(AudioClip clip, out bool major)
        {
            major = true;
            if (clip == null) return 0;
            int readCount = Mathf.Min(clip.samples, 16384);
            float[] data = new float[readCount];
            if (!clip.GetData(data, Mathf.Max(0, clip.samples / 3))) return 0;
            int[] semitones = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            double[] scores = new double[12];
            for (int note = 0; note < semitones.Length; note++)
            {
                for (int octave = 2; octave <= 5; octave++)
                {
                    double frequency = 440.0 * Math.Pow(2, (semitones[note] - 9 + (octave - 4) * 12) / 12.0);
                    if (frequency < 60 || frequency > 1600) continue;
                    scores[note] += Goertzel(data, frequency, clip.frequency);
                }
            }
            double[] majorProfile = { 6.35, 2.23, 3.48, 2.33, 4.38, 4.09, 2.52, 5.19, 2.39, 3.66, 2.29, 2.88 };
            double[] minorProfile = { 6.33, 2.68, 3.52, 5.38, 2.60, 3.53, 2.54, 4.75, 3.98, 2.69, 3.34, 3.17 };
            int tonic = 0;
            double best = double.NegativeInfinity;
            for (int root = 0; root < scores.Length; root++)
            {
                double majorScore = 0, minorScore = 0;
                for (int note = 0; note < scores.Length; note++)
                {
                    majorScore += scores[(root + note) % 12] * majorProfile[note];
                    minorScore += scores[(root + note) % 12] * minorProfile[note];
                }
                if (majorScore > best) { best = majorScore; tonic = root; major = true; }
                if (minorScore > best) { best = minorScore; tonic = root; major = false; }
            }
            return tonic;
        }

        private static double Goertzel(float[] data, double frequency, int rate)
        {
            double coefficient = 2 * Math.Cos(2 * Math.PI * frequency / rate);
            double q0 = 0, q1 = 0, q2 = 0;
            for (int i = 0; i < data.Length; i++)
            {
                q0 = coefficient * q1 - q2 + data[i];
                q2 = q1;
                q1 = q0;
            }
            return q1 * q1 + q2 * q2 - coefficient * q1 * q2;
        }

        private static float[] SynthesizeOvertime(int tonic, bool major, float seconds, int seed)
        {
            int count = Mathf.RoundToInt(seconds * SampleRate);
            float[] samples = new float[count];
            var random = new System.Random(seed);
            float[] scale = major ? new[] { 0f, 2f, 4f, 5f, 7f, 9f, 11f } :
                new[] { 0f, 2f, 3f, 5f, 7f, 8f, 10f };
            int[] progression = { 0, 4, 3, 5, 0, 5 };
            int[] patternSteps = { 0, 2, 4, 2 };
            float beatLength = 60f / 144f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                int beat = Mathf.FloorToInt(t / beatLength);
                float beatT = t - beat * beatLength;
                int bar = (beat / 4) % progression.Length;
                int degree = (progression[bar] + patternSteps[beat % 4]) % scale.Length;
                float midi = 60 + tonic + scale[degree] + (beat % 4 == 0 ? 12 : 0);
                float frequency = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
                float phase = 2 * Mathf.PI * frequency * t;
                float attack = Mathf.Clamp01(beatT / .012f);
                float decay = Mathf.Lerp(1f, .55f, Mathf.Clamp01(beatT / .16f));
                float note = (Mathf.Sin(phase) + .2f * Mathf.Sin(phase * 2f)) * attack * decay;
                float bassFrequency = 440f * Mathf.Pow(2f, (36 + tonic + scale[progression[bar]] - 69f) / 12f);
                float bassPhase = 2 * Mathf.PI * bassFrequency * t;
                float bass = Mathf.Sin(bassPhase) * Mathf.Clamp01(beatT / .025f) * Mathf.Exp(-beatT * 2.5f) * .26f;
                float noise = (float)(random.NextDouble() * 2 - 1) * Mathf.Exp(-beatT * 35f) * .055f;
                float edge = Mathf.Min(1f, Mathf.Min(t / .08f, (seconds - t) / .08f));
                edge = edge * edge * (3f - 2f * edge);
                samples[i] = Mathf.Clamp((note * .28f + bass + noise) * edge, -1f, 1f);
            }
            return samples;
        }

        private static void WriteWav(string path, float[] samples)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                writer.Write(36 + dataBytes);
                writer.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                writer.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(SampleRate);
                writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                writer.Write(dataBytes);
                foreach (float sample in samples) writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample, -1f, 1f) * 32767f));
            }
        }

        private static string ToFullPath(string assetPath) =>
            Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath));
    }
}
