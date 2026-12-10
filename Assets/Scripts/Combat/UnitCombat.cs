using MilitarySandbox.Detection;
using MilitarySandbox.Units;
using UnityEngine;

namespace MilitarySandbox.Combat
{
    /// <summary>
    /// Basic prototype combat: fires on known hostile units within range and Line of Sight,
    /// and triggers Ambush Response RNG when hitting an unaware target.
    /// </summary>
    [RequireComponent(typeof(VehicleUnit))]
    [RequireComponent(typeof(RadioComms))]
    [RequireComponent(typeof(VehicleHealth))]
    public class UnitCombat : MonoBehaviour
    {
        [Header("Weapon")]
        [SerializeField] private float attackRange = 32f;
        [SerializeField] private float fireCooldown = 2.2f;
        [SerializeField] private float damagePerShot = 25f;
        [SerializeField] private float muzzleHeight = 1.0f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        [Header("Ambush")]
        [SerializeField] private float ambushPenaltyDuration = 10f;

        [Header("Tracer Visual")]
        [SerializeField] private float tracerDuration = 0.14f;

        private VehicleUnit _selfUnit;
        private RadioComms _radio;
        private VehicleHealth _health;
        private float _nextFireTime;
        private LineRenderer _tracerLine;
        private float _tracerHideTime;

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

            if (_health.IsDestroyed || Time.time < _nextFireTime) return;

            var target = AcquireTarget();
            if (target != null)
            {
                FireAt(target);
                _nextFireTime = Time.time + fireCooldown;
            }
        }

        private VehicleUnit AcquireTarget()
        {
            VehicleUnit best = null;
            float bestDistSq = attackRange * attackRange;

            foreach (var kvp in _radio.KnownEnemies)
            {
                var intel = kvp.Value;
                if (intel.Enemy == null || !intel.Enemy.gameObject.activeInHierarchy || !intel.IsCurrentlyObserved)
                    continue;

                var targetHealth = intel.Enemy.GetComponent<VehicleHealth>();
                if (targetHealth == null || targetHealth.IsDestroyed) continue;

                float distSq = (intel.Enemy.transform.position - transform.position).sqrMagnitude;
                if (distSq <= bestDistSq && HasLineOfSight(intel.Enemy))
                {
                    bestDistSq = distSq;
                    best = intel.Enemy;
                }
            }

            return best;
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
            // Trigger Ambush Response RNG if the target did not currently know about this attacker.
            var targetRadio = target.GetComponent<RadioComms>();
            bool targetAware = targetRadio != null && targetRadio.KnownEnemies.ContainsKey(_selfUnit);
            if (!targetAware)
            {
                target.ApplyAmbushPenalty(ambushPenaltyDuration);
            }

            var targetHealth = target.GetComponent<VehicleHealth>();
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(damagePerShot);
            }

            if (_tracerLine != null)
            {
                _tracerLine.SetPosition(0, transform.position + Vector3.up * muzzleHeight);
                _tracerLine.SetPosition(1, target.transform.position + Vector3.up * muzzleHeight);
                _tracerLine.enabled = true;
                _tracerHideTime = Time.time + tracerDuration;
            }
        }
    }
}
