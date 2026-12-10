using System.Collections.Generic;
using UnityEngine;

namespace MilitarySandbox.Units
{
    /// <summary>
    /// Represents a higher-level formation (division) containing multiple vehicles.
    /// Supports issuing coordinated formation move orders to all member units.
    /// </summary>
    public class DivisionGroup : MonoBehaviour
    {
        [SerializeField] private string divisionName = "1st Armored Division";
        [SerializeField] private Faction faction = Faction.NATO;
        [SerializeField] private float formationSpacing = 4.5f;

        private readonly List<VehicleUnit> _units = new List<VehicleUnit>();

        public string DivisionName => divisionName;
        public Faction Faction => faction;
        public IReadOnlyList<VehicleUnit> Units => _units;

        private void Awake()
        {
            RefreshMembers();
        }

        /// <summary>
        /// Collects all VehicleUnit components in child objects and registers this division.
        /// </summary>
        public void RefreshMembers()
        {
            _units.Clear();
            GetComponentsInChildren(true, _units);
            foreach (var unit in _units)
            {
                unit.AssignDivision(this);
            }
        }

        /// <summary>
        /// Orders all units in the division to move to offsets around the target position.
        /// </summary>
        public void IssueGroupMoveOrder(Vector3 centerDestination)
        {
            if (_units.Count == 0) return;

            int count = _units.Count;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));

            for (int i = 0; i < count; i++)
            {
                int row = i / columns;
                int col = i % columns;

                float offsetX = (col - (columns - 1) * 0.5f) * formationSpacing;
                float offsetZ = -row * formationSpacing;
                Vector3 slotPos = centerDestination + new Vector3(offsetX, 0f, offsetZ);

                _units[i].IssueMoveOrder(slotPos);
            }
        }
    }
}
