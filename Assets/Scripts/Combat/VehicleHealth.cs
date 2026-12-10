using System;
using UnityEngine;

namespace MilitarySandbox.Combat
{
    /// <summary>
    /// Provisional prototype health component (final damage model remains TBD in GDD 10.3).
    /// </summary>
    public class VehicleHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDestroyed => CurrentHealth <= 0f;

        public event Action<VehicleHealth, float> OnDamaged;
        public event Action<VehicleHealth> OnDestroyed;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (IsDestroyed || amount <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnDamaged?.Invoke(this, amount);

            if (CurrentHealth <= 0f)
            {
                OnDestroyed?.Invoke(this);
                gameObject.SetActive(false);
            }
        }
    }
}
