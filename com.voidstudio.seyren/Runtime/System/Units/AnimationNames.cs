namespace Seyren.System
{
    /// <summary>
    /// Documentation of standard animation names supported by the framework.
    /// Implementation (LabUnitAnimator) maps these to actual Animator parameters.
    /// </summary>
    public static class AnimationNames
    {
        // Combat animations
        public const string Attack = "Attack";
        public const string Cast = "Cast";
        public const string Channel = "Channel";
        
        // Movement animations
        public const string Walk = "Walk";
        public const string Idle = "Idle";
        public const string Run = "Run";
    }
}
