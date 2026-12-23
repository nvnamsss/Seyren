namespace Seyren.System.Units
{
    /// <summary>
    /// Controls the visual presentation of a unit independently from its game state.
    /// Registered on a concrete unit from the game layer (e.g. LabUnit.Appearance);
    /// never surfaced on IUnit so non-visual implementors require no change.
    /// Mirrors the IGraphAbilityVFX injection pattern: the interface is engine-agnostic,
    /// the implementation lives in Labs.
    /// </summary>
    public interface IUnitAppearance
    {
        /// <summary>
        /// Uniform scale multiplier applied on top of the unit's base scale.
        /// 1.0 = original size.
        /// </summary>
        float ScaleMultiplier { get; set; }

        /// <summary>
        /// Overlay tint on the unit's primary material expressed as linear RGBA [0..1].
        /// 1,1,1,1 = no tint.
        /// </summary>
        void SetTint(float r, float g, float b, float a);

        /// <summary>
        /// Swap the active mesh/skin to a named model variant.
        /// The key must match a ResourcePaths constant in the game layer.
        /// No-op if the key is unknown.
        /// </summary>
        void SetModel(string modelKey);

        /// <summary>
        /// Trigger a named animation state.
        /// No-op if no animator is present.
        /// </summary>
        void TriggerAnimation(string stateName);

        /// <summary>
        /// Restore ScaleMultiplier, tint, and model to the values snapshotted on the
        /// first mutation since the last reset. Clears the snapshot so the next
        /// apply captures fresh values.
        /// No-op if no mutation has occurred since the last reset.
        /// </summary>
        void ResetAppearance();
    }
}
