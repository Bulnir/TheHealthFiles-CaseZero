using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// Visual Paper-Jam indicator on the 3D Office Printer.
    /// Blinks an orange/red error LED and subtly shakes the jammed paper sticking out of the tray
    /// until the player clears the jam in the mini-game.
    /// </summary>
    public class PrinterJamEffect : MonoBehaviour
    {
        public static PrinterJamEffect Instance { get; private set; }

        [SerializeField] private Renderer ledRenderer;
        [SerializeField] private Transform jammedPaperTransform;

        private bool isJammed = true;
        private Vector3 paperBaseLocalPos;
        private Quaternion paperBaseLocalRot;

        public bool IsJammed => isJammed;
        public event System.Action OnJamCleared;

        public void Configure(Renderer led, Transform jammedPaper)
        {
            ledRenderer = led;
            jammedPaperTransform = jammedPaper;
        }

        private void Awake()
        {
            Instance = this;
            if (jammedPaperTransform != null)
            {
                paperBaseLocalPos = jammedPaperTransform.localPosition;
                paperBaseLocalRot = jammedPaperTransform.localRotation;
            }
        }

        private void Update()
        {
            if (ledRenderer != null)
            {
                Color c;
                if (isJammed)
                {
                    bool blink = Mathf.FloorToInt(Time.time * 4.5f) % 2 == 0;
                    c = blink ? new Color(1f, 0.28f, 0.08f) : new Color(0.28f, 0.08f, 0.04f);
                }
                else
                {
                    c = new Color(0.18f, 0.90f, 0.36f);
                }

                if (ledRenderer.material.HasProperty("_BaseColor"))
                    ledRenderer.material.SetColor("_BaseColor", c);
                else
                    ledRenderer.material.color = c;
            }

            if (jammedPaperTransform != null)
            {
                jammedPaperTransform.gameObject.SetActive(isJammed);
                if (isJammed)
                {
                    float jitter = Mathf.Sin(Time.time * 18f) * 0.002f;
                    jammedPaperTransform.localPosition = paperBaseLocalPos + new Vector3(jitter, 0f, 0f);
                    jammedPaperTransform.localRotation = paperBaseLocalRot * Quaternion.Euler(0f, Mathf.Sin(Time.time * 12f) * 1.4f, 0f);
                }
            }
        }

        public void ClearJam()
        {
            isJammed = false;
            if (jammedPaperTransform != null)
            {
                jammedPaperTransform.gameObject.SetActive(false);
            }
            InteractableObject inter = GetComponent<InteractableObject>();
            if (inter != null)
            {
                inter.displayLabel = "Office Printer (Online — Ready)";
            }
            OnJamCleared?.Invoke();
        }

        // ------------------------------------------------------------------ the page prints slowly

        private Transform printedPaper;
        public bool HasPrintoutReady { get; private set; }
        public bool IsPrinting { get; private set; }

        /// <summary>After a jam: the printer hums for a moment and the page slides out. Then it waits in the tray.</summary>
        public void PrintPage(float seconds, System.Action onReady)
        {
            StartCoroutine(PrintRoutine(seconds, onReady));
        }

        private System.Collections.IEnumerator PrintRoutine(float seconds, System.Action onReady)
        {
            IsPrinting = true;
            InteractableObject inter = GetComponent<InteractableObject>();
            if (inter != null) inter.displayLabel = "Office Printer (Printing...)";
            if (printedPaper == null && jammedPaperTransform != null)
            {
                printedPaper = Instantiate(jammedPaperTransform.gameObject, jammedPaperTransform.parent).transform;
                printedPaper.name = "PrintedPage";
            }
            Vector3 fullScale = jammedPaperTransform != null ? jammedPaperTransform.localScale : Vector3.one;
            if (printedPaper != null)
            {
                printedPaper.gameObject.SetActive(true);
                printedPaper.localPosition = paperBaseLocalPos;
                printedPaper.localRotation = paperBaseLocalRot;
            }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (printedPaper != null)
                    printedPaper.localScale = new Vector3(fullScale.x, fullScale.y, fullScale.z) * Mathf.Lerp(0.15f, 1f, k);
                if (ledRenderer != null)
                {
                    bool blink = Mathf.FloorToInt(Time.time * 8f) % 2 == 0;
                    Color c = blink ? new Color(0.18f, 0.90f, 0.36f) : new Color(0.05f, 0.25f, 0.10f);
                    if (ledRenderer.material.HasProperty("_BaseColor")) ledRenderer.material.SetColor("_BaseColor", c);
                }
                yield return null;
            }
            if (printedPaper != null) printedPaper.localScale = fullScale;
            IsPrinting = false;
            HasPrintoutReady = true;
            if (inter != null) inter.displayLabel = "Office Printer (Printout ready)";
            onReady?.Invoke();
        }

        /// <summary>The player picked the page up.</summary>
        public void TakePrintout()
        {
            HasPrintoutReady = false;
            if (printedPaper != null) printedPaper.gameObject.SetActive(false);
            InteractableObject inter = GetComponent<InteractableObject>();
            if (inter != null) inter.displayLabel = "Office Printer (Online — Ready)";
        }

        public void TriggerJamAgain()
        {
            isJammed = true;
            if (jammedPaperTransform != null)
            {
                jammedPaperTransform.gameObject.SetActive(true);
            }
            InteractableObject inter = GetComponent<InteractableObject>();
            if (inter != null)
            {
                inter.displayLabel = "Office Printer (WARNING: PAPER JAM! Click to Fix)";
            }
        }
    }
}
