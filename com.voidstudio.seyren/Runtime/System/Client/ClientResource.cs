using UnityEngine;

namespace Seyren.System.Client
{
    /// <summary>
    /// Lightweight client-side representation of a player resource (mana, energy, stamina, etc.).
    /// Contains only data needed for UI resource bars.
    /// </summary>
    public struct ClientResource
    {
        /// <summary>
        /// Type of resource (e.g., "Mana", "Energy", "Stamina", "Rage").
        /// </summary>
        public string Type { get; set; }

        /// <summary>
        /// Current resource amount.
        /// </summary>
        public float Current { get; set; }

        /// <summary>
        /// Maximum resource amount.
        /// </summary>
        public float Max { get; set; }

        /// <summary>
        /// Regeneration rate per second (positive = gain, negative = drain).
        /// </summary>
        public float RegenerationRate { get; set; }

        public ClientResource(string type, float current = 0f, float max = 100f, float regenRate = 0f)
        {
            Type = type;
            Current = current;
            Max = max;
            RegenerationRate = regenRate;
        }

        /// <summary>
        /// Get resource as a percentage [0..1] for UI progress bars.
        /// </summary>
        public float Percent => Max > 0f ? Current / Max : 0f;

        /// <summary>
        /// Check if resource is available (Current > 0).
        /// </summary>
        public bool IsAvailable => Current > 0f;

        /// <summary>
        /// Check if resource is at maximum.
        /// </summary>
        public bool IsAtMax => Mathf.Approximately(Current, Max);

        /// <summary>
        /// Set resource to a specific amount (clamped to [0, Max]).
        /// </summary>
        public void Set(float amount)
        {
            Current = Mathf.Clamp(amount, 0f, Max);
        }

        /// <summary>
        /// Add an amount to the resource (clamped to [0, Max]).
        /// </summary>
        public void Add(float amount)
        {
            Set(Current + amount);
        }

        /// <summary>
        /// Remove an amount from the resource (clamped to [0, Max]).
        /// </summary>
        public void Spend(float amount)
        {
            Set(Current - amount);
        }

        /// <summary>
        /// Check if enough resource is available to spend the given amount.
        /// </summary>
        public bool CanSpend(float amount)
        {
            return Current >= amount;
        }

        /// <summary>
        /// Apply regeneration tick by delta time.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (RegenerationRate != 0f)
            {
                Add(RegenerationRate * deltaSeconds);
            }
        }

        /// <summary>
        /// Instantly set resource to maximum.
        /// </summary>
        public void Restore()
        {
            Current = Max;
        }

        /// <summary>
        /// Instantly drain all resource.
        /// </summary>
        public void Empty()
        {
            Current = 0f;
        }
    }
}
