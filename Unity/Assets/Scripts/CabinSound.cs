using UnityEngine;

namespace Skyrage
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CabinSound : MonoBehaviour
    {
        // Only main-thread commands cross into the audio callback.
        volatile float speed, wind;
        volatile int impactId;
        public volatile bool Muted;
        int lastImpact, rate;
        float decay, phase, smoothNoise, gain;
        uint seed = 31279;

        void Awake()
        {
            rate = Mathf.Max(8000, AudioSettings.outputSampleRate);
            var source = GetComponent<AudioSource>();
            source.spatialBlend = 0;
            source.loop = true;
            source.Play();
        }

        public void SetMix(float velocity, bool open)
        {
            speed = velocity;
            wind = open ? .185f : .027f;
        }

        public void Impact() => impactId++;

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (rate == 0) return;
            if (lastImpact != impactId) { lastImpact = impactId; decay = .55f; }
            float delta = (46 + speed * 1.5f) / rate;
            float target = Muted ? 0 : wind;
            for (int i = 0; i < data.Length; i += channels)
            {
                seed = unchecked(1664525 * seed + 1013904223);
                float noise = (seed >> 8) / 8388608f - 1;
                smoothNoise += (noise - smoothNoise) * .12f;
                gain += (target - gain) * .0015f;
                phase += delta;
                if (phase >= 1) phase -= 1;
                float engine = (float)System.Math.Sin(phase * 6.2831853) * .035f;
                float sample = Muted ? 0 : engine + smoothNoise * gain + decay * (.32f * noise + .68f * smoothNoise);
                decay *= .9998f;
                for (int j = 0; j < channels; j++) data[i+j] = sample;
            }
        }
    }
}
