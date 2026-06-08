using UnityEngine;
using Seyren.Universe;

namespace Seyren.System.Displacement
{
    /// <summary>
    /// Moves a unit at constant speed along the displacement direction, decelerating
    /// smoothly to zero at the end using an ease-out curve (1 - t).
    ///
    /// The unit is moved via accumulated position deltas so that any external
    /// movement (e.g. unit walking) composes correctly.
    /// </summary>
    public class LinearDisplacementMotion : IDisplacementMotion
    {
        public void Apply(ITime time, DisplacementData data)
        {
            data.elapsed += time.DeltaTime;

            if (data.elapsed >= data.duration)
            {
                data.active = false;
                return;
            }

            // Ease-out: speed starts at full and fades to zero.
            float t           = data.elapsed / data.duration;
            float totalMoved  = data.distance * (1f - (1f - t) * (1f - t));
            float delta       = totalMoved - data.distanceMoved;
            data.distanceMoved = totalMoved;

            Vector3 pos = data.target.Location;
            data.target.Move(pos + data.direction * delta);
        }
    }
}
