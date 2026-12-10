using UnityEngine;
using UnityEngine.AI;

namespace MilitarySandbox.Units
{
    /// <summary>
    /// Base vehicle unit using NavMeshAgent for movement and supporting individual
    /// or division-level selection and move orders (including while paused).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class VehicleUnit : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string unitName = "Vehicle";
        [SerializeField] private Faction faction = Faction.NATO;

        [Header("Visual Feedback")]
        [SerializeField] private GameObject selectionIndicator;

        private NavMeshAgent _agent;

        public string UnitName => unitName;
        public Faction Faction => faction;
        public DivisionGroup Division { get; private set; }
        public bool IsSelected { get; private set; }
        public bool HasMoveOrder { get; private set; }
        public Vector3 CurrentDestination { get; private set; }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            SetSelected(false);
        }

        public void AssignDivision(DivisionGroup division)
        {
            Division = division;
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionIndicator != null)
            {
                selectionIndicator.SetActive(selected);
            }
        }

        /// <summary>
        /// Queues a NavMesh destination. Works even when Time.timeScale is 0 (paused).
        /// </summary>
        public void IssueMoveOrder(Vector3 destination)
        {
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();

            if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                CurrentDestination = hit.position;
                HasMoveOrder = true;
                _agent.SetDestination(hit.position);
            }
        }

        private void Update()
        {
            if (HasMoveOrder && _agent != null && !_agent.pathPending)
            {
                if (_agent.remainingDistance <= _agent.stoppingDistance + 0.25f)
                {
                    HasMoveOrder = false;
                }
            }
        }
    }
}
