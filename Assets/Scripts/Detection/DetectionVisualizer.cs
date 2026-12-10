using System.Collections.Generic;
using MilitarySandbox.Units;
using UnityEngine;

namespace MilitarySandbox.Detection
{
    /// <summary>
    /// Renders Gunner/Commander detection cones and the Radio Circle in Play Mode
    /// using lightweight LineRenderers when the unit is selected.
    /// </summary>
    [RequireComponent(typeof(VehicleUnit))]
    [RequireComponent(typeof(UnitDetection))]
    public class DetectionVisualizer : MonoBehaviour
    {
        [SerializeField] private bool showOnlyWhenSelected = true;
        [SerializeField] private float lineYOffset = 0.15f;
        [SerializeField] private int coneArcSegments = 18;
        [SerializeField] private int radioCircleSegments = 48;
        [SerializeField] private Color radioCircleColor = new Color(1f, 1f, 1f, 0.4f);

        private VehicleUnit _unit;
        private UnitDetection _detection;
        private RadioComms _radio;
        private readonly List<LineRenderer> _coneLines = new List<LineRenderer>();
        private LineRenderer _radioLine;
        private Material _lineMaterial;

        private void Awake()
        {
            _unit = GetComponent<VehicleUnit>();
            _detection = GetComponent<UnitDetection>();
            _radio = GetComponent<RadioComms>();

            _lineMaterial = new Material(Shader.Find("Sprites/Default"));
            BuildLineRenderers();
        }

        private void BuildLineRenderers()
        {
            var cones = _detection.Cones;
            for (int i = 0; i < cones.Count; i++)
            {
                var lr = CreateLine($"Cone_{cones[i].label}", cones[i].debugColor, 0.08f, true);
                _coneLines.Add(lr);
            }

            if (_radio != null)
            {
                _radioLine = CreateLine("RadioCircle", radioCircleColor, 0.06f, true);
            }
        }

        private LineRenderer CreateLine(string objName, Color color, float width, bool loop)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sharedMaterial = _lineMaterial;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private void LateUpdate()
        {
            bool visible = !showOnlyWhenSelected || _unit.IsSelected;

            var cones = _detection.Cones;
            for (int i = 0; i < _coneLines.Count && i < cones.Count; i++)
            {
                var lr = _coneLines[i];
                lr.enabled = visible;
                if (visible)
                {
                    DrawCone(lr, cones[i], _detection.GetEffectiveConeRange(i));
                }
            }

            if (_radioLine != null && _radio != null)
            {
                _radioLine.enabled = visible;
                if (visible)
                {
                    DrawCircle(_radioLine, _radio.RadioRange);
                }
            }
        }

        private void DrawCone(LineRenderer lr, DetectionConeConfig cone, float range)
        {
            int count = coneArcSegments + 2;
            lr.positionCount = count;

            Vector3 origin = transform.position + Vector3.up * lineYOffset;
            lr.SetPosition(0, origin);

            float halfFov = cone.fovAngle * 0.5f;
            float baseYaw = transform.eulerAngles.y + cone.yawOffset;

            for (int i = 0; i <= coneArcSegments; i++)
            {
                float t = i / (float)coneArcSegments;
                float angle = baseYaw - halfFov + cone.fovAngle * t;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                lr.SetPosition(i + 1, origin + dir * range);
            }
        }

        private void DrawCircle(LineRenderer lr, float radius)
        {
            lr.positionCount = radioCircleSegments;
            Vector3 origin = transform.position + Vector3.up * lineYOffset;

            for (int i = 0; i < radioCircleSegments; i++)
            {
                float angle = (i / (float)radioCircleSegments) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                lr.SetPosition(i, origin + offset);
            }
        }
    }
}
