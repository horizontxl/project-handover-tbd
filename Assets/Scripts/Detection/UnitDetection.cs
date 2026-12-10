using System;
using System.Collections.Generic;
using MilitarySandbox.Units;
using UnityEngine;

namespace MilitarySandbox.Detection
{
    [Serializable]
    public struct DetectionConeConfig
    {
        public string label;
        [Tooltip("Total field-of-view angle in degrees.")]
        [Range(5f, 180f)] public float fovAngle;
        [Tooltip("Base detection range in meters on open terrain.")]
        public float baseRange;
        [Tooltip("Yaw offset in degrees relative to the vehicle forward direction.")]
        [Range(-180f, 180f)] public float yawOffset;
        public Color debugColor;
    }

    /// <summary>
    /// Handles directional Line-of-Sight detection cones (Gunner + Commander side sights)
    /// with obstacle occlusion and terrain/forest concealment multipliers.
    /// </summary>
    [RequireComponent(typeof(VehicleUnit))]
    public class UnitDetection : MonoBehaviour
    {
        [Header("Detection Cones")]
        [SerializeField] private DetectionConeConfig[] cones =
        {
            new DetectionConeConfig
            {
                label = "Gunner",
                fovAngle = 26f,
                baseRange = 36f,
                yawOffset = 0f,
                debugColor = new Color(0.1f, 0.85f, 1f, 0.85f)
            },
            new DetectionConeConfig
            {
                label = "Commander Left",
                fovAngle = 95f,
                baseRange = 18f,
                yawOffset = -75f,
                debugColor = new Color(0.25f, 1f, 0.45f, 0.75f)
            },
            new DetectionConeConfig
            {
                label = "Commander Right",
                fovAngle = 95f,
                baseRange = 18f,
                yawOffset = 75f,
                debugColor = new Color(0.25f, 1f, 0.45f, 0.75f)
            }
        };

        [Header("Line of Sight")]
        [SerializeField] private float eyeHeight = 1.0f;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private float scanInterval = 0.15f;

        private VehicleUnit _selfUnit;
        private float _nextScanTime;

        private readonly List<VehicleUnit> _directSpottedEnemies = new List<VehicleUnit>();

        public IReadOnlyList<DetectionConeConfig> Cones => cones;
        public IReadOnlyList<VehicleUnit> DirectSpottedEnemies => _directSpottedEnemies;
        public float CurrentObserverMultiplier { get; private set; } = 1f;

        public event Action<VehicleUnit> OnEnemySpotted;

        private void Awake()
        {
            _selfUnit = GetComponent<VehicleUnit>();
        }

        private void Update()
        {
            if (Time.time < _nextScanTime) return;
            _nextScanTime = Time.time + scanInterval;

            ScanForEnemies();
        }

        public void ScanForEnemies()
        {
            _directSpottedEnemies.Clear();
            CurrentObserverMultiplier = TerrainZone.GetObserverMultiplierAt(transform.position);

            var allUnits = FindObjectsByType<VehicleUnit>();
            for (int i = 0; i < allUnits.Length; i++)
            {
                var target = allUnits[i];
                if (target == null || target == _selfUnit || target.Faction == _selfUnit.Faction)
                    continue;

                if (CanDetectTarget(target))
                {
                    _directSpottedEnemies.Add(target);
                    OnEnemySpotted?.Invoke(target);
                }
            }
        }

        public bool CanDetectTarget(VehicleUnit target)
        {
            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPos = target.transform.position + Vector3.up * eyeHeight;
            Vector3 toTargetFlat = Vector3.ProjectOnPlane(targetPos - origin, Vector3.up);
            float dist = toTargetFlat.magnitude;

            if (dist < 0.01f) return true;

            float targetConcealment = TerrainZone.GetTargetConcealmentAt(target.transform.position);
            float combinedMultiplier = CurrentObserverMultiplier * targetConcealment;

            bool inAnyCone = false;
            for (int i = 0; i < cones.Length; i++)
            {
                float effectiveRange = cones[i].baseRange * combinedMultiplier;
                if (dist > effectiveRange) continue;

                Vector3 coneDir = Quaternion.Euler(0f, cones[i].yawOffset, 0f) * transform.forward;
                float angle = Vector3.Angle(coneDir, toTargetFlat);
                if (angle <= cones[i].fovAngle * 0.5f)
                {
                    inAnyCone = true;
                    break;
                }
            }

            if (!inAnyCone) return false;

            // Check Line of Sight occlusion against obstacles (ignore units themselves).
            Vector3 dir = (targetPos - origin).normalized;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, dist, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                var hitUnit = hit.collider.GetComponentInParent<VehicleUnit>();
                if (hitUnit != target)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Effective range of a specific cone after applying the unit's current terrain multiplier.
        /// </summary>
        public float GetEffectiveConeRange(int coneIndex)
        {
            if (coneIndex < 0 || coneIndex >= cones.Length) return 0f;
            return cones[coneIndex].baseRange * CurrentObserverMultiplier;
        }
    }
}
