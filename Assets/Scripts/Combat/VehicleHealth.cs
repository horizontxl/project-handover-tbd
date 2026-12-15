using System;
using UnityEngine;

namespace MilitarySandbox.Combat
{
    /// <summary>
    /// Vehicle health and directional localized armor component (GDD 10.2 & 10.3).
    /// </summary>
    public class VehicleHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;

        [Header("Localized Armor (mm equivalent)")]
        [SerializeField] private float frontArmor = 180f;
        [SerializeField] private float sideArmor = 75f;
        [SerializeField] private float rearArmor = 40f;
        [SerializeField] private float ricochetAngleThreshold = 72f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDestroyed => CurrentHealth <= 0f;

        public event Action<VehicleHealth, HitReport> OnHitProcessed;
        public event Action<VehicleHealth, float> OnDamaged;
        public event Action<VehicleHealth> OnDestroyed;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        public HitReport ApplyBallisticHit(Vector3 impactOrigin, AmmoStats ammo)
        {
            if (IsDestroyed)
            {
                return new HitReport(0f, ArmorZone.Front, HitOutcome.NonPenetration, ammo.type);
            }

            Vector3 incomingDir = (transform.position - impactOrigin).normalized;
            incomingDir.y = 0f;
            if (incomingDir.sqrMagnitude < 0.001f) incomingDir = -transform.forward;
            incomingDir.Normalize();

            ArmorZone zone = DetermineHitZone(incomingDir);
            float baseArmor = GetZoneArmor(zone);

            // Calculate impact angle relative to zone normal
            Vector3 zoneNormal = GetZoneNormal(zone);
            float impactAngle = Vector3.Angle(-incomingDir, zoneNormal);

            // HE deals partial splash/spall damage even without full penetration
            if (ammo.type == AmmoType.HE)
            {
                float heDamage = ammo.baseDamage * Mathf.Clamp(1f - (baseArmor / 300f), 0.25f, 0.85f);
                var heReport = new HitReport(heDamage, zone, HitOutcome.Penetration, ammo.type);
                CommitDamage(heReport);
                return heReport;
            }

            // Ricochet check for kinetic rounds at extreme angles
            if (impactAngle >= ricochetAngleThreshold && ammo.type != AmmoType.HEAT)
            {
                var ricochetReport = new HitReport(0f, zone, HitOutcome.Ricochet, ammo.type);
                OnHitProcessed?.Invoke(this, ricochetReport);
                return ricochetReport;
            }

            // Effective armor increases with slope angle
            float angleFactor = 1f / Mathf.Max(0.35f, Mathf.Cos(impactAngle * Mathf.Deg2Rad));
            float effectiveArmor = baseArmor * angleFactor;

            if (ammo.penetration < effectiveArmor)
            {
                var nonPenReport = new HitReport(0f, zone, HitOutcome.NonPenetration, ammo.type);
                OnHitProcessed?.Invoke(this, nonPenReport);
                return nonPenReport;
            }

            // Penetration achieved (rear hits deal bonus critical damage)
            bool isRearCrit = zone == ArmorZone.Rear;
            float finalDamage = isRearCrit ? ammo.baseDamage * 1.25f : ammo.baseDamage;

            var penReport = new HitReport(finalDamage, zone, HitOutcome.Penetration, ammo.type, isRearCrit);
            CommitDamage(penReport);
            return penReport;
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

        private void CommitDamage(HitReport report)
        {
            OnHitProcessed?.Invoke(this, report);
            TakeDamage(report.FinalDamage);
        }

        private ArmorZone DetermineHitZone(Vector3 incomingDir)
        {
            // Dot product with vehicle forward: +1 = hit from rear, -1 = hit from front
            float forwardDot = Vector3.Dot(transform.forward, incomingDir);
            if (forwardDot <= -0.5f) return ArmorZone.Front;
            if (forwardDot >= 0.5f) return ArmorZone.Rear;
            return ArmorZone.Side;
        }

        private float GetZoneArmor(ArmorZone zone)
        {
            return zone switch
            {
                ArmorZone.Front => frontArmor,
                ArmorZone.Side => sideArmor,
                ArmorZone.Rear => rearArmor,
                _ => frontArmor
            };
        }

        private Vector3 GetZoneNormal(ArmorZone zone)
        {
            return zone switch
            {
                ArmorZone.Front => transform.forward,
                ArmorZone.Rear => -transform.forward,
                ArmorZone.Side => Vector3.Dot(transform.right, Vector3.forward) >= 0 ? transform.right : -transform.right,
                _ => transform.forward
            };
        }
    }
}
