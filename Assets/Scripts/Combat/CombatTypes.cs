using System;
using UnityEngine;

namespace MilitarySandbox.Combat
{
    public enum AmmoType
    {
        APFSDS,
        HEAT,
        AP,
        HE
    }

    public enum ArmorZone
    {
        Front,
        Side,
        Rear
    }

    public enum HitOutcome
    {
        Penetration,
        Ricochet,
        NonPenetration
    }

    [Serializable]
    public struct AmmoStats
    {
        public AmmoType type;
        public float penetration;
        public float baseDamage;
        [Range(1, 10)] public int antiLightVehicleRating;
        [Range(1, 10)] public int antiFortificationRating;
    }

    public readonly struct HitReport
    {
        public readonly float FinalDamage;
        public readonly ArmorZone Zone;
        public readonly HitOutcome Outcome;
        public readonly AmmoType AmmoUsed;
        public readonly bool IsCritical;

        public HitReport(float finalDamage, ArmorZone zone, HitOutcome outcome, AmmoType ammoUsed, bool isCritical = false)
        {
            FinalDamage = finalDamage;
            Zone = zone;
            Outcome = outcome;
            AmmoUsed = ammoUsed;
            IsCritical = isCritical;
        }
    }
}
