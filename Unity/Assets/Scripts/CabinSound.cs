using System;
using UnityEngine;

namespace Skyrage
{
    // Synthesize once. Each channel has a real clip, including when added at runtime.
    public sealed class CabinSound : MonoBehaviour
    {
        const int Rate = 24000;
        AudioSource engine, wind, impact;
        public bool Muted
        {
            set { engine.mute = wind.mute = impact.mute = value; }
        }

        void Awake()
        {
            var rng = new System.Random(31279);
            float filtered = 0;
            engine = Make("Engine", true, .034f, t =>
                (float)(.7 * Math.Sin(46 * t * Math.PI * 2) + .3 * Math.Sin(92 * t * Math.PI * 2)));
            wind = Make("Wind", true, .027f, t =>
            {
                filtered += ((float)rng.NextDouble() * 2 - 1 - filtered) * .2f;
                return filtered * Mathf.Clamp01(Mathf.Min(t, 2 - t) * 40);
            });
            impact = Make("Impact", false, .65f, t =>
                (float)(Math.Exp(-8 * t) * (rng.NextDouble() - .5 + .45 * Math.Sin(333 * t))));
        }

        AudioSource Make(string label, bool loop, float volume, Func<float, float> sample)
        {
            float[] buffer = new float[loop ? Rate * 2 : Rate];
            for (int i = 0; i < buffer.Length; i++) buffer[i] = sample((float)i / Rate);
            var clip = AudioClip.Create(label, buffer.Length, 1, Rate, false);
            clip.SetData(buffer, 0);
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = loop;
            source.volume = volume;
            source.clip = clip;
            if (loop) source.Play();
            return source;
        }

        public void SetMix(float velocity, float exposure, float pan)
        {
            engine.pitch = 1 + velocity / 31f;
            float targetWind = Mathf.Lerp(.027f, .185f, exposure);
            wind.panStereo = Mathf.MoveTowards(wind.panStereo, pan, Time.deltaTime * 3);
            wind.volume = Mathf.MoveTowards(wind.volume, targetWind, Time.deltaTime * .65f);
        }

        public void Impact(float pan)
        {
            impact.panStereo = pan;
            impact.Play();
        }

        void OnDestroy()
        {
            foreach (var source in new[] { engine, wind, impact })
                if (source && source.clip) Destroy(source.clip);
        }
    }
}
