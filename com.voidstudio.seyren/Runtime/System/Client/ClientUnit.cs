using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seyren.System.Client
{
    /// <summary>
    /// Lightweight client-side representation of a unit.
    /// Contains only data needed for visualization and UI, not game logic.
    /// </summary>
    public struct ClientUnit
    {
        /// <summary>
        /// Unique internal ID for dictionary lookups (O(1) performance).
        /// </summary>
        public int ID { get; set; }

        /// <summary>
        /// Human-readable reference ID (UUID-style) for display and debugging.
        /// </summary>
        public string RefID { get; set; }

        /// <summary>
        /// Current world position of the unit.
        /// </summary>
        public Vector3 Position { get; set; }

        /// <summary>
        /// Current rotation of the unit.
        /// </summary>
        public Quaternion Rotation { get; set; }

        /// <summary>
        /// Current health points.
        /// </summary>
        public float HP { get; set; }

        /// <summary>
        /// Maximum health points.
        /// </summary>
        public float MaxHP { get; set; }

        /// <summary>
        /// Current animation state name (e.g., "Idle", "Walk", "Attack", "Cast").
        /// </summary>
        public string AnimationState { get; set; }

        /// <summary>
        /// List of buff IDs currently applied to this unit.
        /// </summary>
        public List<int> BuffIDs { get; set; }

        public ClientUnit(int id, string refId, Vector3 position = default, Quaternion rotation = default)
        {
            ID = id;
            RefID = refId;
            Position = position;
            Rotation = rotation == Quaternion.identity ? Quaternion.identity : rotation;
            HP = 0f;
            MaxHP = 100f;
            AnimationState = "Idle";
            BuffIDs = new List<int>();
        }

        /// <summary>
        /// Calculate health as a percentage [0..1].
        /// </summary>
        public float HealthPercent => MaxHP > 0f ? HP / MaxHP : 0f;

        /// <summary>
        /// Check if unit is alive (HP > 0).
        /// </summary>
        public bool IsAlive => HP > 0f;

        /// <summary>
        /// Update the unit's position and rotation.
        /// </summary>
        public void UpdateTransform(Vector3 newPosition, Quaternion newRotation)
        {
            Position = newPosition;
            Rotation = newRotation;
        }

        /// <summary>
        /// Update health and clamp to valid range.
        /// </summary>
        public void SetHealth(float value)
        {
            HP = Mathf.Clamp(value, 0f, MaxHP);
        }

        /// <summary>
        /// Heal the unit by an amount.
        /// </summary>
        public void Heal(float amount)
        {
            SetHealth(HP + amount);
        }

        /// <summary>
        /// Damage the unit by an amount.
        /// </summary>
        public void TakeDamage(float amount)
        {
            SetHealth(HP - amount);
        }
    }
}
