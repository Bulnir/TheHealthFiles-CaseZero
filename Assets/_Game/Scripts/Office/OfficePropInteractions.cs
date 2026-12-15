using System.Collections;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Tactile micro-interactions for everyday office props (zero conflict with Case 01!):
    /// - Desk Lamp: toggles directional SpotLight shining from the actual shade tip + emissive bulb glow
    /// - Coffee Mug: realistic soft wispy ParticleSystem steam + sip sound + witty detective quips
    /// - Damacana Water Cooler: glug-glug sound + rising air bubbles inside the jug + peer-reviewed hydration tip
    /// - Trash Can: rustle sound + hidden crumpled detective note from the previous investigator!
    /// </summary>
    public class OfficePropInteractions : MonoBehaviour
    {
        public static OfficePropInteractions Instance { get; private set; }

        private Light deskLampLight;
        private Material lampBulbMaterial;
        private readonly System.Collections.Generic.List<Material> lampShadeMaterials = new System.Collections.Generic.List<Material>();
        private Renderer lampBulbRenderer;
        public static void ConfigureReadingLight(Light light)
        {
            if(light==null)return;
            light.type=LightType.Spot;
            light.intensity=0.45f;
            light.range=1.25f;
            light.spotAngle=80f;
            light.innerSpotAngle=8f;
            light.color=new Color(1f,0.91f,0.78f);
            light.shadows=LightShadows.Soft;
        }

        private Transform waterBubbleAnchor;
        private ParticleSystem coffeeSteamParticles;
        private InteractableObject windowInteractable;
        private InteractableObject coffeeInteractable;
        private AudioSource propAudio;
        private AudioClip clipLamp;
        private AudioClip clipSip;
        private AudioClip clipWater;
        private int coffeeIdx;
        private int waterIdx;
        private int trashIdx;
        private Coroutine windowGlanceRoutine;

        private int windowIdx;

        private IEnumerator WindowEyeBreakGlanceRoutine()
        {
            var camCtrl = CameraViewpointController.Instance;
            if (camCtrl != null && !camCtrl.IsCameraLockedByModal && camCtrl.CurrentViewpointId == "Bookshelf")
            {
                Vector3 glancePos = new Vector3(1.90f, 1.54f, -0.45f);
                Vector3 glanceTarget = new Vector3(14.0f, 2.45f, -1.25f);
                camCtrl.SetTemporaryOverridePose(glancePos, Quaternion.LookRotation(glanceTarget - glancePos));
                yield return new WaitForSeconds(2.0f);
                if (!camCtrl.IsCameraLockedByModal && camCtrl.CurrentViewpointId == "Bookshelf")
                {
                    camCtrl.ClearTemporaryOverridePose();
                }
            }
            windowGlanceRoutine = null;
        }

        private static readonly string[] WindowQuips =
        {
            "Investigator: \"What a beautiful day outside... almost makes me want to take a walk instead of reading privacy policies.\"",
            "Investigator: \"Five floors up, sunshine and drifting clouds. Not a bad view for Room 504!\"",
            "Investigator: \"Look at that clear sky — good reminder to rest your eyes away from the monitor once in a while.\""
        };

        private static readonly string[] CoffeeQuips =
        {
            "Investigator: \"Third espresso today... now I'm ready to read a 40-page privacy policy.\"",
            "Investigator: \"Still warm! Nothing pairs better with fact-checking than Italian coffee.\"",
            "Investigator: \"Caffeine level restored. Remember: Source, Evidence, Context!\""
        };

        private static readonly string[] WaterQuips =
        {
            "Investigator: \"Stay hydrated — actual medical advice, 100% peer-reviewed.\"",
            "Investigator: \"Glug, glug... refreshing! Even detectives need water breaks.\"",
            "Investigator: \"Cold tap still works! Better than trusting miracle detox teas online.\""
        };

        private static readonly string[] TrashNotes =
        {
            "Crumpled Sticky Note in Trash: \"Reminder to self — NEVER trust a health blog that has no author name!\"",
            "Crumpled Draft in Trash: \"Note: 4 million viral views ≠ clinical trial. Tell the interns!\"",
            "Crumpled Receipt in Trash: \"PoliMi Cafeteria: 3x Espresso, 1x Croissant. Case Zero fuel.\""
        };

        private void Awake()
        {
            Instance = this;
            propAudio = gameObject.AddComponent<AudioSource>();
            propAudio.playOnAwake = false;
            propAudio.spatialBlend = 0f;
            clipLamp = Resources.Load<AudioClip>("Audio/lamp_switch");
            clipSip = Resources.Load<AudioClip>("Audio/coffee_sip");
            clipWater = Resources.Load<AudioClip>("Audio/water_glug");
        }

        private void Start()
        {
            GameObject lampObj = GameObject.Find("DeskLampReadingLight");
            if (lampObj != null) deskLampLight = lampObj.GetComponent<Light>();

            GameObject bulbObj = GameObject.Find("DeskLampBulbGlow");
            if (bulbObj != null) lampBulbRenderer = bulbObj.GetComponent<Renderer>();
            ConfigureReadingLight(deskLampLight);
            if(lampBulbRenderer!=null)lampBulbMaterial=lampBulbRenderer.material;
            if(deskLampLight!=null && deskLampLight.transform.parent!=null)
            {
                foreach(var renderer in deskLampLight.transform.parent.GetComponentsInChildren<Renderer>(true))
                {
                    if(renderer==lampBulbRenderer)continue;
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        Material original=materials[i];
                        if(original==null || !original.HasProperty("_EmissionColor") || original.GetColor("_EmissionColor").maxColorComponent<.01f)continue;
                        var copy=new Material(original);
                        copy.SetColor("_EmissionColor",new Color(.20f,.17f,.12f));
                        if(copy.HasProperty("_Smoothness"))copy.SetFloat("_Smoothness",.10f);
                        lampShadeMaterials.Add(copy);materials[i]=copy;
                    }
                    renderer.sharedMaterials=materials;
                }
            }

            GameObject mugObj= GameObject.Find("CoffeeMug");
            if (mugObj != null)
            {
                coffeeInteractable = mugObj.GetComponent<InteractableObject>();
                coffeeSteamParticles = AttachWispyCoffeeSteam(mugObj.transform);
                coffeeInteractable?.RefreshCachedRenderers();
            }

            foreach (InteractableObject io in FindObjectsByType<InteractableObject>(FindObjectsSortMode.None))
            {
                if (io != null && io.interactableId == "office_window")
                {
                    windowInteractable = io;
                    break;
                }
            }

            GameObject jugObj = GameObject.Find("Jug_WaterInside");
            if (jugObj != null) waterBubbleAnchor = jugObj.transform;

            SetDeskLampOn(true, playSound: false);

            InteractableObject.OnAnyObjectClicked += HandlePropClicked;
        }

        public void SetDeskLampOn(bool on, bool playSound = false)
        {
            if (playSound && clipLamp != null && propAudio != null)
            {
                propAudio.PlayOneShot(clipLamp, 0.65f);
            }
            if (deskLampLight != null)
            {
                deskLampLight.enabled = on;
            }
            UpdateBulbVisual(on);
        }

        private void OnDestroy()
        {
            InteractableObject.OnAnyObjectClicked -= HandlePropClicked;
            if(lampBulbMaterial!=null)Destroy(lampBulbMaterial);
            foreach(var material in lampShadeMaterials)if(material!=null)Destroy(material);
            lampShadeMaterials.Clear();
        }

        private void HandlePropClicked(InteractableObject obj)
        {
            if (obj == null) return;
            if (Day0TutorialController.Instance != null && Day0TutorialController.Instance.IsActive)
            {
                string id = obj.interactableId;
                if (id == "desk_coffee" || id == "office_water_cooler" || id == "office_window" || id == "desk_trash_can")
                {
                    if (id == "office_water_cooler" && clipWater != null) propAudio.PlayOneShot(clipWater, 0.5f);
                    return;
                }
            }
            switch (obj.interactableId)
            {
                case "desk_lamp":
                    if (clipLamp != null) propAudio.PlayOneShot(clipLamp, 0.65f);
                    if (deskLampLight != null)
                    {
                        deskLampLight.enabled = !deskLampLight.enabled;
                        UpdateBulbVisual(deskLampLight.enabled);
                        MissionManager.Instance?.NotifyStatus(deskLampLight.enabled
                            ? "Desk lamp switched ON."
                            : "Desk lamp switched OFF.");
                    }
                    break;

                case "desk_coffee":
                    if (Case01ShiftManager.Instance != null)
                    {
                        var (activated, focusMsg) = Case01ShiftManager.Instance.ActivateCoffeeFocus();
                        if (activated)
                        {
                            if (clipSip != null) propAudio.PlayOneShot(clipSip, 0.7f);
                            SetCoffeeMugFilledVisual(false);
                        }
                        else
                        {
                            SoundManager.Instance?.Play("ui_click", 0.35f);
                        }
                        MissionManager.Instance?.NotifyStatus(focusMsg);
                    }
                    else
                    {
                        if (clipSip != null) propAudio.PlayOneShot(clipSip, 0.7f);
                        MissionManager.Instance?.NotifyStatus(CoffeeQuips[coffeeIdx % CoffeeQuips.Length]);
                        coffeeIdx++;
                    }
                    break;

                case "office_water_cooler":
                    if (clipWater != null) propAudio.PlayOneShot(clipWater, 0.65f);
                    if (waterBubbleAnchor != null) StartCoroutine(SpawnWaterBubblesRoutine());
                    MissionManager.Instance?.NotifyStatus(ActivateBreakBuff(water: true));
                    break;

                case "desk_trash_can":
                    SoundManager.Instance?.Play("paper_rustle", 0.65f);
                    MissionManager.Instance?.NotifyStatus(TrashNotes[trashIdx % TrashNotes.Length]);
                    trashIdx++;
                    break;

                case "office_window":
                    SoundManager.Instance?.Play("ui_click", 0.35f);
                    if (windowGlanceRoutine != null) StopCoroutine(windowGlanceRoutine);
                    windowGlanceRoutine = StartCoroutine(WindowEyeBreakGlanceRoutine());
                    MissionManager.Instance?.NotifyStatus(ActivateBreakBuff(water: false));
                    break;
            }
        }

        /// <summary>Water cooler / window buff for whichever day is running (Day 1 shift, Day 2-3 SofiaShift, Day 4 clock).</summary>
        private string ActivateBreakBuff(bool water)
        {
            var day4 = HealthFiles.Day4.FinalDayController.Instance;
            if (day4 != null && day4.IsRunning)
            {
                var (_, m4) = water ? day4.ActivateWater() : day4.ActivateWindow();
                return m4;
            }
            var sofia = HealthFiles.Day2.SofiaShift.Instance;
            var sm = Case01ShiftManager.Instance;
            bool case01Running = sm != null && (sm.IsShiftRunning || sm.HasPendingSupervisorCall);
            if (!case01Running && sofia != null && sofia.IsRunning)
            {
                var (_, m2) = water ? sofia.ActivateWater() : sofia.ActivateWindow();
                return m2;
            }
            if (sm != null)
            {
                var (_, m1) = water ? sm.ActivateWaterHydration() : sm.ActivateWindowEyeBreak();
                return m1;
            }
            return water ? WaterQuips[waterIdx++ % WaterQuips.Length] : WindowQuips[windowIdx++ % WindowQuips.Length];
        }

        public void ResetPropsForNewShift()
        {
            SetCoffeeMugFilledVisual(true);
            windowInteractable?.SetInteractionEnabled(true);
        }

        public void SetCoffeeMugFilledVisual(bool filled)
        {
            OfficeWorldEnricher.Instance?.SetCoffeeMugFilled(filled);
            if (coffeeSteamParticles != null)
            {
                if (filled && !coffeeSteamParticles.isPlaying) coffeeSteamParticles.Play();
                else if (!filled && coffeeSteamParticles.isPlaying) coffeeSteamParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (coffeeInteractable != null)
            {
                coffeeInteractable.displayLabel = filled
                    ? "Italian Espresso Mug (1× Caffeine Focus)"
                    : "Empty Coffee Mug";
            }
        }

        private void UpdateBulbVisual(bool isOn)
        {
            if (lampBulbRenderer == null) return;
            Color c = isOn ? new Color(.82f,.78f,.68f) : new Color(.65f,.65f,.62f);
            Material mat = lampBulbMaterial;
            if(mat==null)return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .10f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", isOn ? new Color(.22f,.18f,.12f) : Color.black);
            }
            foreach(var shade in lampShadeMaterials)if(shade!=null)shade.SetColor("_EmissionColor",isOn?new Color(.20f,.17f,.12f):Color.black);
        }

        /// <summary>
        /// Creates a soft, realistic translucent wispy steam ParticleSystem rising gently from the coffee mug!
        /// </summary>
        private static ParticleSystem AttachWispyCoffeeSteam(Transform mug)
        {
            GameObject psObj = new GameObject("CoffeeWispySteam");
            psObj.transform.SetParent(mug, false);
            psObj.transform.localPosition = new Vector3(0f, 0.095f, 0f);

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.035f, 0.065f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.060f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 0.99f, 0.96f, 0.22f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 4.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.022f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(0.5f, 1.35f),
                new Keyframe(1f, 2.0f)
            ));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.24f, 0.25f), new GradientAlphaKey(0.10f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = g;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.025f;
            noise.frequency = 0.9f;

            // Soft radial Gaussian alpha texture for silky steam wisps (zero bubble edges!)
            Texture2D softTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float r2 = dx * dx + dy * dy;
                    float a = Mathf.Clamp01(Mathf.Exp(-r2 * 3.8f) * (1f - r2));
                    softTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            softTex.Apply();

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = new Material(sh);
            mat.mainTexture = softTex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", softTex);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.material = mat;
            return ps;
        }

        private IEnumerator SpawnWaterBubblesRoutine()
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = waterBubbleAnchor.position + new Vector3(Random.Range(-0.04f, 0.04f), -0.07f, Random.Range(-0.04f, 0.04f));
                StartCoroutine(FloatBubbleRoutine(pos, 0.016f, 0.20f, 0.70f));
                yield return new WaitForSeconds(0.15f);
            }
        }

        private static IEnumerator FloatBubbleRoutine(Vector3 startPos, float size, float riseMeters, float duration)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(b.GetComponent<Collider>());
            b.transform.position = startPos;
            b.transform.localScale = Vector3.one * size;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.85f, 0.96f, 1f));
            b.GetComponent<Renderer>().material = m;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                b.transform.position = startPos + new Vector3(Mathf.Sin(t * 10f) * 0.008f, riseMeters * t, 0f);
                yield return null;
            }
            Destroy(b);
            Destroy(m);
        }
    }
}
