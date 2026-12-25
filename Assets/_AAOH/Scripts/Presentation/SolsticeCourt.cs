using UnityEngine;

namespace AAOH.Presentation
{
    /// <summary>Physical framing for the courtyard only. UI and tracking cameras are independent.</summary>
    public sealed class SolsticeCourt : MonoBehaviour
    {
        [SerializeField] private Transform inscription, ecliptic, zodiac;
        [SerializeField] private Transform[] west, east;
        [SerializeField] private Transform citadel;
        private Camera lens;
        private float lastAspect;
        private float seconds;

        public void BindModules()
        {
            inscription = transform.Find("Inscription");
            ecliptic = transform.Find("Ecliptic");
            zodiac = transform.Find("Zodiac");
            citadel = transform.Find("Citadel");
            west = Side("West");
            east = Side("East");
        }

        private Transform[] Side(string suffix) => new[]
        {
            transform.Find("Gallery" + suffix), transform.Find("Crown" + suffix),
            transform.Find("Standard" + suffix), transform.Find("Lamp" + suffix)
        };

        private void Awake()
        {
            // Vertex motion carries the flock beyond the resting mesh bounds.
            transform.Find("Swallows").GetComponent<Renderer>().localBounds =
                new Bounds(Vector3.up * 3f, new Vector3(50, 18, 24));
        }

        private void Start()
        {
            lens = Camera.main;
            if (lens != null) Frame(lens.aspect);
        }

        private void LateUpdate()
        {
            if (lens == null) return;
            if (Mathf.Abs(lastAspect - lens.aspect) > .001f) Frame(lens.aspect);
            seconds += Mathf.Min(Time.unscaledDeltaTime, .05f);
            ecliptic.localRotation = Quaternion.Euler(0, 5f * Mathf.Sin(.46f * seconds), seconds * 3f);
            zodiac.localRotation = Quaternion.Euler(4f * Mathf.Sin(.66f * seconds), 0, -seconds * 5f);
        }

        public void Frame(float aspect)
        {
            lastAspect = aspect;
            float width = Mathf.Min(aspect, 1f);
            inscription.localScale = Vector3.one * Mathf.Min(1, width * 1.16f);
            float narrow = 1 - Mathf.InverseLerp(.42f, .98f, width);
            inscription.localPosition = new Vector3(0, 3.855f + .19f * narrow, -1.65f);
            float dial = Mathf.Min(1.045f, width * 1.88f);
            ecliptic.localPosition = zodiac.localPosition = new Vector3(0, 1.685f + narrow*.12f, .35f);
            ecliptic.localScale = zodiac.localScale = Vector3.one * dial;
            citadel.localScale = new Vector3(Mathf.Lerp(.67f, 1, Mathf.InverseLerp(.38f, 1.42f, aspect)), 1, 1);
            Place(west, -1, width);
            Place(east, 1, width);
            // The horizon spans more than 2.4:1. Keep ultra-wide displays inside it.
            var backdrop = transform.Find("Sky");
            backdrop.localScale = new Vector3(Mathf.Max(1f, aspect / 2.4f), 1f, 1f);
        }

        private static void Place(Transform[] side, float sign, float width)
        {
            float column = Mathf.Min(3.19f, width * 3.87f);
            side[0].localPosition = side[1].localPosition = Vector3.right * ((column - 3.19f) * sign);
            side[2].localPosition = Vector3.right * ((Mathf.Min(2.78f, width * 3.53f) - 2.78f) * sign);
            side[2].localPosition += Vector3.down * .51f * (1 - width);
            side[3].localPosition = Vector3.right * ((Mathf.Min(2.28f, width * 2.15f) - 2.28f) * sign);
        }
    }
}
