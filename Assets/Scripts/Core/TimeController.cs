using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MilitarySandbox.Core
{
    /// <summary>
    /// Controls Real-Time with Pause (RTwP) simulation speed and pause state.
    /// </summary>
    public class TimeController : MonoBehaviour
    {
        public static TimeController Instance { get; private set; }

        [Header("Speed Presets")]
        [SerializeField] private float[] speedPresets = { 1f, 2f, 3f };
        [SerializeField] private bool startPaused = false;

        private int _currentSpeedIndex;

        public bool IsPaused { get; private set; }
        public float CurrentSpeed => speedPresets[_currentSpeedIndex];

        public event Action<bool> OnPauseChanged;
        public event Action<float> OnSpeedChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (speedPresets == null || speedPresets.Length == 0)
            {
                speedPresets = new[] { 1f, 2f, 3f };
            }

            _currentSpeedIndex = 0;
            SetPaused(startPaused);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                TogglePause();
            }

            if (keyboard.digit1Key.wasPressedThisFrame) SetSpeedIndex(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SetSpeedIndex(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SetSpeedIndex(2);
        }

        /// <summary>
        /// Toggles between paused and running state.
        /// </summary>
        public void TogglePause()
        {
            SetPaused(!IsPaused);
        }

        /// <summary>
        /// Sets the pause state and updates Unity's Time.timeScale.
        /// </summary>
        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            ApplyTimeScale();
            OnPauseChanged?.Invoke(IsPaused);
        }

        /// <summary>
        /// Selects a speed preset by index and unpauses if currently paused.
        /// </summary>
        public void SetSpeedIndex(int index)
        {
            if (index < 0 || index >= speedPresets.Length) return;

            _currentSpeedIndex = index;
            if (IsPaused)
            {
                IsPaused = false;
                OnPauseChanged?.Invoke(false);
            }

            ApplyTimeScale();
            OnSpeedChanged?.Invoke(CurrentSpeed);
        }

        private void ApplyTimeScale()
        {
            Time.timeScale = IsPaused ? 0f : CurrentSpeed;
        }
    }
}
