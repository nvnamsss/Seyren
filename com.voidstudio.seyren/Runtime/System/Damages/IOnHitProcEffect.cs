using Seyren.System.Units;

namespace Seyren.System.Damages
{
    /// <summary>
    /// Proc effect triggered by on-hit damage events.
    /// Examples: Chance to cast fireball on hit, trigger counterattack, apply status effect.
    /// Evaluated by the proc system; procs are independent of damage source (works with all abilities).
    /// </summary>
    public interface IOnHitProcEffect
    {
        /// <summary>
        /// Unique identifier for this proc effect.
        /// </summary>
        string ProcKey { get; }

        /// <summary>
        /// Chance [0..1] to trigger this proc on hit. Evaluated independently per hit.
        /// </summary>
        float TriggerChance { get; }

        /// <summary>
        /// Cooldown in seconds. Once triggered, this proc cannot trigger again for N seconds.
        /// </summary>
        float CooldownSeconds { get; }

        /// <summary>
        /// Max stacks. Once exceeded, oldest procs are removed (FIFO).
        /// -1 = unlimited stacks.
        /// </summary>
        int MaxStacks { get; }

        /// <summary>
        /// Called by the proc system to evaluate and execute the proc.
        /// Returns true if the proc triggered, false otherwise.
        /// damage: the damage context that triggered the check
        /// procManager: reference to proc system for logging/scheduling
        /// </summary>
        bool Evaluate(Damage damage, IOnHitProcManager procManager);
    }
}
