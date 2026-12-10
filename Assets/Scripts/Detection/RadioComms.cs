using System.Collections.Generic;
using MilitarySandbox.Units;
using UnityEngine;

namespace MilitarySandbox.Detection
{
    public struct EnemyIntel
    {
        public VehicleUnit Enemy;
        public Vector3 LastKnownPosition;
        public float LastSeenTime;
        public bool IsCurrentlyObserved;
    }

    /// <summary>
    /// Shares enemy intelligence only with friendly units inside this unit's Radio Circle.
    /// Units outside radio range remain unaware of enemies spotted elsewhere.
    /// </summary>
    [RequireComponent(typeof(VehicleUnit))]
    [RequireComponent(typeof(UnitDetection))]
    public class RadioComms : MonoBehaviour
    {
        [Header("Radio Circle")]
        [SerializeField] private float radioRange = 28f;
        [SerializeField] private float detectionMemorySeconds = 5f;
        [SerializeField] private float syncInterval = 0.2f;

        private VehicleUnit _selfUnit;
        private UnitDetection _detection;
        private float _nextSyncTime;

        private readonly Dictionary<VehicleUnit, EnemyIntel> _knownEnemies = new Dictionary<VehicleUnit, EnemyIntel>();

        public float RadioRange => radioRange;
        public IReadOnlyDictionary<VehicleUnit, EnemyIntel> KnownEnemies => _knownEnemies;

        private void Awake()
        {
            _selfUnit = GetComponent<VehicleUnit>();
            _detection = GetComponent<UnitDetection>();
        }

        private void Update()
        {
            if (Time.time < _nextSyncTime) return;
            _nextSyncTime = Time.time + syncInterval;

            UpdateLocalAndRadioIntel();
        }

        private void UpdateLocalAndRadioIntel()
        {
            // Mark existing intel as not currently observed before refreshing.
            var keys = new List<VehicleUnit>(_knownEnemies.Keys);
            foreach (var key in keys)
            {
                var intel = _knownEnemies[key];
                intel.IsCurrentlyObserved = false;
                _knownEnemies[key] = intel;
            }

            // 1. Record enemies directly seen by this unit's own cones.
            var direct = _detection.DirectSpottedEnemies;
            for (int i = 0; i < direct.Count; i++)
            {
                var enemy = direct[i];
                if (enemy == null) continue;

                _knownEnemies[enemy] = new EnemyIntel
                {
                    Enemy = enemy,
                    LastKnownPosition = enemy.transform.position,
                    LastSeenTime = Time.time,
                    IsCurrentlyObserved = true
                };
            }

            // 2. Receive intel from friendly units whose Radio Circle reaches this unit.
            var allRadioUnits = FindObjectsByType<RadioComms>();
            for (int i = 0; i < allRadioUnits.Length; i++)
            {
                var ally = allRadioUnits[i];
                if (ally == null || ally == this || ally._selfUnit.Faction != _selfUnit.Faction)
                    continue;

                float dist = Vector3.Distance(transform.position, ally.transform.position);
                if (dist > ally.radioRange)
                    continue;

                var allyDirect = ally._detection.DirectSpottedEnemies;
                for (int j = 0; j < allyDirect.Count; j++)
                {
                    var enemy = allyDirect[j];
                    if (enemy == null) continue;

                    if (!_knownEnemies.TryGetValue(enemy, out var existing) || !existing.IsCurrentlyObserved)
                    {
                        _knownEnemies[enemy] = new EnemyIntel
                        {
                            Enemy = enemy,
                            LastKnownPosition = enemy.transform.position,
                            LastSeenTime = Time.time,
                            IsCurrentlyObserved = true
                        };
                    }
                }
            }

            // 3. Expire stale intel beyond detection memory.
            keys.Clear();
            keys.AddRange(_knownEnemies.Keys);
            foreach (var key in keys)
            {
                var intel = _knownEnemies[key];
                if (!intel.IsCurrentlyObserved && (Time.time - intel.LastSeenTime) > detectionMemorySeconds)
                {
                    _knownEnemies.Remove(key);
                }
            }
        }
    }
}
