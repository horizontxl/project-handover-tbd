using MilitarySandbox.Detection;
using MilitarySandbox.Units;
using UnityEngine;

namespace MilitarySandbox.Combat
{
    /// <summary>
    /// Full prototype combat system: target prioritization, accuracy with suppression penalty,
    /// ballistic armor resolution, and Ambush Response RNG trigger (GDD 7 & 10).
    /// </summary>
    [RequireComponent(typeof(VehicleUnit))]
    [RequireComponent(typeof(RadioComms))]
    [RequireComponent(typeof(VehicleHealth))]
    public class UnitCombat : MonoBehaviour
    {
        [Header("Weapon & Ballistics")]
        [SerializeField] private float attackRange = 32f;
        [SerializeField] private float fireCooldown = 2.2f;
        [SerializeField, Range(0.1f, 1f)] private float baseAccuracy = 0.85f;
        [SerializeField] private float muzzleHeight = 1.0f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        [SerializeField] private AmmoStats primaryAmmo = new AmmoStats
        {
            type = AmmoType.APFSDS,
            penetration = 220f,
            baseDamage = 35f,
            antiLightVehicleRating = 7,
            antiFortificationRating = 3
        };

        [Header("Ambush & Suppression")]
        [SerializeField] private float ambushPenaltyDuration = 10f;
        [SerializeField] private float suppressionPerIncomingShot = 0.25f;
        [SerializeField] private float suppressionRecoveryRate = 0.1f;

        [Header("Tracer Visual")]
        [SerializeField] private float tracerDuration = 0.14f;

        private VehicleUnit _selfUnit;
        private RadioComms _radio;
        private VehicleHealth _health;
        private float _nextFireTime;
        private float _suppressionLevel; // 0.0 = calm, 1.0 = max suppressed
        private LineRenderer _tracerLine;
        private float _tracerHideTime;

        public float SuppressionLevel => _suppressionLevel;

        private void Awake()
        {
            _selfUnit = GetComponent<VehicleUnit>();
            _radio = GetComponent<RadioComms>();
            _health = GetComponent<VehicleHealth>();

            CreateTracer();
        }

        private void CreateTracer()
        {
            var go = new GameObject("TracerLine");
            go.transform.SetParent(transform, false);
            _tracerLine = go.AddComponent<LineRenderer>();
            _tracerLine.useWorldSpace = true;
            _tracerLine.positionCount = 2;
            _tracerLine.startWidth = 0.12f;
            _tracerLine.endWidth = 0.06f;
            _tracerLine.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            var color = _selfUnit.Faction == Faction.NATO
                ? new Color(0.3f, 0.85f, 1f, 0.9f)
                : new Color(1f, 0.4f, 0.2f, 0.9f);
            _tracerLine.startColor = color;
            _tracerLine.endColor = Color.yellow;
            _tracerLine.enabled = false;
        }

        private void Update()
        {
            if (_tracerLine != null && _tracerLine.enabled && Time.time >= _tracerHideTime)
            {
                _tracerLine.enabled = false;
            }

            if (_suppressionLevel > 0f)
            {
                _suppressionLevel = Mathf.Max(0f, _suppressionLevel - suppressionRecoveryRate * Time.deltaTime);
            }

            if (_health.IsDestroyed || Time.time < _nextFireTime) return;

            var target = AcquireTarget();
            if (target != null)
            {
                FireAt(target);
                _nextFireTime = Time.time + fireCooldown;
            }
        }

        public void ApplySuppression(float amount)
        {
            _suppressionLevel = Mathf.Clamp01(_suppressionLevel + amount);
        }

        private VehicleUnit AcquireTarget()
        {
            VehicleUnit bestTarget = null;
            float bestScore = float.MinValue;
            float maxRangeSq = attackRange * attackRange;

            foreach (var kvp in _radio.KnownEnemies)
            {
                var intel = kvp.Value;
                if (intel.Enemy == null || !intel.Enemy.gameObject.activeInHierarchy || !intel.IsCurrentlyObserved)
                    continue;

                var targetHealth = intel.Enemy.GetComponent<VehicleHealth>();
                if (targetHealth == null || targetHealth.IsDestroyed) continue;

                float distSq = (intel.Enemy.transform.position - transform.position).sqrMagnitude;
                if (distSq > maxRangeSq || !HasLineOfSight(intel.Enemy)) continue;

                // Score combines fixed target priority and proximity (closer targets break ties)
                float priorityWeight = GetTargetPriorityWeight(intel.Enemy);
                float distanceFactor = 1f - (distSq / maxRangeSq);
                float totalScore = priorityWeight + distanceFactor;

                if (totalScore > bestScore)
                {
                    bestScore = totalScore;
                    bestTarget = intel.Enemy;
                }
            }

            return bestTarget;
        }

        private float GetTargetPriorityWeight(VehicleUnit enemy)
        {
            // Higher armor values indicate heavier priority targets (e.g. MBT > IFV > Recon)
            var health = enemy.GetComponent<VehicleHealth>();
            if (health == null) return 1f;
            return health.MaxHealth >= 150f ? 10f : 5f;
        }

        private bool HasLineOfSight(VehicleUnit target)
        {
            Vector3 origin = transform.position + Vector3.up * muzzleHeight;
            Vector3 targetPos = target.transform.position + Vector3.up * muzzleHeight;
            Vector3 dir = targetPos - origin;
            float dist = dir.magnitude;
            if (dist < 0.05f) return true;

            if (Physics.Raycast(origin, dir / dist, out RaycastHit hit, dist, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                var hitUnit = hit.collider.GetComponentInParent<VehicleUnit>();
                return hitUnit == target;
            }

            return true;
        }

        private void FireAt(VehicleUnit target)
        {
            // 1. Trigger Ambush Response RNG if target was unaware of attacker
            var targetRadio = target.GetComponent<RadioComms>();
            bool targetAware = targetRadio != null && targetRadio.KnownEnemies.ContainsKey(_selfUnit);
            if (!targetAware)
            {
                target.ApplyAmbushPenalty(ambushPenaltyDuration);
            }

            // 2. Apply suppression to target regardless of hit/miss
            var targetCombat = target.GetComponent<UnitCombat>();
            if (targetCombat != null)
            {
                targetCombat.ApplySuppression(suppressionPerIncomingShot);
            }

            // 3. Calculate hit probability (penalized by distance and own suppression)
            float dist = Vector3.Distance(transform.position, target.transform.position);
            float rangePenalty = Mathf.Lerp(0f, 0.25f, dist / attackRange);
            float suppressionPenalty = _suppressionLevel * 0.35f;
            float finalHitChance = Mathf.Clamp(baseAccuracy - rangePenalty - suppressionPenalty, 0.1f, 0.98f);

            bool isHit = Random.value <= finalHitChance;
            Vector3 tracerEnd = target.transform.position + Vector3.up * muzzleHeight;

            if (isHit)
            {
                var targetHealth = target.GetComponent<VehicleHealth>();
                if (targetHealth != null)
                {
                    targetHealth.ApplyBallisticHit(transform.position, primaryAmmo);
                }
            }
            else
            {
                // Offset tracer slightly on miss for clear visual feedback
                tracerEnd += Random.insideUnitSphere * 1.5f;
            }

            if (_tracerLine != null)
            {
                _tracerLine.SetPosition(0, transform.position + Vector3.up * muzzleHeight);
                _tracerLine.SetPosition(1, tracerEnd);
                _tracerLine.enabled = true;
                _tracerHideTime = Time.time + tracerDuration;
            }
        }
    }
}
