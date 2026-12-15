using UnityEngine;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Day 2 sounds:
    ///   - Ringing phone that keeps ringing until the player answers (StartRinging / StopRinging)
    ///   - Soft keyboard clicks while Sofia's message is being typed (generated in code, no audio file needed)
    ///   - A Mute switch for all Day 2 sounds (button on the Case 02 bar)
    /// Other sounds go through the shared SoundManager, unless muted.
    /// </summary>
    public class CaseAudio : MonoBehaviour
    {
        public static CaseAudio Instance { get; private set; }
        public static bool Muted { get; private set; }

        private AudioSource ringSource;
        private AudioSource clickSource;
        private AudioClip[] keyClicks;

        private void Awake()
        {
            Instance = this;

            ringSource = gameObject.AddComponent<AudioSource>();
            ringSource.playOnAwake = false;
            ringSource.loop = true;
            ringSource.spatialBlend = 0f;
            ringSource.volume = 0.7f;
            ringSource.clip = Resources.Load<AudioClip>("Audio/phone_ring");

            clickSource = gameObject.AddComponent<AudioSource>();
            clickSource.playOnAwake = false;
            clickSource.spatialBlend = 0f;

            keyClicks = new[] { MakeKeyClick(1, 1f), MakeKeyClick(2, 1.25f), MakeKeyClick(3, 0.85f) };
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Turns all Day 2 sounds on or off. Returns the new state.</summary>
        public static bool ToggleMute()
        {
            Muted = !Muted;
            if (Instance != null)
            {
                Instance.ringSource.mute = Muted;
                Instance.clickSource.mute = Muted;
            }
            return Muted;
        }

        public static void StartRinging()
        {
            if (Instance == null || Instance.ringSource.clip == null) return;
            if (!Instance.ringSource.isPlaying) Instance.ringSource.Play();
        }

        public static void StopRinging()
        {
            if (Instance != null) Instance.ringSource.Stop();
        }

        public static bool IsRinging => Instance != null && Instance.ringSource.isPlaying;

        /// <summary>One soft keyboard key press (random variant and pitch).</summary>
        public static void KeyClick()
        {
            if (Muted || Instance == null) return;
            AudioSource src = Instance.clickSource;
            src.pitch = Random.Range(0.9f, 1.15f);
            src.PlayOneShot(Instance.keyClicks[Random.Range(0, Instance.keyClicks.Length)], 0.35f);
        }

        /// <summary>Shared SoundManager sound that respects the Day 2 mute switch.</summary>
        public static void Play(string key, float volume = 1f)
        {
            if (Muted) return;
            SoundManager.Instance?.Play(key, volume);
        }

        /// <summary>Builds a short "click" (noise burst + small low thump) like a laptop key.</summary>
        private static AudioClip MakeKeyClick(int seed, float brightness)
        {
            const int rate = 44100;
            int length = (int)(rate * 0.045f);
            float[] data = new float[length];
            System.Random rng = new System.Random(seed * 7919);
            float lp = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * Mathf.Clamp01(0.35f * brightness); // soften the noise
                float click = lp * Mathf.Exp(-t * 180f);
                float thump = Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 90f) * 0.35f;
                data[i] = (click + thump) * 0.8f;
            }
            AudioClip clip = AudioClip.Create("ui_key_" + seed, length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
