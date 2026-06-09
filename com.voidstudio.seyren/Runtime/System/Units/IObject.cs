using System.Collections.Generic;
using UnityEngine;

namespace Seyren.System.Units
{
    public interface IAnimable
    {
        float AnimationSpeed { get; set; }
        float TurnSpeed { get; set; }
    }
    public interface ICoordinate
    {
        Vector3 Location { get; }
        Vector3 Size { get; set; }
        Quaternion Rotation { get; }
        Vector3 Forward { get; }
    }
    
    public interface IAttachable
    {
        IAttachable AttactedObject { get; }
        List<IAttachable> Attachments { get; set; }
        Quaternion Rotation { get; set; }
        float ZIndex { get; set; }

        void Update();
    }


    /// <summary>
    /// Core interface for all objects in the Seyren system.
    /// Provides identification via integer ID (for queries) and optional RefID UUID (for display).
    /// </summary>
    public interface IObject : ICoordinate
    {
        /// <summary>
        /// Integer identifier for this object.
        /// Used as the primary key for lookups and queries. Unique per entity type.
        /// </summary>
        int ID { get; }

        /// <summary>
        /// UUID-based reference identifier for display and human-readable purposes.
        /// </summary>
        string RefID { get; }

        ObjectStatus ObjectStatus { get; set; }
        bool IsActive { get; }
    }
}

