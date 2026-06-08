using System;
using System.Collections.Generic;
using Seyren.System.Common;
using Seyren.System.Units;
using Seyren.Universe;
using UnityEngine;

namespace Seyren.System.Displacement
{
    /// <summary>
    /// Pluggable motion curve for a displacement effect.
    /// Implementations move <see cref="DisplacementData.target"/> via
    /// <c>target.Move()</c> on each call to <see cref="Apply"/>.
    /// </summary>
    public interface IDisplacementMotion
    {
        /// <summary>Advance the displacement by one tick. Set <see cref="DisplacementData.active"/> to false when complete.</summary>
        void Apply(ITime time, DisplacementData data);
    }

    /// <summary>
    /// Runtime state for a single displacement effect applied to one unit.
    /// </summary>
    public class DisplacementData
    {
        /// <summary>The unit being displaced.</summary>
        public IUnit target;

        /// <summary>Normalized XZ direction of the displacement (Y is always 0).</summary>
        public Vector3 direction;

        /// <summary>Total distance to travel over the full duration.</summary>
        public float distance;

        /// <summary>Total duration in seconds.</summary>
        public float duration;

        /// <summary>Elapsed time since the displacement started.</summary>
        public float elapsed;

        /// <summary>How far the unit has already been moved (used for delta-based motion).</summary>
        public float distanceMoved;

        /// <summary>Whether this displacement is still active.</summary>
        public bool active = true;

        public DisplacementData(IUnit target, Vector3 direction, float distance, float duration)
        {
            this.target    = target;
            this.direction = direction;
            this.distance  = distance;
            this.duration  = duration;
        }
    }

    internal class DisplacementInstance
    {
        public readonly DisplacementData data;
        public readonly IDisplacementMotion motion;

        public DisplacementInstance(DisplacementData data, IDisplacementMotion motion)
        {
            this.data   = data;
            this.motion = motion;
        }
    }

    /// <summary>
    /// Manages horizontal (XZ) displacement effects: knockback, pull, and lateral push.
    /// Vertical displacement (knockup) is handled separately by <c>KnockupSystem</c>.
    ///
    /// Usage:
    /// <code>
    ///   universe.DisplacementSystem.Apply(target, direction, distance, duration);
    /// </code>
    ///
    /// Drive by calling <see cref="Loop"/> once per frame (registered on <c>ITime.OnTick</c>).
    /// </summary>
    public class DisplacementSystem : ILoop
    {
        public static ISeyrenLogger DefaultLogger { get; set; }

        /// <summary>Fired when a displacement effect begins on a unit.</summary>
        public event Action<IUnit> OnDisplacementStarted;

        /// <summary>Fired when a displacement effect ends (naturally or via <see cref="Remove"/>).</summary>
        public event Action<IUnit> OnDisplacementEnded;

        private readonly Dictionary<string, DisplacementInstance> _active =
            new Dictionary<string, DisplacementInstance>();

        private readonly IDisplacementMotion _defaultMotion;

        public DisplacementSystem() : this(new LinearDisplacementMotion()) { }

        public DisplacementSystem(IDisplacementMotion defaultMotion)
        {
            _defaultMotion = defaultMotion;
        }

        /// <summary>
        /// Applies a displacement to <paramref name="target"/>, moving it to
        /// <paramref name="location"/> over <paramref name="duration"/> seconds.
        /// Direction and distance are computed from the unit's current position.
        /// If the unit is already at the location the call is a no-op.
        /// </summary>
        /// <param name="target">Unit to displace.</param>
        /// <param name="location">World-space destination (Y component is ignored).</param>
        /// <param name="duration">Duration in seconds.</param>
        public void Apply(IUnit target, Vector3 location, float duration)
        {
            if (target == null)
            {
                DefaultLogger?.Warn("DisplacementSystem.Apply: target is null.");
                return;
            }

            Vector3 delta = location - target.Location;
            delta.y = 0f;
            float distance = delta.magnitude;

            if (distance < 0.0001f) return;

            Apply(target, delta / distance, distance, duration);
        }

        /// <summary>
        /// Applies a displacement to <paramref name="target"/>.
        /// If a displacement is already active on this unit it is replaced.
        /// </summary>
        /// <param name="target">Unit to displace.</param>
        /// <param name="direction">World-space XZ direction (will be flattened and normalized).</param>
        /// <param name="distance">Total distance in units.</param>
        /// <param name="duration">Duration in seconds.</param>
        public void Apply(IUnit target, Vector3 direction, float distance, float duration)
        {
            if (target == null || distance <= 0f || duration <= 0f)
            {
                DefaultLogger?.Warn("DisplacementSystem.Apply: invalid parameters.");
                return;
            }

            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude < 0.0001f)
            {
                DefaultLogger?.Warn("DisplacementSystem.Apply: zero-length direction.");
                return;
            }
            flatDir.Normalize();

            var data     = new DisplacementData(target, flatDir, distance, duration);
            var instance = new DisplacementInstance(data, _defaultMotion);

            _active[target.ID] = instance;

            target.ObjectStatus |= ObjectStatus.Displaced;
            OnDisplacementStarted?.Invoke(target);
        }

        /// <summary>
        /// Immediately stops the active displacement on <paramref name="target"/>, if any.
        /// </summary>
        public void Remove(IUnit target)
        {
            if (target == null) return;
            if (_active.Remove(target.ID))
                ClearStatus(target);
        }

        public void Loop(ITime time)
        {
            if (_active.Count == 0) return;

            List<string> toRemove = null;

            foreach (DisplacementInstance inst in _active.Values)
            {
                inst.motion.Apply(time, inst.data);
                if (!inst.data.active)
                {
                    if (toRemove == null) toRemove = new List<string>();
                    toRemove.Add(inst.data.target.ID);
                }
            }

            if (toRemove == null) return;
            foreach (string id in toRemove)
            {
                if (_active.TryGetValue(id, out DisplacementInstance inst))
                {
                    ClearStatus(inst.data.target);
                    _active.Remove(id);
                }
            }
        }

        private void ClearStatus(IUnit target)
        {
            target.ObjectStatus &= ~ObjectStatus.Displaced;
            OnDisplacementEnded?.Invoke(target);
        }
    }
}
