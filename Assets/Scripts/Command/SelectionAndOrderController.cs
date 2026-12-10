using System.Collections.Generic;
using MilitarySandbox.Units;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MilitarySandbox.Command
{
    /// <summary>
    /// Handles two-level selection (Division vs. individual Vehicle) and right-click move orders.
    /// </summary>
    public class SelectionAndOrderController : MonoBehaviour
    {
        public static SelectionAndOrderController Instance { get; private set; }

        [Header("Raycast")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private LayerMask selectionLayerMask = ~0;
        [SerializeField] private float doubleClickThreshold = 0.3f;

        private readonly List<VehicleUnit> _selectedUnits = new List<VehicleUnit>();
        private DivisionGroup _selectedDivision;
        private VehicleUnit _lastClickedUnit;
        private float _lastClickTime;

        public DivisionGroup SelectedDivision => _selectedDivision;
        public IReadOnlyList<VehicleUnit> SelectedUnits => _selectedUnits;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                HandleLeftClick(mouse);
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleRightClick(mouse);
            }
        }

        private void HandleLeftClick(Mouse mouse)
        {
            Ray ray = targetCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 500f, selectionLayerMask))
            {
                ClearSelection();
                return;
            }

            var unit = hit.collider.GetComponentInParent<VehicleUnit>();
            if (unit == null || unit.Faction != Faction.NATO)
            {
                ClearSelection();
                return;
            }

            var keyboard = Keyboard.current;
            bool ctrlHeld = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
            bool isDoubleClick = unit == _lastClickedUnit && (Time.unscaledTime - _lastClickTime) <= doubleClickThreshold;

            _lastClickedUnit = unit;
            _lastClickTime = Time.unscaledTime;

            if (ctrlHeld || isDoubleClick || unit.Division == null)
            {
                SelectSingleUnit(unit);
            }
            else
            {
                SelectDivision(unit.Division);
            }
        }

        private void HandleRightClick(Mouse mouse)
        {
            if (_selectedUnits.Count == 0 && _selectedDivision == null) return;

            Ray ray = targetCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 500f, selectionLayerMask)) return;

            if (_selectedDivision != null)
            {
                _selectedDivision.IssueGroupMoveOrder(hit.point);
            }
            else
            {
                foreach (var unit in _selectedUnits)
                {
                    unit.IssueMoveOrder(hit.point);
                }
            }
        }

        public void SelectDivision(DivisionGroup division)
        {
            ClearSelection();
            if (division == null) return;

            _selectedDivision = division;
            foreach (var unit in division.Units)
            {
                _selectedUnits.Add(unit);
                unit.SetSelected(true);
            }
        }

        public void SelectSingleUnit(VehicleUnit unit)
        {
            ClearSelection();
            if (unit == null) return;

            _selectedUnits.Add(unit);
            unit.SetSelected(true);
        }

        public void ClearSelection()
        {
            foreach (var unit in _selectedUnits)
            {
                if (unit != null) unit.SetSelected(false);
            }

            _selectedUnits.Clear();
            _selectedDivision = null;
        }
    }
}
