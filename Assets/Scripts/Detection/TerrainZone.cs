using System.Collections.Generic;
using UnityEngine;

namespace MilitarySandbox.Detection
{
    public enum TerrainType
    {
        Open,
        Forest,
        DenseForest,
        City
    }

    /// <summary>
    /// Defines a terrain area (e.g. Forest) that shrinks detection range for units inside it
    /// and provides concealment against outside observers, enabling ambushes.
    /// </summary>
    public class TerrainZone : MonoBehaviour
    {
        private static readonly List<TerrainZone> ActiveZones = new List<TerrainZone>();

        [SerializeField] private TerrainType terrainType = TerrainType.Forest;
        [Range(0.1f, 1f)]
        [SerializeField] private float observerRangeMultiplier = 0.35f;
        [Range(0.1f, 1f)]
        [SerializeField] private float targetConcealmentMultiplier = 0.45f;

        private Collider _collider;

        public TerrainType Type => terrainType;
        public float ObserverRangeMultiplier => observerRangeMultiplier;
        public float TargetConcealmentMultiplier => targetConcealmentMultiplier;

        private void OnEnable()
        {
            _collider = GetComponent<Collider>();
            if (!ActiveZones.Contains(this))
            {
                ActiveZones.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        /// <summary>
        /// Returns the combined observer range multiplier at the given world position.
        /// </summary>
        public static float GetObserverMultiplierAt(Vector3 worldPos)
        {
            float mult = 1f;
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                var zone = ActiveZones[i];
                if (zone != null && zone.ContainsPoint(worldPos))
                {
                    mult = Mathf.Min(mult, zone.observerRangeMultiplier);
                }
            }
            return mult;
        }

        /// <summary>
        /// Returns the combined target concealment multiplier at the given world position.
        /// </summary>
        public static float GetTargetConcealmentAt(Vector3 worldPos)
        {
            float mult = 1f;
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                var zone = ActiveZones[i];
                if (zone != null && zone.ContainsPoint(worldPos))
                {
                    mult = Mathf.Min(mult, zone.targetConcealmentMultiplier);
                }
            }
            return mult;
        }

        public bool ContainsPoint(Vector3 worldPos)
        {
            if (_collider == null) return false;
            Vector3 closest = _collider.ClosestPoint(worldPos);
            return (closest - worldPos).sqrMagnitude < 0.01f;
        }
    }
}
