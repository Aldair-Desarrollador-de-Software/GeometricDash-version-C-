using System;
using System.IO;

namespace PulseDash
{
    // Genera la musica y los efectos directamente por codigo (sin archivos
    // de audio externos). El resultado es un WAV en memoria.
    public static class AudioSynth
    {
        const int SampleRate = 22050;
        const int WaveSquare = 0;
        const int WaveTriangle = 1;

        // Bucle de 8 compases a 120 BPM con progresion Am - F - C - G
        public static MemoryStream BuildMusic()
        {
            const int beatSamples = 11025; // 0.5 s = 120 BPM
            const int beats = 32;          // 8 compases de 4 tiempos
            float[] buf = new float[beatSamples * beats];
            Random rnd = new Random(7);

            double[] roots = { 55.00, 43.65, 65.41, 49.00 };
            double[][] chords = new double[][]
            {
                new double[] { 220.00, 261.63, 329.63, 440.00 }, // Am
                new double[] { 174.61, 220.00, 261.63, 349.23 }, // F
                new double[] { 261.63, 329.63, 392.00, 523.25 }, // C
                new double[] { 196.00, 246.94, 293.66, 392.00 }  // G
            };
            int[] arp = { 0, 1, 2, 3, 2, 1, 2, 3 };

            for (int b = 0; b < beats; b++)
            {
                int c = b / 8;
                int beatStart = b * beatSamples;

                // Bombo en cada tiempo
                AddKick(buf, beatStart);

                // Caja en los tiempos 2 y 4
                if (b % 4 == 1 || b % 4 == 3)
                {
                    AddNoise(buf, rnd, beatStart, 0.13, 0.22);
                }

                // Hi-hat a contratiempo
                AddNoise(buf, rnd, beatStart + beatSamples / 2, 0.035, 0.07);

                // Bajo en corcheas
                for (int e = 0; e < 2; e++)
                {
                    double f = roots[c] * 2.0 * (e == 0 ? 1.0 : 2.0);
                    AddTone(buf, beatStart + e * (beatSamples / 2), f, 0.22, 0.25, WaveSquare);
                }

                // Arpegio en semicorcheas
                for (int s = 0; s < 4; s++)
                {
                    int step = b * 4 + s;
                    int start = (int)(step * (beatSamples / 4.0));
                    double note = chords[c][arp[step % 8]];
                    if (b >= 16 && s % 2 == 0)
                    {
                        note *= 2.0; // segunda mitad: mas brillante
                    }
                    AddTone(buf, start, note, 0.16, 0.12, WaveTriangle);
                }
            }

            Normalize(buf, 0.8f);
            return ToWav(buf);
        }

        // Sonido corto al chocar
        public static MemoryStream BuildDeathSound()
        {
            int n = (int)(0.5 * SampleRate);
            float[] buf = new float[n];
            Random rnd = new Random(3);
            double phase = 0.0;

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double f = 420.0 * Math.Exp(-t * 5.0) + 60.0;
                phase += f / SampleRate;
                double p = phase - Math.Floor(phase);
                double sq = p < 0.5 ? 1.0 : -1.0;
                double noise = rnd.NextDouble() * 2.0 - 1.0;
                double env = Math.Exp(-t * 7.0);
                double fade = Math.Min(1.0, (n - i) / 200.0);
                buf[i] = (float)((sq * 0.5 + noise * 0.5) * env * fade);
            }

            Normalize(buf, 0.7f);
            return ToWav(buf);
        }

        static void AddTone(float[] buf, int start, double freq, double dur, double vol, int wave)
        {
            int n = (int)(dur * SampleRate);
            double phase = 0.0;
            double inc = freq / SampleRate;

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * (5.0 / dur));
                double attack = Math.Min(1.0, i / 64.0);
                double p = phase - Math.Floor(phase);
                double s;
                if (wave == WaveSquare)
                {
                    s = p < 0.5 ? 1.0 : -1.0;
                }
                else
                {
                    s = 4.0 * Math.Abs(p - 0.5) - 1.0;
                }
                buf[(start + i) % buf.Length] += (float)(s * env * attack * vol);
                phase += inc;
            }
        }

        static void AddKick(float[] buf, int start)
        {
            int n = (int)(0.18 * SampleRate);
            double phase = 0.0;

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double f = 45.0 + 110.0 * Math.Exp(-t * 28.0);
                phase += 2.0 * Math.PI * f / SampleRate;
                double env = Math.Exp(-t * 18.0);
                buf[(start + i) % buf.Length] += (float)(Math.Sin(phase) * env * 0.85);
            }
        }

        static void AddNoise(float[] buf, Random rnd, int start, double dur, double vol)
        {
            int n = (int)(dur * SampleRate);

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * (6.0 / dur));
                double noise = rnd.NextDouble() * 2.0 - 1.0;
                buf[(start + i) % buf.Length] += (float)(noise * env * vol);
            }
        }

        static void Normalize(float[] buf, float target)
        {
            float peak = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Math.Abs(buf[i]);
                if (a > peak)
                {
                    peak = a;
                }
            }
            if (peak <= 0f)
            {
                return;
            }
            float gain = target / peak;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] *= gain;
            }
        }

        static MemoryStream ToWav(float[] buf)
        {
            MemoryStream ms = new MemoryStream();
            BinaryWriter w = new BinaryWriter(ms);
            int dataLen = buf.Length * 2;

            w.Write(new char[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataLen);
            w.Write(new char[] { 'W', 'A', 'V', 'E' });
            w.Write(new char[] { 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);          // PCM
            w.Write((short)1);          // mono
            w.Write(SampleRate);
            w.Write(SampleRate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new char[] { 'd', 'a', 't', 'a' });
            w.Write(dataLen);

            for (int i = 0; i < buf.Length; i++)
            {
                float v = buf[i];
                if (v > 1f) v = 1f;
                if (v < -1f) v = -1f;
                w.Write((short)(v * 32767f));
            }

            w.Flush();
            ms.Position = 0;
            return ms;
        }
    }
}
