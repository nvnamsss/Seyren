namespace Seyren.System.UI
{
    /// <summary>
    /// Classification of floating text by impact type.
    /// Used to determine template selection and stacking behavior.
    /// </summary>
    public enum FloatingTextType
    {
        Critical,       // High-impact damage (crit hit)
        Normal,         // Standard damage
        DoT,            // Damage over time (poison, burn)
        TrueDamage,     // Pure/true damage (ignores resistances)
        Magic,          // Magical damage
        Healing,        // Healing applied
        AbilityName,    // Ability name notification
        Shield          // Shield absorption
    }

    /// <summary>
    /// Simple color representation (RGBA) — pure C#, no Unity dependencies.
    /// Seyren prefix used to avoid conflicts with UnityEngine.Color.
    /// Enables framework interfaces to remain independent of UnityEngine.
    /// Labs layer converts to UnityEngine.Color at render boundary.
    /// </summary>
    public struct SeyrenColor
    {
        /// <summary>Red channel [0..1]</summary>
        public float R { get; set; }

        /// <summary>Green channel [0..1]</summary>
        public float G { get; set; }

        /// <summary>Blue channel [0..1]</summary>
        public float B { get; set; }

        /// <summary>Alpha channel [0..1]</summary>
        public float A { get; set; }

        /// <summary>Initializes a new color with RGBA values [0..1]</summary>
        public SeyrenColor(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        /// <summary>Pure red</summary>
        public static SeyrenColor Red => new SeyrenColor(1f, 0f, 0f);

        /// <summary>Pure green</summary>
        public static SeyrenColor Green => new SeyrenColor(0f, 1f, 0f);

        /// <summary>Pure blue</summary>
        public static SeyrenColor Blue => new SeyrenColor(0f, 0f, 1f);

        /// <summary>White</summary>
        public static SeyrenColor White => new SeyrenColor(1f, 1f, 1f);

        /// <summary>Black</summary>
        public static SeyrenColor Black => new SeyrenColor(0f, 0f, 0f);

        /// <summary>Yellow</summary>
        public static SeyrenColor Yellow => new SeyrenColor(1f, 1f, 0f);

        /// <summary>Orange</summary>
        public static SeyrenColor Orange => new SeyrenColor(1f, 0.65f, 0f);

        /// <summary>Gold</summary>
        public static SeyrenColor Gold => new SeyrenColor(1f, 0.84f, 0f);

        /// <summary>Cyan</summary>
        public static SeyrenColor Cyan => new SeyrenColor(0f, 1f, 1f);
    }

    /// <summary>
    /// Contract for floating text templates.
    /// Pure C# interface with no Unity dependencies.
    /// Enables data-driven formatting, colors, and durations without code changes.
    /// </summary>
    public interface IFloatingTextTemplate
    {
        /// <summary>Unique identifier for this template</summary>
        string ID { get; }

        /// <summary>Color to display this text in (framework SeyrenColor struct, pure C#)</summary>
        SeyrenColor TextColor { get; }

        /// <summary>Formats the numerical value for display (e.g. "-50", "+25", "-50 x2")</summary>
        string Format(float value);

        /// <summary>How long to display this text (seconds)</summary>
        float DisplayDuration { get; }

        /// <summary>Priority for culling when pool exhausted (higher = more important)</summary>
        int Priority { get; }

        /// <summary>Whether to animate the number tween and scale pulse when this text stacks (true) or just update silently (false)</summary>
        bool AnimateOnStack { get; }
    }
}
