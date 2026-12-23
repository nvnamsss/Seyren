namespace Seyren.System.Client
{
    /// <summary>
    /// Lightweight client-side representation of a buff effect.
    /// Contains only data needed for UI and buff display.
    /// </summary>
    public struct ClientBuff
    {
        /// <summary>
        /// Unique buff instance ID for tracking and removal.
        /// </summary>
        public int ID { get; set; }

        /// <summary>
        /// Type/name of the buff (e.g., "Stun", "Slow", "Haste", "Poison").
        /// </summary>
        public string BuffType { get; set; }

        /// <summary>
        /// Remaining duration in seconds (0 = expired).
        /// </summary>
        public float Duration { get; set; }

        /// <summary>
        /// Initial duration (for UI progress calculation).
        /// </summary>
        public float MaxDuration { get; set; }

        /// <summary>
        /// Number of stacks (for stackable buffs).
        /// </summary>
        public int StackCount { get; set; }

        /// <summary>
        /// Unit ID of the source that applied this buff.
        /// </summary>
        public int SourceID { get; set; }

        public ClientBuff(int id, string buffType, float duration = 0f, int stacks = 1, int sourceId = 0)
        {
            ID = id;
            BuffType = buffType;
            Duration = duration;
            MaxDuration = duration;
            StackCount = stacks;
            SourceID = sourceId;
        }

        /// <summary>
        /// Get buff duration as a percentage [0..1] for UI progress bars.
        /// </summary>
        public float DurationPercent => MaxDuration > 0f ? Duration / MaxDuration : 0f;

        /// <summary>
        /// Check if buff is still active (duration > 0).
        /// </summary>
        public bool IsActive => Duration > 0f;

        /// <summary>
        /// Tick down buff duration by delta time.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (Duration > 0f)
            {
                Duration -= deltaSeconds;
                if (Duration < 0f)
                {
                    Duration = 0f;
                }
            }
        }

        /// <summary>
        /// Refresh buff to max duration.
        /// </summary>
        public void Refresh()
        {
            Duration = MaxDuration;
        }

        /// <summary>
        /// Add a stack to this buff.
        /// </summary>
        public void AddStack()
        {
            StackCount++;
        }

        /// <summary>
        /// Remove a stack from this buff (minimum 1).
        /// </summary>
        public void RemoveStack()
        {
            StackCount = StackCount > 1 ? StackCount - 1 : 1;
        }
    }
}
