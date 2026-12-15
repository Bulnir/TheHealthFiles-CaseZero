using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// quiet instrumental background music. Room 504 has a calm lo-fi track (a more focused one on Day 4),
    /// Caffè Aurora has its own café track. The music steps aside for the main menu, the intro/outro films and
    /// the TV bulletin, and follows the Music volume setting. Tracks live in Resources/Music.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        public static MusicDirector Instance { get; private set; }

        [SerializeField, Range(0f, 1f)] private float baseVolume = 0.32f;
        [SerializeField] private float fadeSeconds = 1.6f;

        private AudioSource a, b;
        private AudioSource current;
        private string currentKey = "";

        public static MusicDirector EnsureExists()
        {
            if (Instance != null) return Instance;
            return new GameObject("MusicDirector").AddComponent<MusicDirector>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            a = MakeSource();
            b = MakeSource();
            current = a;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private AudioSource MakeSource()
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        /// <summary>Which track should play right now ("" = silence).</summary>
        private static string WantedTrack()
        {
            if (MainMenuOverlay.IsActive || IntroBriefingSequence.IsPlaying) return "";
            if (HealthFiles.Day4.FinalOutroSequence.IsPlaying) return "";
            if (OfficeTV.Instance != null && OfficeTV.Instance.IsOn) return "";
            if (HealthFiles.Day2.CafeAuroraScene.IsInside) return "music_cafe";
            int day = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 0;
            return day >= 4 ? "music_final" : "music_office";
        }

        private void Update()
        {
            string want = WantedTrack();
            if (want != currentKey) SwitchTo(want);

            float target = baseVolume * GameSettings.Music;
            if (SoundManager.Instance != null && SoundManager.Instance.IsMuted) target = 0f;
            float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeSeconds);
            AudioSource other = current == a ? b : a;
            current.volume = Mathf.MoveTowards(current.volume, string.IsNullOrEmpty(currentKey) ? 0f : target, step * Mathf.Max(0.05f, target));
            other.volume = Mathf.MoveTowards(other.volume, 0f, step * Mathf.Max(0.05f, baseVolume));
            if (other.isPlaying && other.volume <= 0.001f) other.Stop();
        }

        private void SwitchTo(string key)
        {
            currentKey = key;
            if (string.IsNullOrEmpty(key)) return; // the current source fades out in Update
            AudioClip clip = Resources.Load<AudioClip>("Music/" + key);
            if (clip == null) { currentKey = ""; return; }
            AudioSource next = current == a ? b : a;
            next.clip = clip;
            next.volume = 0f;
            next.time = 0f;
            next.Play();
            current = next;
        }
    }
}
