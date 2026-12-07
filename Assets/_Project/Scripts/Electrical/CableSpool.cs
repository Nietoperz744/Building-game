using System;
using BuildingGame.Core;
using UnityEngine;

namespace BuildingGame.Electrical
{
    /// <summary>
    /// Cable on the reel: a real, consumed resource measured in metres.
    ///
    /// Runs are pulled from this spool, so running out halfway through a wing is
    /// a genuine setback that a bigger reel fixes. The HUD reads
    /// <see cref="Spare01"/> for the reel bar.
    /// </summary>
    public class CableSpool : MonoBehaviour
    {
        [SerializeField] private float capacity = GameConstants.CableSpoolCapacityMetres;
        [SerializeField] private float metres = GameConstants.CableSpoolCapacityMetres;

        /// <summary>Raised when the remaining length changes (for the HUD).</summary>
        public event Action Changed;

        public float Capacity => capacity;
        public float Metres => metres;

        /// <summary>0..1 remaining, for a bar.</summary>
        public float Spare01 => capacity <= 0f ? 0f : Mathf.Clamp01(metres / capacity);

        public bool Has(float length)
        {
            return length > 0f && metres >= length;
        }

        public bool TryConsume(float length)
        {
            if (!Has(length)) return false;

            metres -= length;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Load a full or partial reel (upgrade, or refill at the merchant).</summary>
        public void Load(float length)
        {
            metres = Mathf.Clamp(length, 0f, capacity);
            Changed?.Invoke();
        }

        public void Upgrade(float newCapacity)
        {
            capacity = Mathf.Max(1f, newCapacity);
            metres = capacity;
            Changed?.Invoke();
        }

        private void Awake()
        {
            metres = Mathf.Clamp(metres, 0f, capacity);
        }
    }
}
