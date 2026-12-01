using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Synthesizes tactile PCM audio clips at runtime for Case 01 (stamp thud, dot-matrix citation printer,
    /// red-thread link ping, malware alarm, firewall purge, coffee focus chime, urgent clock tick).
    /// Synced automatically with SoundManager's MasterVolume and IsMuted settings.
    /// </summary>
    public class Case01AudioSynth : MonoBehaviour
    {
        public static Case01AudioSynth Instance { get; private set; }

        private AudioSource synthSource;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            synthSource = gameObject.AddComponent<AudioSource>();
            synthSource.playOnAwake = false;
            synthSource.spatialBlend = 0f;

            BuildAllClips();
        }

        private void BuildAllClips()
        {
            clips["stamp_thud"]        = MakeStampThud();
            clips["citation_print"]    = MakeCitationPrint();
            clips["discrepancy_match"] = MakeDiscrepancyMatch();
            clips["popup_spawn"]       = MakePopupSpawn();
            clips["malware_alarm"]     = MakeMalwareAlarm();
            clips["firewall_purge"]    = MakeFirewallPurge();
            clips["focus_boost"]       = MakeFocusBoost();
            clips["urgent_tick"]       = MakeUrgentTick();
            clips["monitor_enter"]     = MakeMonitorWhoosh(true);
            clips["monitor_exit"]      = MakeMonitorWhoosh(false);
            clips["cable_unplug"]      = MakeCableLatch(false);
            clips["cable_plug"]        = MakeCableLatch(true);
            clips["usb_in"]            = MakeUsbChime(true);
            clips["usb_out"]           = MakeUsbChime(false);
            clips["bios_beep"]         = MakeBiosBeep();
            clips["module_install"]    = MakeModuleInstall();
            clips["c2_static"]         = MakeC2Static();
            clips["footstep_a"]        = MakeFootstep(0.95f);
            clips["footstep_b"]        = MakeFootstep(1.06f);
            clips["pc_power_on"]       = MakePcPowerOn();
            clips["os_chime"]          = MakeOsStartupChime();
            clips["verify_tick"]       = MakeVerifyTick();
            clips["neutral_bump"]      = MakeNeutralBump();
            clips["stamp_success"]     = MakeStampSuccess(false);
            clips["stamp_bonus"]       = MakeStampSuccess(true);
        }

        public void PlayStampThud()        => Play("stamp_thud", 0.85f);
        public void PlayCitationPrint()    => Play("citation_print", 0.72f);
        public void PlayDiscrepancyMatch() => Play("discrepancy_match", 0.75f);
        public void PlayVerifyTick()       => Play("verify_tick", 0.72f);
        public void PlayNeutralBump()      => Play("neutral_bump", 0.50f);
        public void PlayStampSuccess(bool bonus = false) => Play(bonus ? "stamp_bonus" : "stamp_success", bonus ? 0.68f : 0.56f);
        public void PlayPopupSpawn()       => Play("popup_spawn", 0.55f);
        public void PlayMalwareAlarm()     => Play("malware_alarm", 0.75f);
        public void PlayFirewallPurge()    => Play("firewall_purge", 0.80f);
        public void PlayFocusBoost()       => Play("focus_boost", 0.75f);
        public void PlayUrgentTick()       => Play("urgent_tick", 0.42f);
        public void PlayMonitorHum(bool entering) => Play(entering ? "monitor_enter" : "monitor_exit", 0.55f);
        public void PlayCableUnplug()      => Play("cable_unplug", 0.82f);
        public void PlayCablePlug()        => Play("cable_plug", 0.82f);
        public void PlayUsbEvent(bool connected) => Play(connected ? "usb_in" : "usb_out", 0.70f);
        public void PlayBiosBeep()         => Play("bios_beep", 0.65f);
        public void PlayModuleInstall()    => Play("module_install", 0.78f);
        public void PlayC2Static()         => Play("c2_static", 0.45f);
        public void PlayFootstep(bool alternate) => Play(alternate ? "footstep_b" : "footstep_a", 0.36f);
        public void PlayPcPowerOn()        => Play("pc_power_on", 0.72f);
        public void PlayOsStartupChime()   => Play("os_chime", 0.62f);

        private void Play(string key, float volume)
        {
            if (synthSource == null) return;
            if (SoundManager.Instance != null && SoundManager.Instance.IsMuted) return;

            float master = SoundManager.Instance != null ? SoundManager.Instance.MasterVolume : 1f;
            if (clips.TryGetValue(key, out AudioClip clip) && clip != null)
            {
                synthSource.PlayOneShot(clip, volume * master);
            }
        }

        private static AudioClip MakeClip(string name, float durationSec, System.Func<float, float, float> sampleFn)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * durationSec));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / (count - 1);
                data[i] = Mathf.Clamp(sampleFn(t, u), -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeStampThud()
        {
            return MakeClip("synth_stamp_thud", 0.16f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 28f);
                float bodyFreq = Mathf.Lerp(145f, 52f, Mathf.Clamp01(t / 0.08f));
                float thud = Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * env * 0.75f;
                float snap = (t < 0.025f) ? (Mathf.Sin(t * 2200f) * (1f - t / 0.025f) * 0.35f) : 0f;
                return thud + snap;
            });
        }

        private static AudioClip MakeCitationPrint()
        {
            return MakeClip("synth_citation_print", 0.44f, (t, u) =>
            {
                // Rapid dot-matrix bursts (6 bursts across 0.44s)
                float cycle = (t * 14f) % 1f;
                float burstEnv = (cycle < 0.55f) ? 1f : 0.12f;
                float globalEnv = Mathf.Sin(Mathf.PI * u);
                float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 540f * t));
                float grit = Mathf.Sin(2f * Mathf.PI * 1380f * t) * 0.4f;
                return (sq * 0.35f + grit) * burstEnv * globalEnv * 0.55f;
            });
        }

        private static AudioClip MakeDiscrepancyMatch()
        {
            return MakeClip("synth_discrepancy_match", 0.24f, (t, u) =>
            {
                float freq = t < 0.10f ? 660f : 990f;
                float localT = t < 0.10f ? t : (t - 0.10f);
                float env = Mathf.Exp(-localT * 18f);
                return (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f +
                        Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.22f) * env;
            });
        }

        private static AudioClip MakePopupSpawn()
        {
            return MakeClip("synth_popup_spawn", 0.12f, (t, u) =>
            {
                float freq = t < 0.055f ? 880f : 1175f;
                float env = (1f - u) * 0.6f;
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            });
        }

        private static AudioClip MakeMalwareAlarm()
        {
            return MakeClip("synth_malware_alarm", 0.34f, (t, u) =>
            {
                float mod = Mathf.Sin(2f * Mathf.PI * 18f * t);
                float freq = 320f + mod * 95f;
                float saw = 2f * ((t * freq) % 1f) - 1f;
                float env = (1f - u * 0.65f) * 0.5f;
                return saw * env;
            });
        }

        private static AudioClip MakeFirewallPurge()
        {
            return MakeClip("synth_firewall_purge", 0.36f, (t, u) =>
            {
                float freq = Mathf.Lerp(440f, 1046f, u);
                float env = Mathf.Sin(Mathf.PI * u) * 0.65f;
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)) * env;
            });
        }

        private static AudioClip MakeFocusBoost()
        {
            return MakeClip("synth_focus_boost", 0.42f, (t, u) =>
            {
                float env = Mathf.Sin(Mathf.PI * u) * Mathf.Exp(-u * 1.2f);
                float c5 = Mathf.Sin(2f * Mathf.PI * 523.25f * t);
                float e5 = Mathf.Sin(2f * Mathf.PI * 659.25f * t);
                float g5 = Mathf.Sin(2f * Mathf.PI * 783.99f * t);
                return (c5 + e5 * 0.8f + g5 * 0.6f) * 0.28f * env;
            });
        }

        private static AudioClip MakeUrgentTick()
        {
            return MakeClip("synth_urgent_tick", 0.055f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 85f);
                return Mathf.Sin(2f * Mathf.PI * 1450f * t) * env * 0.6f;
            });
        }

        private static AudioClip MakeMonitorWhoosh(bool entering)
        {
            return MakeClip("synth_monitor_whoosh", 0.18f, (t, u) =>
            {
                float freq = entering ? Mathf.Lerp(180f, 540f, u) : Mathf.Lerp(480f, 160f, u);
                float env = Mathf.Sin(Mathf.PI * u) * 0.35f;
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            });
        }

        private static AudioClip MakeCableLatch(bool plugging)
        {
            return MakeClip(plugging ? "synth_cable_plug" : "synth_cable_unplug", 0.14f, (t, u) =>
            {
                float clickAt = plugging ? 0.08f : 0.02f;
                float d = Mathf.Abs(t - clickAt);
                float latch = Mathf.Exp(-d * 140f) * Mathf.Sin(2f * Mathf.PI * (plugging ? 1850f : 1350f) * t) * 0.8f;
                float slide = Mathf.Sin(2f * Mathf.PI * (plugging ? Mathf.Lerp(260f, 620f, u) : Mathf.Lerp(520f, 190f, u)) * t) * (1f - u) * 0.25f;
                return latch + slide;
            });
        }

        private static AudioClip MakeUsbChime(bool connected)
        {
            return MakeClip(connected ? "synth_usb_in" : "synth_usb_out", 0.24f, (t, u) =>
            {
                float f1 = connected ? 523.25f : 783.99f;
                float f2 = connected ? 783.99f : 440.00f;
                float freq = t < 0.10f ? f1 : f2;
                float lt = t < 0.10f ? t : (t - 0.10f);
                float env = Mathf.Exp(-lt * 16f) * 0.55f;
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            });
        }

        private static AudioClip MakeBiosBeep()
        {
            return MakeClip("synth_bios_beep", 0.16f, (t, u) =>
            {
                float env = (u < 0.08f ? u / 0.08f : (u > 0.85f ? (1f - u) / 0.15f : 1f)) * 0.45f;
                return Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1000f * t)) * env * 0.65f;
            });
        }

        private static AudioClip MakeModuleInstall()
        {
            return MakeClip("synth_module_install", 0.34f, (t, u) =>
            {
                float freq = t < 0.10f ? 523.25f : (t < 0.20f ? 659.25f : 1046.50f);
                float lt = t < 0.10f ? t : (t < 0.20f ? t - 0.10f : t - 0.20f);
                float env = Mathf.Exp(-lt * 14f) * 0.55f;
                return (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)) * env;
            });
        }

        private static AudioClip MakeC2Static()
        {
            return MakeClip("synth_c2_static", 0.22f, (t, u) =>
            {
                float burst = Mathf.Sin(2f * Mathf.PI * 220f * t) * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 42f * t));
                float mod = Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.35f;
                float env = Mathf.Sin(Mathf.PI * u) * 0.4f;
                return (burst * 0.6f + mod) * env;
            });
        }

        private static AudioClip MakeFootstep(float pitchScale)
        {
            return MakeClip($"synth_footstep_{pitchScale:0.00}", 0.11f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 36f);
                float bodyFreq = Mathf.Lerp(95f, 42f, Mathf.Clamp01(t / 0.06f)) * pitchScale;
                float thud = Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * env * 0.70f;
                float scuff = Mathf.Sin(2f * Mathf.PI * 520f * pitchScale * t) *
                              Mathf.Sin(2f * Mathf.PI * 193f * t) *
                              Mathf.Exp(-t * 58f) * 0.16f;
                return thud + scuff;
            });
        }

        private static AudioClip MakePcPowerOn()
        {
            return MakeClip("synth_pc_power_on", 0.90f, (t, u) =>
            {
                float snap = t < 0.03f
                    ? Mathf.Sin(2f * Mathf.PI * 1620f * t) * (1f - t / 0.03f) * 0.62f
                    : 0f;
                float humFreq = Mathf.Lerp(70f, 180f, Mathf.SmoothStep(0f, 1f, u));
                float humEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.15f)) * (1f - u * 0.35f);
                float hum = Mathf.Sin(2f * Mathf.PI * humFreq * t) * humEnv * 0.34f;
                float air = Mathf.Sin(2f * Mathf.PI * 410f * t) * Mathf.Sin(2f * Mathf.PI * 1170f * t) *
                            Mathf.Clamp01(u * 3f) * (1f - u) * 0.16f;
                return snap + hum + air;
            });
        }

        private static AudioClip MakeOsStartupChime()
        {
            return MakeClip("synth_os_chime", 0.95f, (t, u) =>
            {
                float sample = 0f;
                float[] freqs = { 523.25f, 659.25f, 783.99f };
                float[] starts = { 0.00f, 0.14f, 0.28f };
                for (int i = 0; i < 3; i++)
                {
                    if (t < starts[i]) continue;
                    float lt = t - starts[i];
                    float atk = Mathf.Clamp01(lt / 0.018f);
                    float env = atk * Mathf.Exp(-lt * 4.4f);
                    float fundamental = Mathf.Sin(2f * Mathf.PI * freqs[i] * lt);
                    float overtone = Mathf.Sin(2f * Mathf.PI * freqs[i] * 2f * lt) * 0.22f;
                    sample += (fundamental + overtone) * env * 0.34f;
                }
                return sample;
            });
        }

        private static AudioClip MakeVerifyTick()
        {
            // Tactile pen-tick + crisp ascending major-third confirmation bell
            return MakeClip("synth_verify_tick", 0.24f, (t, u) =>
            {
                float click = t < 0.018f ? Mathf.Sin(2f * Mathf.PI * 1950f * t) * (1f - t / 0.018f) * 0.30f : 0f;
                float n1 = Mathf.Sin(2f * Mathf.PI * 587.33f * t) * Mathf.Exp(-t * 22f) * 0.45f; // D5
                float n2 = t >= 0.065f
                    ? (Mathf.Sin(2f * Mathf.PI * 783.99f * (t - 0.065f)) * 0.55f +
                       Mathf.Sin(2f * Mathf.PI * 1567.98f * (t - 0.065f)) * 0.16f) * Mathf.Exp(-(t - 0.065f) * 16f)
                    : 0f; // G5
                return click + n1 + n2;
            });
        }

        private static AudioClip MakeNeutralBump()
        {
            // Soft muted wooden tap — gentle non-punishing "no relation" feedback
            return MakeClip("synth_neutral_bump", 0.11f, (t, u) =>
            {
                float env = Mathf.Exp(-t * 34f);
                float freq = Mathf.Lerp(260f, 175f, u);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            });
        }

        private static AudioClip MakeStampSuccess(bool bonus)
        {
            float dur = bonus ? 0.46f : 0.32f;
            return MakeClip(bonus ? "synth_stamp_bonus" : "synth_stamp_success", dur, (t, u) =>
            {
                float sample = 0f;
                float[] freqs = bonus ? new[] { 523.25f, 659.25f, 783.99f, 1046.5f } : new[] { 523.25f, 659.25f, 783.99f };
                float[] starts = bonus ? new[] { 0.04f, 0.11f, 0.18f, 0.25f } : new[] { 0.04f, 0.11f, 0.18f };
                for (int i = 0; i < freqs.Length; i++)
                {
                    if (t < starts[i]) continue;
                    float lt = t - starts[i];
                    float env = Mathf.Clamp01(lt / 0.012f) * Mathf.Exp(-lt * 10.5f);
                    sample += (Mathf.Sin(2f * Mathf.PI * freqs[i] * lt) +
                               Mathf.Sin(2f * Mathf.PI * freqs[i] * 2f * lt) * 0.18f) * env * 0.26f;
                }
                return sample;
            });
        }
    }
}
