namespace Seyren.System
{
    /// <summary>
    /// Abstraction for animation control. Enables actions and abilities to trigger
    /// animations without direct Unity Animator dependency.
    /// Registered on concrete unit implementations (e.g. LabUnit.Animator);
    /// not required by IUnit interface (opt-in, like ISound and IUnitAppearance).
    /// </summary>
    public interface IUnitAnimator
    {
        /// <summary>
        /// Play a named animation with optional duration scaling.
        /// Duration is used by the implementation to scale animation playback speed.
        /// </summary>
        /// <param name="animationName">Animation state name (e.g. "Attack", "Cast", "Walk")</param>
        /// <param name="durationSeconds">Duration to play the animation in seconds (0 for default speed)</param>
        void PlayAnimation(string animationName, float durationSeconds = 0f);
    }
}
