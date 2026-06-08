namespace Seyren.System
{
    /// <summary>
    /// Plays sound effects. Implemented by game objects that emit audio
    /// (units, projectiles, environmental objects).
    /// Registered on a concrete entity from the game layer (e.g. LabUnit.Sound);
    /// never surfaced on IUnit so non-audio implementors require no change.
    /// Mirrors the IGraphAbilityVFX injection pattern: the interface is engine-agnostic,
    /// the implementation lives in Labs.
    /// </summary>
    public interface ISound
    {
        /// <summary>
        /// Play a one-shot sound effect. Fire-and-forget; returns immediately.
        /// Sound plays at the entity's current position (spatial audio).
        /// </summary>
        void PlaySound(string soundKey, float volume = 1f);

        /// <summary>
        /// Stop all looping sounds started by this entity.
        /// One-shot sounds stop naturally; this is for cleanup.
        /// </summary>
        void StopAllSounds();
    }
}
