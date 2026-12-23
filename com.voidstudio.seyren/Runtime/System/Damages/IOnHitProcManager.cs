using Seyren.System.Units;
using System.Collections.Generic;

namespace Seyren.System.Damages
{
    /// <summary>
    /// Manages proc evaluation and execution. Consulted by damage engine on hit.
    /// Registered on concrete Universe implementor (Labs: LabUniverse or Main.Instance.universe).
    /// </summary>
    public interface IOnHitProcManager
    {
        /// <summary>
        /// Register a proc effect on a unit. Persists until manually unregistered or unit dies.
        /// </summary>
        void RegisterProc(IUnit target, IOnHitProcEffect proc);

        /// <summary>
        /// Unregister a proc from a unit.
        /// </summary>
        void UnregisterProc(IUnit target, string procKey);

        /// <summary>
        /// Evaluate all active procs on the defending unit.
        /// Called automatically by DamageEngine.DamageTarget().
        /// Returns true if any proc triggered and fired an ability.
        /// </summary>
        bool EvaluateProcs(Damage damage);

        /// <summary>
        /// Get all active procs on a unit.
        /// </summary>
        IReadOnlyList<IOnHitProcEffect> GetProcs(IUnit target);
    }
}
