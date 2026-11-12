using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Ambient loops and music, synthesised in the editor and written as WAV files under Audio/. Like every
    /// generated asset, a clip is kept once it exists: delete the file to make it again, or overwrite it with a
    /// recorded or licensed clip of the same name to replace it.
    /// </summary>
    internal static class AudioKit
    {
        const string Folder = SceneKit.Root + "/Audio";
        const int Rate = 22050;

        // ---------------------------------------------------------------- clips

        internal static AudioClip Wind() => Ensure("Ambient/Wind", 24f, WindSamples);
        internal static AudioClip River() => Ensure("Ambient/River", 20f, RiverSamples);
        internal static AudioClip Street() => Ensure("Ambient/Street", 24f, StreetSamples);
        internal static AudioClip Room() => Ensure("Ambient/Room", 16f, RoomSamples);
        internal static AudioClip Kitchen() => Ensure("Ambient/Kitchen", 16f, KitchenSamples);
        internal static AudioClip Station() => Ensure("Ambient/Station", 20f, StationSamples);
        internal static AudioClip TrainRumble() => Ensure("SFX/Train", 8f, TrainSamples);

        /// <summary>A soft paper sound: a short brush of bright noise, rising then falling. Not looped.</summary>
        internal static AudioClip Paper() => EnsureOneShot("SFX/Paper", 0.22f, count =>
        {
            var random = new System.Random(23);
            var data = new float[count];
            float previous = 0f, low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.45f;
                float bright = low - previous;
                previous = low;
                data[i] = bright * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)) * (0.6f + 0.4f * Mathf.Sin(t * 60f));
            }
            return data;
        });

        /// <summary>Like Ensure, for a short sound that plays once: no loop folding.</summary>
        static AudioClip EnsureOneShot(string name, float seconds, Func<int, float[]> generate)
        {
            string path = $"{Folder}/{name}.wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                return clip;
            float[] samples = generate((int)(seconds * Rate));
            Normalise(samples, 0.5f);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            WriteWav(path, samples);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // Music. Each chapter has its own key, tempo and texture; they share the same quiet instrument set.
        internal static AudioClip MusicHill() => Ensure("Music/Hill", 64f, n => Music(n, 62f, HillChords, 0.9f, 0.5f, 11));
        internal static AudioClip MusicRiver() => Ensure("Music/River", 64f, n => Music(n, 70f, RiverChords, 1f, 0.35f, 23));
        internal static AudioClip MusicNeighborhood() => Ensure("Music/Neighborhood", 64f, n => Music(n, 58f, NeighborhoodChords, 0.7f, 0.55f, 37));
        internal static AudioClip MusicLeaving() => Ensure("Music/Leaving", 72f, n => Music(n, 54f, LeavingChords, 0.6f, 0.6f, 41));
        internal static AudioClip MusicAlone() => Ensure("Music/Alone", 72f, n => Music(n, 48f, AloneChords, 0.35f, 0.7f, 53));
        internal static AudioClip MusicMemory() => Ensure("Music/Memory", 32f, MusicBox);

        // Chord progressions as MIDI notes, bass first.
        static readonly int[][] HillChords = { new[] { 50, 62, 66, 69 }, new[] { 47, 62, 66, 71 }, new[] { 43, 62, 67, 71 }, new[] { 45, 61, 64, 69 } };
        static readonly int[][] RiverChords = { new[] { 48, 60, 64, 67, 71 }, new[] { 45, 60, 64, 69 }, new[] { 41, 60, 65, 69 }, new[] { 43, 59, 62, 67 } };
        static readonly int[][] NeighborhoodChords = { new[] { 45, 60, 64, 69 }, new[] { 41, 60, 65, 69 }, new[] { 48, 60, 64, 67 }, new[] { 43, 59, 62, 67 } };
        static readonly int[][] LeavingChords = { new[] { 40, 59, 64, 67 }, new[] { 36, 60, 64, 67 }, new[] { 43, 59, 62, 67 }, new[] { 38, 57, 62, 66 } };
        static readonly int[][] AloneChords = { new[] { 38, 57, 62, 65 }, new[] { 34, 58, 62, 65 }, new[] { 41, 57, 60, 65 }, new[] { 33, 57, 61, 64 } };

        // ---------------------------------------------------------------- generators

        static float[] WindSamples(int count)
        {
            var random = new System.Random(3);
            var data = new float[count];
            float low = 0f, band = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float white = (float)random.NextDouble() * 2f - 1f;
                // Gusts: two slow swells that never line up the same way twice in the loop.
                float gust = 0.55f + 0.3f * Mathf.Sin(t * 0.37f) + 0.15f * Mathf.Sin(t * 1.13f + 1f);
                float cutoff = 0.015f + 0.03f * gust;
                low += (white - low) * cutoff;
                band += (low - band) * 0.2f;
                data[i] = (low - band * 0.5f) * 2.4f * gust;
            }
            AddLeaves(data, random, 0.6f);
            return data;
        }

        static float[] RiverSamples(int count)
        {
            var random = new System.Random(5);
            var data = new float[count];
            float a = 0f, b = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                a += (white - a) * 0.12f;
                b += (a - b) * 0.5f;
                float t = i / (float)Rate;
                data[i] = (a - b * 0.6f) * 0.55f * (0.8f + 0.2f * Mathf.Sin(t * 0.7f));
            }
            // Bubbles and small slaps of water against stone.
            for (int k = 0; k < count / Rate * 9; k++)
            {
                int start = random.Next(count);
                float pitch = Mathf.Lerp(500f, 1400f, (float)random.NextDouble());
                float gain = Mathf.Lerp(0.05f, 0.14f, (float)random.NextDouble());
                for (int j = 0; j < Rate / 18 && start + j < count; j++)
                {
                    float t = j / (float)Rate;
                    data[start + j] += Mathf.Sin(2f * Mathf.PI * pitch * (1f + t * 6f) * t) * Mathf.Exp(-t * 60f) * gain;
                }
            }
            return data;
        }

        static float[] StreetSamples(int count)
        {
            var random = new System.Random(7);
            var data = new float[count];
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.008f;
                float t = i / (float)Rate;
                // A town a long way off, and a car passing now and then.
                float car = Mathf.Exp(-Mathf.Pow((t % 11f) - 5.5f, 2f) * 0.25f);
                data[i] = low * (1.2f + 2.4f * car);
            }
            AddCrickets(data, random, 4300f, 0.035f);
            AddLeaves(data, random, 0.3f);
            return data;
        }

        static float[] RoomSamples(int count)
        {
            var random = new System.Random(9);
            var data = new float[count];
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.01f;
                data[i] = low * 0.5f + Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.01f;
            }
            AddClock(data, 1f, 0.12f);
            AddCrickets(data, random, 3900f, 0.012f);
            return data;
        }

        static float[] KitchenSamples(int count)
        {
            var random = new System.Random(13);
            var data = new float[count];
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.02f;
                // The fridge, and rain on the window.
                data[i] = low * 0.5f + Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.025f + Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.012f;
            }
            for (int k = 0; k < count / Rate * 40; k++)
            {
                int start = random.Next(count);
                float gain = Mathf.Lerp(0.01f, 0.05f, (float)random.NextDouble());
                for (int j = 0; j < 90 && start + j < count; j++)
                    data[start + j] += ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-j / 12f) * gain;
            }
            AddClock(data, 1f, 0.1f);
            return data;
        }

        static float[] StationSamples(int count)
        {
            var random = new System.Random(17);
            float[] data = WindSamples(count);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                // The platform lamp hums.
                data[i] = data[i] * 0.6f + (Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.02f + Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.008f)
                          * (0.85f + 0.15f * Mathf.Sin(t * 3f));
            }
            AddCrickets(data, random, 4100f, 0.015f);
            return data;
        }

        static float[] TrainSamples(int count)
        {
            var random = new System.Random(19);
            var data = new float[count];
            float low = 0f, lower = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)random.NextDouble() * 2f - 1f;
                low += (white - low) * 0.05f;
                lower += (low - lower) * 0.1f;
                data[i] = lower * 3.5f;
            }
            // Wheels over rail joints: two clacks, then a gap.
            for (float time = 0.2f; time < count / (float)Rate; time += 0.9f)
                foreach (float offset in new[] { 0f, 0.14f })
                {
                    int start = (int)((time + offset) * Rate);
                    for (int j = 0; j < 600 && start + j < count; j++)
                        data[start + j] += ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-j / 90f) * 0.35f
                                           + Mathf.Sin(j * 0.09f) * Mathf.Exp(-j / 200f) * 0.2f;
                }
            return data;
        }

        static void AddLeaves(float[] data, System.Random random, float density)
        {
            // Dry leaves skittering: short bursts of bright noise.
            for (int k = 0; k < data.Length / Rate * density; k++)
            {
                int start = random.Next(data.Length);
                int length = random.Next(Rate / 10, Rate / 3);
                float high = 0f;
                for (int j = 0; j < length && start + j < data.Length; j++)
                {
                    float white = (float)random.NextDouble() * 2f - 1f;
                    float previous = high;
                    high = white;
                    float envelope = Mathf.Sin(Mathf.PI * j / length);
                    data[start + j] += (high - previous) * 0.025f * envelope * (random.NextDouble() < 0.4 ? 1f : 0.3f);
                }
            }
        }

        static void AddCrickets(float[] data, System.Random random, float pitch, float gain)
        {
            float period = 0.62f;
            for (float time = (float)random.NextDouble(); time < data.Length / (float)Rate; time += period * (0.9f + 0.2f * (float)random.NextDouble()))
                for (int pulse = 0; pulse < 3; pulse++)
                {
                    int start = (int)((time + pulse * 0.045f) * Rate);
                    for (int j = 0; j < Rate / 40 && start + j < data.Length; j++)
                    {
                        float t = j / (float)Rate;
                        data[start + j] += Mathf.Sin(2f * Mathf.PI * pitch * t) * Mathf.Sin(Mathf.PI * j / (Rate / 40f)) * gain;
                    }
                }
        }

        static void AddClock(float[] data, float interval, float gain)
        {
            int tick = 0;
            for (float time = 0.1f; time < data.Length / (float)Rate; time += interval, tick++)
            {
                int start = (int)(time * Rate);
                float pitch = tick % 2 == 0 ? 2400f : 2000f;
                for (int j = 0; j < 400 && start + j < data.Length; j++)
                    data[start + j] += Mathf.Sin(2f * Mathf.PI * pitch * j / Rate) * Mathf.Exp(-j / 40f) * gain;
            }
        }

        // ---------------------------------------------------------------- music

        static float Frequency(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// <summary>
        /// A slow piece: a soft pad holding each chord, a low bass note, and a piano-like voice picking out
        /// chord tones in a loose, unhurried pattern. Density 0 to 1 sets how many notes the piano plays; pad
        /// sets how loud the pad sits under it.
        /// </summary>
        static float[] Music(int count, float bpm, int[][] chords, float density, float pad, int seed)
        {
            var random = new System.Random(seed);
            var data = new float[count];
            float beat = 60f / bpm;
            float bar = beat * 4f;
            int bars = Mathf.CeilToInt(count / (float)Rate / bar);

            for (int b = 0; b < bars; b++)
            {
                int[] chord = chords[b % chords.Length];
                float barStart = b * bar;
                // Pad: every chord tone but the bass, detuned pairs, slow attack and release.
                for (int n = 1; n < chord.Length; n++)
                    AddPad(data, barStart, bar + beat, Frequency(chord[n]), pad * 0.05f);
                AddPiano(data, barStart, Frequency(chord[0]), 0.11f, 5f);

                // Piano: eighth-note slots, filled sparingly, mostly on chord tones an octave up.
                for (int slot = 0; slot < 8; slot++)
                {
                    float chance = (slot == 0 ? 0.9f : slot % 2 == 0 ? 0.45f : 0.18f) * density;
                    if (random.NextDouble() > chance)
                        continue;
                    int note = chord[1 + random.Next(chord.Length - 1)] + (random.NextDouble() < 0.6 ? 12 : 0);
                    float swing = (float)(random.NextDouble() - 0.5) * 0.04f;
                    float velocity = Mathf.Lerp(0.05f, 0.11f, (float)random.NextDouble());
                    AddPiano(data, barStart + slot * beat * 0.5f + swing, Frequency(note), velocity, 3.2f);
                }
            }

            Reverb(data, 0.32f);
            return data;
        }

        static float[] MusicBox(int count)
        {
            var data = new float[count];
            // A small lullaby: the same four-bar phrase, the way a music box would play it, slowing at the end.
            int[] melody = { 76, 79, 83, 81, 79, 76, 74, 76, 79, 76, 74, 71, 72, 74, 76, 72 };
            float time = 0.3f;
            for (int repeat = 0; repeat < 4; repeat++)
                for (int i = 0; i < melody.Length && time < count / (float)Rate - 2f; i++)
                {
                    AddBell(data, time, Frequency(melody[i]), 0.08f);
                    if (i % 4 == 0)
                        AddBell(data, time, Frequency(melody[i] - 24), 0.04f);
                    time += 0.48f;
                }
            Reverb(data, 0.45f);
            return data;
        }

        static void AddPad(float[] data, float start, float length, float frequency, float gain)
        {
            int from = (int)(start * Rate), to = Mathf.Min(data.Length, (int)((start + length) * Rate));
            float attack = length * 0.35f;
            for (int i = Mathf.Max(0, from); i < to; i++)
            {
                float t = i / (float)Rate - start;
                float envelope = Mathf.Min(1f, t / attack) * Mathf.Min(1f, (length - t) / attack);
                float phase = 2f * Mathf.PI * frequency * t;
                data[i] += (Mathf.Sin(phase) + Mathf.Sin(phase * 1.003f) + 0.3f * Mathf.Sin(phase * 2.001f)) * envelope * gain;
            }
        }

        static void AddPiano(float[] data, float start, float frequency, float gain, float sustain)
        {
            int from = Mathf.Max(0, (int)(start * Rate)), to = Mathf.Min(data.Length, from + (int)(sustain * Rate));
            for (int i = from; i < to; i++)
            {
                float t = i / (float)Rate - start;
                float attack = Mathf.Min(1f, t / 0.006f);
                float phase = 2f * Mathf.PI * frequency * t;
                // Upper partials fade faster than the fundamental, which is what makes it read as a struck string.
                float tone = Mathf.Sin(phase) * Mathf.Exp(-t * 1.1f)
                             + 0.4f * Mathf.Sin(phase * 2f) * Mathf.Exp(-t * 2.4f)
                             + 0.18f * Mathf.Sin(phase * 3.01f) * Mathf.Exp(-t * 4f)
                             + 0.08f * Mathf.Sin(phase * 4.02f) * Mathf.Exp(-t * 6f);
                float release = Mathf.Min(1f, (sustain - t) / 0.3f);
                data[i] += tone * attack * release * gain;
            }
        }

        static void AddBell(float[] data, float start, float frequency, float gain)
        {
            int from = Mathf.Max(0, (int)(start * Rate)), to = Mathf.Min(data.Length, from + Rate * 2);
            for (int i = from; i < to; i++)
            {
                float t = i / (float)Rate - start;
                float phase = 2f * Mathf.PI * frequency * t;
                float tone = Mathf.Sin(phase) * Mathf.Exp(-t * 2.2f) + 0.35f * Mathf.Sin(phase * 2.76f) * Mathf.Exp(-t * 5f)
                             + 0.12f * Mathf.Sin(phase * 5.4f) * Mathf.Exp(-t * 9f);
                data[i] += tone * Mathf.Min(1f, t / 0.002f) * Mathf.Min(1f, (2f - t) / 0.2f) * gain;
            }
        }

        /// <summary>Schroeder reverb: four combs in parallel, two all-passes in series, mixed under the dry signal.</summary>
        static void Reverb(float[] data, float wet)
        {
            int[] combs = { 1557, 1617, 1491, 1422 };
            int[] passes = { 225, 556 };
            var output = new float[data.Length];
            foreach (int delay in combs)
            {
                var buffer = new float[delay];
                int index = 0;
                float filter = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float delayed = buffer[index];
                    filter = delayed * 0.75f + filter * 0.25f;
                    buffer[index] = data[i] + filter * 0.82f;
                    output[i] += delayed * 0.25f;
                    index = (index + 1) % delay;
                }
            }
            foreach (int delay in passes)
            {
                var buffer = new float[delay];
                int index = 0;
                for (int i = 0; i < output.Length; i++)
                {
                    float delayed = buffer[index];
                    float input = output[i];
                    buffer[index] = input + delayed * 0.5f;
                    output[i] = delayed - input * 0.5f;
                    index = (index + 1) % delay;
                }
            }
            for (int i = 0; i < data.Length; i++)
                data[i] = data[i] * (1f - wet * 0.5f) + output[i] * wet;
        }

        // ---------------------------------------------------------------- files

        /// <summary>Loads the clip, or synthesises it: a little extra is made and folded over the start so it loops without a seam.</summary>
        static AudioClip Ensure(string name, float seconds, Func<int, float[]> generate)
        {
            string path = $"{Folder}/{name}.wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                return clip;

            int length = (int)(seconds * Rate), fold = Rate * 2;
            float[] raw = generate(length + fold);
            var samples = new float[length];
            Array.Copy(raw, samples, length);
            for (int i = 0; i < fold; i++)
            {
                float t = i / (float)fold;
                samples[i] = samples[i] * t + raw[length + i] * (1f - t);
            }
            Normalise(samples, name.StartsWith("Music") ? 0.7f : 0.6f);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            WriteWav(path, samples);
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = seconds > 30f ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static void Normalise(float[] samples, float peak)
        {
            float max = 0.0001f;
            foreach (float sample in samples)
                max = Mathf.Max(max, Mathf.Abs(sample));
            for (int i = 0; i < samples.Length; i++)
                samples[i] = samples[i] / max * peak;
        }

        static void WriteWav(string path, float[] samples)
        {
            using var stream = new FileStream(path, FileMode.Create);
            using var writer = new BinaryWriter(stream);
            int bytes = samples.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(Rate);
            writer.Write(Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(bytes);
            foreach (float sample in samples)
                writer.Write((short)Mathf.Clamp(sample * 32767f, -32768f, 32767f));
        }

        // ---------------------------------------------------------------- scene pieces

        /// <summary>A looping ambience on an area. It plays whenever the area is the active one.</summary>
        internal static AudioSource AddAmbience(Transform area, AudioClip clip, float volume)
        {
            var sourceObject = new GameObject("Ambience");
            sourceObject.transform.SetParent(area, false);
            var source = sourceObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.volume = volume;
            source.spatialBlend = 0f;
            return source;
        }

        /// <summary>The chapter's music, quiet under everything, and the music box that rises while a memory plays.</summary>
        internal static void AddMusic(ChapterRig rig, AudioClip music, float volume)
        {
            var musicObject = new GameObject("Music");
            musicObject.transform.SetParent(rig.Chapter.transform, false);
            var source = musicObject.AddComponent<AudioSource>();
            source.clip = music;
            source.loop = true;
            source.playOnAwake = true;
            source.volume = volume;

            var memoryObject = new GameObject("MemoryMusic");
            memoryObject.transform.SetParent(rig.Chapter.transform, false);
            var memory = memoryObject.AddComponent<AudioSource>();
            memory.clip = MusicMemory();
            memory.loop = true;
            memory.playOnAwake = false;
            memory.volume = 0f;
            SceneKit.Set(rig.SetPieces, "memoryMusic", memory);
        }

        [MenuItem("Leaving/Build/Audio (regenerate missing clips)")]
        static void EnsureAll()
        {
            var made = new List<AudioClip>
            {
                Wind(), River(), Street(), Room(), Kitchen(), Station(), TrainRumble(),
                MusicHill(), MusicRiver(), MusicNeighborhood(), MusicLeaving(), MusicAlone(), MusicMemory()
            };
            Debug.Log($"Audio ready: {made.Count} clips in {Folder}.");
        }
    }
}
