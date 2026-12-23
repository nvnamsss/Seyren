namespace Seyren.System.Client
{
    /// <summary>
    /// Lightweight client-side representation of an ability.
    /// Contains only data needed for UI and ability bar display.
    /// </summary>
    public struct ClientAbility
    {
        /// <summary>
        /// Unique ability identifier (ability class name or ID string).
        /// </summary>
        public string ID { get; set; }

        /// <summary>
        /// Remaining cooldown time in seconds (0 = ready).
        /// </summary>
        public float CooldownRemaining { get; set; }

        /// <summary>
        /// Whether the ability is currently available (cooldown == 0 and not locked).
        /// </summary>
        public bool IsAvailable { get; set; }

        /// <summary>
        /// Mana/energy cost of the ability.
        /// </summary>
        public float Cost { get; set; }

        /// <summary>
        /// Maximum cooldown duration (for UI progress bars).
        /// </summary>
        public float MaxCooldown { get; set; }

        public ClientAbility(string id, float maxCooldown = 0f, float cost = 0f)
        {
            ID = id;
            CooldownRemaining = 0f;
            IsAvailable = true;
            Cost = cost;
            MaxCooldown = maxCooldown;
        }

        /// <summary>
        /// Get cooldown as a percentage [0..1] for UI progress bars.
        /// </summary>
        public float CooldownPercent => MaxCooldown > 0f ? CooldownRemaining / MaxCooldown : 0f;

        /// <summary>
        /// Tick down cooldown by delta time.
        /// </summary>
        public void TickCooldown(float deltaSeconds)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining -= deltaSeconds;
                if (CooldownRemaining < 0f)
                {
                    CooldownRemaining = 0f;
                    IsAvailable = true;
                }
            }
        }

        /// <summary>
        /// Set the ability on cooldown.
        /// </summary>
        public void StartCooldown(float cooldownDuration)
        {
            CooldownRemaining = cooldownDuration;
            MaxCooldown = cooldownDuration;
            IsAvailable = false;
        }

        /// <summary>
        /// Instantly reset the ability's cooldown.
        /// </summary>
        public void ResetCooldown()
        {
            CooldownRemaining = 0f;
            IsAvailable = true;
        }
    }
}
