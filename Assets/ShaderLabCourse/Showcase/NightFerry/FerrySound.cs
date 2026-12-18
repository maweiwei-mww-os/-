using System;
using System.Threading;
using UnityEngine;

namespace NightFerry
{
    // Attach to a dedicated object. The silent carrier keeps a stereo filter
    // active; it contains no sound samples from the score itself.
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class FerrySound : MonoBehaviour
    {
        volatile float wet = .46f;
        volatile Synth live;
        AudioSource speaker;
        AudioClip carrier;
        int request;

        public float Wet
        {
            get => wet;
            set => wet = ClampWet(value);
        }

        public void Cast() => Interlocked.Increment(ref request);

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            speaker = GetComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            speaker.loop = true;
            speaker.dopplerLevel = 0;
            speaker.priority = 32;
            AudioSettings.OnAudioConfigurationChanged += Restart;
            Restart(false);
        }

        void Restart(bool deviceChanged)
        {
            int rate = AudioSettings.outputSampleRate;
            if (rate <= 0) return;
            StopCarrier();
            carrier = AudioClip.Create("Ferry stereo carrier", 2048, 2, rate, false);
            speaker.clip = carrier;
            live = new Synth(rate, wet, Volatile.Read(ref request));
            speaker.Play();
        }

        void StopCarrier()
        {
            live = null;
            if (speaker && speaker.clip == carrier)
            {
                speaker.Stop();
                speaker.clip = null;
            }
            if (carrier) Destroy(carrier);
            carrier = null;
        }

        void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= Restart;
            StopCarrier();
        }

        // All mutable DSP state belongs to the audio thread. A new device
        // swaps the entire synth, never its buffers, at the next block.
        void OnAudioFilterRead(float[] data, int channels)
        {
            var synth = live;
            if (synth == null || channels <= 0) return;
            int stamp = Volatile.Read(ref request);
            if (stamp != synth.LastCast)
            {
                synth.LastCast = stamp;
                synth.Strike();
            }
            synth.Mix(data, 0, data.Length / channels, channels, wet);
        }

        // Negative triggerSeconds leaves the entire recording in ambience.
        public static float[] Score(int sampleRate, int frames, float wet, float triggerSeconds)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            if (frames < 0) throw new ArgumentOutOfRangeException(nameof(frames));
            var data = new float[checked(frames * 2)];
            wet = ClampWet(wet);
            var synth = new Synth(sampleRate, wet, 0);
            double cue = Math.Round((double)triggerSeconds * sampleRate);
            int before = triggerSeconds >= 0 && cue < frames ? (int)cue : frames;
            synth.Mix(data, 0, before, 2, wet);
            if (before < frames)
            {
                synth.Strike();
                synth.Mix(data, before, frames - before, 2, wet);
            }
            return data;
        }

        static float ClampWet(float x) => x > 0 ? Math.Min(1f, x) : 0;
        const double Tau = Math.PI * 2.0;

        // A damped quadrature oscillator per partial. Sin and cos are
        // evaluated once at excitation, not per sample.
        struct Partial
        {
            float re, im, c, s, attack, rise, left, right;
            int delay, life;

            public void Init(int rate, float hz, float level, float pan, float decay, float onset, float wait)
            {
                life = 0;
                if (hz >= rate * .46f) return;
                delay = (int)(rate * wait);
                life = (int)(rate * decay * 7);
                re = 0;
                im = -level;
                double angle = Tau * hz / rate;
                double damp = Math.Exp(-1.0 / (decay * rate));
                c = (float)(Math.Cos(angle) * damp);
                s = (float)(Math.Sin(angle) * damp);
                attack = 1;
                rise = (float)Math.Exp(-1.0 / (onset * rate));
                left = (float)Math.Sqrt(.5 * (1 - pan));
                right = (float)Math.Sqrt(.5 * (1 + pan));
            }

            public void Tick(ref float l, ref float r)
            {
                if (life == 0) return;
                if (delay > 0) { delay--; return; }
                life--;
                float x = c * re - s * im;
                im = s * re + c * im;
                re = x;
                attack = attack < .00001f ? 0 : attack * rise;
                float v = x * (1 - attack);
                l += v * left;
                r += v * right;
            }

            public void Release(float damper, int frames)
            {
                life = delay > 0 ? 0 : Math.Min(life, frames);
                c *= damper;
                s *= damper;
            }
        }

        struct RainBand
        {
            float air, roof, wash, bass;
            public float Step(float n, float a, float b, float c, float d)
            {
                air += (n - air) * a;
                roof += (n - roof) * b;
                wash += (n - wash) * c;
                bass += (n - bass) * d;
                return .021f * (air - roof) + .052f * (roof - wash) + .062f * (wash - bass);
            }
        }

        // Four incommensurate paths, mixed by a normalized Hadamard
        // matrix. The low pass makes late reflections recede in the mist.
        sealed class Path
        {
            readonly float[] tape;
            readonly float damping;
            float history;
            int index;
            public Path(int rate, float seconds, float damping)
            {
                tape = new float[Math.Max(1, (int)(rate * seconds))];
                this.damping = damping;
            }
            public float Read() => tape[index];
            public void Put(float sample)
            {
                history += (sample - history) * damping;
                tape[index] = Math.Abs(history) < 1e-12f ? 0 : history;
                if (++index == tape.Length) index = 0;
            }
        }

        sealed class Synth
        {
            readonly int rate;
            readonly float a, b, c, d, slew, fade, thump, pressure, pitch, radians, release;
            readonly Path east, west, far, near;
            readonly Partial[] drops = new Partial[10];
            readonly Partial[] bell = new Partial[10];
            readonly Partial[] sword = new Partial[30];
            readonly float[] scale = { 587.33f, 659.26f, 739.99f, 880, 987.77f };
            RainBand rainL, rainR;
            float amount, wind, entry, low, gust, frequency, phase, edge;
            int nextDrop, drop, chime, secondHit, muteCast, strikeBank;
            uint seed = 0x6c731b5u;
            public int LastCast;

            float Coef(double hz) => (float)(1 - Math.Exp(-Tau * hz / rate));
            float Fall(double seconds) => (float)Math.Exp(-1 / (seconds * rate));
            float Noise()
            {
                seed ^= seed << 13;
                seed ^= seed >> 17;
                seed ^= seed << 5;
                return (seed >> 8) * (1f / 8388608) - 1;
            }

            public Synth(int rate, float wet, int revision)
            {
                this.rate = rate;
                LastCast = revision;
                amount = wet;
                a = Coef(6450); b = Coef(1670); c = Coef(435); d = Coef(77);
                slew = Coef(2.7);
                fade = Coef(15);
                thump = Fall(.143);
                pressure = Fall(.24);
                pitch = Fall(.042);
                release = Fall(.014);
                radians = (float)Tau / rate;
                float damp = Coef(4100);
                east = new Path(rate, .04313f, damp);
                west = new Path(rate, .05863f, damp);
                far = new Path(rate, .07937f, damp);
                near = new Path(rate, .03181f, damp);
                chime = (int)(rate * 1.26f);
            }

            void Chime(int offset, float level, float pan)
            {
                int index = Math.Min(4, (int)(2.5f * (Noise() + 1)));
                float f = scale[index] * (1 + Noise() * .003f);
                bell[offset].Init(rate, f, level, pan, .55f, .0023f, 0);
                bell[offset+1].Init(rate, f*1.0038f, level*.52f, pan*.31f, .66f, .014f, 0);
                bell[offset+2].Init(rate, f*2.71f, level*.52f, pan, .3f, .001f, 0);
                bell[offset+3].Init(rate, f*4.15f, level*.22f, pan, .14f, .0006f, 0);
                bell[offset+4].Init(rate, f*6.31f, level*.14f, pan, .055f, .0004f, 0);
            }

            // Low pressure front, bright steel strike, then a much slower
            // bloom around D and its fifth. Alternating banks overlap tails.
            public void Strike()
            {
                if (muteCast > 0) return;
                muteCast = (int)(rate * .08f);
                // On rapid repeats, fade the previous strike before its bank
                // is reused. Reflections can still ring across the transition.
                for (int j = strikeBank; j < strikeBank + 15; j++) sword[j].Release(release, muteCast);
                strikeBank = 15 - strikeBank;
                int k = strikeBank;
                sword[k++].Init(rate, 146.83f, .107f, .10f, .29f, .014f, .003f);
                sword[k++].Init(rate, 220, .067f, -.23f, .42f, .032f, .015f);
                sword[k++].Init(rate, 293.66f, .074f, -.61f, .51f, .044f, .037f);
                sword[k++].Init(rate, 294.55f, .066f, .61f, .52f, .05f, .04f);
                sword[k++].Init(rate, 440, .056f, .46f, .57f, .092f, .067f);
                sword[k++].Init(rate, 587.33f, .079f, -.16f, .39f, .002f, .006f);
                sword[k++].Init(rate, 589.82f, .039f, .62f, .41f, .011f, .012f);
                sword[k++].Init(rate, 880, .057f, -.74f, .66f, .13f, .091f);
                sword[k++].Init(rate, 1174.66f, .039f, .79f, .61f, .134f, .17f);
                sword[k++].Init(rate, 1318.51f, .022f, -.7f, .45f, .144f, .24f);
                sword[k++].Init(rate, 1667, .045f, -.57f, .225f, .0009f, 0);
                sword[k++].Init(rate, 2453, .029f, .49f, .141f, .001f, .003f);
                sword[k++].Init(rate, 3531, .022f, .35f, .078f, .0005f, .005f);
                sword[k++].Init(rate, 5316, .018f, -.24f, .04f, .0007f, 0);
                sword[k].Init(rate, 6923, .015f, .7f, .032f, .0005f, .001f);
                edge = low * edge;
                if (edge < .001f) phase = 0;
                low = 1;
                gust = 1;
                frequency = 97;
            }

            void Reflect(ref float l, ref float r)
            {
                float x = east.Read(), y = west.Read(), z = far.Read(), w = near.Read();
                east.Put(l + .403f * (x+y+z+w));
                west.Put(r + .403f * (x-y+z-w));
                far.Put((l-r)*.46f + .403f * (x+y-z-w));
                near.Put((l+r)*.34f + .403f * (x-y-z+w));
                l += .29f * (y + z - w);
                r += .29f * (x - z + w);
            }

            public void Mix(float[] data, int first, int frames, int channels, float wet)
            {
                int end = (first + frames) * channels;
                for (int i = first * channels; i < end; i += channels)
                {
                    if (muteCast > 0) muteCast--;
                    if (--chime <= 0)
                    {
                        Chime(0, .035f, -.72f);
                        secondHit = (int)(rate * (.41f + .15f * Noise()));
                        chime = (int)(rate * (9.2f + 3.2f * Noise()));
                    }
                    if (secondHit > 0 && --secondHit == 0) Chime(5, .023f, -.38f);
                    float l = 0, r = 0;
                    for (int j = 0; j < bell.Length; j++) bell[j].Tick(ref l, ref r);
                    for (int j = 0; j < sword.Length; j++) sword[j].Tick(ref l, ref r);
                    Reflect(ref l, ref r);

                    amount += (wet - amount) * slew;
                    float noiseL = Noise(), noiseR = Noise();
                    float left = rainL.Step(noiseL, a,b,c,d), right = rainR.Step(noiseR, a,b,c,d);
                    wind += .00008f * (noiseL - wind);
                    if (--nextDrop <= 0)
                    {
                        float glint = Noise();
                        float strength = .005f + .033f * glint * glint;
                        drops[drop].Init(rate, 2870 + 1730 * Noise(), strength, Noise() * .96f,
                            .009f + .006f * Noise(), .00031f, 0);
                        if (++drop == drops.Length) drop = 0;
                        nextDrop = (int)(rate * (.019f + .016f * Noise()) / (.35f + amount));
                    }
                    for (int j = 0; j < drops.Length; j++) drops[j].Tick(ref left, ref right);
                    float rain = amount * (1 + 11 * wind);
                    l += rain * left;
                    r += rain * right;
                    if (gust > .0001f)
                    {
                        edge += (1 - edge) * fade;
                        phase += (44 + frequency) * radians;
                        frequency *= pitch;
                        low *= thump;
                        gust *= pressure;
                        float push = .248f * low * (float)Math.Sin(phase);
                        l += edge * (push + gust * left * 3.1f);
                        r += edge * (push + gust * right * 3.1f);
                    }
                    entry += (1 - entry) * fade;
                    if (channels == 1) data[i] = .5f * entry * (l+r);
                    else
                    {
                        data[i] = entry * l;
                        data[i+1] = entry * r;
                    }
                }
            }
        }
    }
}
