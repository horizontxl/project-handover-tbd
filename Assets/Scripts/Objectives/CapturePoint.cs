using MilitarySandbox.Units;
using UnityEngine;

namespace MilitarySandbox.Objectives
{
    public enum ControlState
    {
        Neutral,
        NATO,
        Pact
    }

    /// <summary>
    /// Strategic battle point (city, base, airport) that can be captured by nearby vehicles.
    /// </summary>
    public class CapturePoint : MonoBehaviour
    {
        [SerializeField] private string pointName = "Strategic Point";
        [SerializeField] private float captureRadius = 6f;
        [SerializeField] private float captureDuration = 5f;
        [SerializeField] private ControlState initialOwner = ControlState.Neutral;

        private Renderer _renderer;
        private Material _runtimeMaterial;

        public string PointName => pointName;
        public ControlState Owner { get; private set; }
        public float CaptureProgress { get; private set; } // -1 (Pact) to +1 (NATO)
        public bool IsContested { get; private set; }

        private void Awake()
        {
            Owner = initialOwner;
            CaptureProgress = initialOwner == ControlState.NATO ? 1f : initialOwner == ControlState.Pact ? -1f : 0f;

            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _runtimeMaterial = new Material(_renderer.sharedMaterial);
                _renderer.sharedMaterial = _runtimeMaterial;
                UpdateVisualColor();
            }
        }

        private void Update()
        {
            int natoCount = 0;
            int pactCount = 0;

            var units = FindObjectsByType<VehicleUnit>();
            for (int i = 0; i < units.Length; i++)
            {
                var u = units[i];
                if (u == null) continue;

                float dist = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(u.transform.position.x, 0f, u.transform.position.z));

                if (dist <= captureRadius)
                {
                    if (u.Faction == Faction.NATO) natoCount++;
                    else if (u.Faction == Faction.Pact) pactCount++;
                }
            }

            IsContested = natoCount > 0 && pactCount > 0;
            if (IsContested || (natoCount == 0 && pactCount == 0)) return;

            float delta = (Time.deltaTime / Mathf.Max(0.1f, captureDuration));
            if (natoCount > 0)
            {
                CaptureProgress = Mathf.Clamp(CaptureProgress + delta, -1f, 1f);
                if (CaptureProgress >= 1f) Owner = ControlState.NATO;
                else if (CaptureProgress > 0f && Owner == ControlState.Pact) Owner = ControlState.Neutral;
            }
            else if (pactCount > 0)
            {
                CaptureProgress = Mathf.Clamp(CaptureProgress - delta, -1f, 1f);
                if (CaptureProgress <= -1f) Owner = ControlState.Pact;
                else if (CaptureProgress < 0f && Owner == ControlState.NATO) Owner = ControlState.Neutral;
            }

            UpdateVisualColor();
        }

        private void UpdateVisualColor()
        {
            if (_runtimeMaterial == null) return;

            if (Owner == ControlState.NATO)
                _runtimeMaterial.color = new Color(0.2f, 0.5f, 0.95f);
            else if (Owner == ControlState.Pact)
                _runtimeMaterial.color = new Color(0.9f, 0.25f, 0.25f);
            else
                _runtimeMaterial.color = new Color(0.75f, 0.75f, 0.75f);
        }
    }
}
