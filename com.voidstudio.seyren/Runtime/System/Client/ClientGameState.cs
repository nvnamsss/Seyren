using System;
using System.Collections.Generic;
using UnityEngine;

namespace Seyren.System.Client
{
    /// <summary>
    /// Lightweight client-side game state model.
    /// Serves as the single source of truth for all client visualization and UI.
    /// 
    /// NOTE: Client does NOT run Seyren Universe logic. Server executes all game logic,
    /// broadcasts EventLog events, and client applies them to ClientGameState.
    /// All visualization/UI reads from ClientGameState.
    /// </summary>
    public class ClientGameState
    {
        private readonly Dictionary<int, ClientUnit> _units = new Dictionary<int, ClientUnit>();
        private readonly Dictionary<string, ClientAbility> _abilities = new Dictionary<string, ClientAbility>();
        private readonly Dictionary<int, ClientBuff> _buffs = new Dictionary<int, ClientBuff>();
        private readonly Dictionary<string, ClientResource> _resources = new Dictionary<string, ClientResource>();

        /// <summary>
        /// Fired when a unit's health changes.
        /// Parameters: (unitID, newHealth, maxHealth)
        /// </summary>
        public event Action<int, float, float> OnUnitHealthChanged;

        /// <summary>
        /// Fired when an ability's cooldown or availability changes.
        /// Parameters: (abilityID, isAvailable, cooldownRemaining)
        /// </summary>
        public event Action<string, bool, float> OnAbilityAvailableChanged;

        /// <summary>
        /// Fired when a buff is applied to a unit.
        /// Parameters: (unitID, buffType, duration, stacks)
        /// </summary>
        public event Action<int, string, float, int> OnBuffApplied;

        /// <summary>
        /// Fired when a buff expires or is removed from a unit.
        /// Parameters: (unitID, buffID, buffType)
        /// </summary>
        public event Action<int, int, string> OnBuffExpired;

        /// <summary>
        /// Fired when a resource amount changes.
        /// Parameters: (resourceType, current, max)
        /// </summary>
        public event Action<string, float, float> OnResourceChanged;

        /// <summary>
        /// Fired when a unit is spawned in the game world.
        /// Parameters: (unitID, refID)
        /// </summary>
        public event Action<int, string> OnUnitSpawned;

        /// <summary>
        /// Fired when a unit despawns (dies or leaves the game).
        /// Parameters: (unitID, refID)
        /// </summary>
        public event Action<int, string> OnUnitDespawned;

        /// <summary>
        /// Get all active units in the game state.
        /// </summary>
        public IReadOnlyDictionary<int, ClientUnit> Units => _units;

        /// <summary>
        /// Get all active abilities.
        /// </summary>
        public IReadOnlyDictionary<string, ClientAbility> Abilities => _abilities;

        /// <summary>
        /// Get all active buffs.
        /// </summary>
        public IReadOnlyDictionary<int, ClientBuff> Buffs => _buffs;

        /// <summary>
        /// Get all resources.
        /// </summary>
        public IReadOnlyDictionary<string, ClientResource> Resources => _resources;

        /// <summary>
        /// Try to get a unit by ID.
        /// </summary>
        public bool TryGetUnit(int unitID, out ClientUnit unit)
        {
            return _units.TryGetValue(unitID, out unit);
        }

        /// <summary>
        /// Try to get an ability by ID.
        /// </summary>
        public bool TryGetAbility(string abilityID, out ClientAbility ability)
        {
            return _abilities.TryGetValue(abilityID, out ability);
        }

        /// <summary>
        /// Try to get a buff by ID.
        /// </summary>
        public bool TryGetBuff(int buffID, out ClientBuff buff)
        {
            return _buffs.TryGetValue(buffID, out buff);
        }

        /// <summary>
        /// Try to get a resource by type.
        /// </summary>
        public bool TryGetResource(string resourceType, out ClientResource resource)
        {
            return _resources.TryGetValue(resourceType, out resource);
        }

        /// <summary>
        /// Register a unit in the game state.
        /// </summary>
        public void RegisterUnit(ClientUnit unit)
        {
            _units[unit.ID] = unit;
            OnUnitSpawned?.Invoke(unit.ID, unit.RefID);
        }

        /// <summary>
        /// Remove a unit from the game state.
        /// </summary>
        public void UnregisterUnit(int unitID)
        {
            if (_units.TryGetValue(unitID, out var unit))
            {
                _units.Remove(unitID);
                OnUnitDespawned?.Invoke(unit.ID, unit.RefID);
            }
        }

        /// <summary>
        /// Update a unit's transform (position and rotation).
        /// </summary>
        public void UpdateUnitTransform(int unitID, UnityEngine.Vector3 position, UnityEngine.Quaternion rotation)
        {
            if (_units.TryGetValue(unitID, out var unit))
            {
                unit.UpdateTransform(position, rotation);
                _units[unitID] = unit;
            }
        }

        /// <summary>
        /// Update a unit's health.
        /// </summary>
        public void UpdateUnitHealth(int unitID, float hp, float maxHP)
        {
            if (_units.TryGetValue(unitID, out var unit))
            {
                unit.SetHealth(hp);
                if (!Mathf.Approximately(unit.MaxHP, maxHP))
                {
                    unit.MaxHP = maxHP;
                }
                _units[unitID] = unit;
                OnUnitHealthChanged?.Invoke(unitID, unit.HP, unit.MaxHP);
            }
        }

        /// <summary>
        /// Register or update an ability in the player's ability bar.
        /// </summary>
        public void RegisterAbility(ClientAbility ability)
        {
            _abilities[ability.ID] = ability;
        }

        /// <summary>
        /// Set an ability on cooldown.
        /// </summary>
        public void SetAbilityCooldown(string abilityID, float cooldownDuration)
        {
            if (_abilities.TryGetValue(abilityID, out var ability))
            {
                ability.StartCooldown(cooldownDuration);
                _abilities[abilityID] = ability;
                OnAbilityAvailableChanged?.Invoke(abilityID, ability.IsAvailable, ability.CooldownRemaining);
            }
        }

        /// <summary>
        /// Instantly reset an ability's cooldown.
        /// </summary>
        public void ResetAbilityCooldown(string abilityID)
        {
            if (_abilities.TryGetValue(abilityID, out var ability))
            {
                ability.ResetCooldown();
                _abilities[abilityID] = ability;
                OnAbilityAvailableChanged?.Invoke(abilityID, ability.IsAvailable, ability.CooldownRemaining);
            }
        }

        /// <summary>
        /// Apply a buff to a unit.
        /// </summary>
        public void ApplyBuff(int buffID, int unitID, string buffType, float duration, int stacks = 1, int sourceID = 0)
        {
            var buff = new ClientBuff(buffID, buffType, duration, stacks, sourceID);
            _buffs[buffID] = buff;

            if (_units.TryGetValue(unitID, out var unit))
            {
                if (!unit.BuffIDs.Contains(buffID))
                {
                    unit.BuffIDs.Add(buffID);
                }
                _units[unitID] = unit;
            }

            OnBuffApplied?.Invoke(unitID, buffType, duration, stacks);
        }

        /// <summary>
        /// Remove a buff from the game state.
        /// </summary>
        public void RemoveBuff(int buffID)
        {
            if (_buffs.TryGetValue(buffID, out var buff))
            {
                // Remove from all units that have it
                foreach (var unitKvp in _units)
                {
                    var unit = unitKvp.Value;
                    if (unit.BuffIDs.Contains(buffID))
                    {
                        unit.BuffIDs.Remove(buffID);
                        _units[unitKvp.Key] = unit;
                    }
                }

                _buffs.Remove(buffID);
                OnBuffExpired?.Invoke(buffID, buffID, buff.BuffType);
            }
        }

        /// <summary>
        /// Register or update a resource (e.g., mana, energy).
        /// </summary>
        public void RegisterResource(ClientResource resource)
        {
            _resources[resource.Type] = resource;
            OnResourceChanged?.Invoke(resource.Type, resource.Current, resource.Max);
        }

        /// <summary>
        /// Update a resource's current amount.
        /// </summary>
        public void UpdateResource(string resourceType, float current)
        {
            if (_resources.TryGetValue(resourceType, out var resource))
            {
                resource.Set(current);
                _resources[resourceType] = resource;
                OnResourceChanged?.Invoke(resourceType, resource.Current, resource.Max);
            }
        }

        /// <summary>
        /// Spend an amount of a resource.
        /// </summary>
        public bool TrySpendResource(string resourceType, float amount)
        {
            if (_resources.TryGetValue(resourceType, out var resource))
            {
                if (resource.CanSpend(amount))
                {
                    resource.Spend(amount);
                    _resources[resourceType] = resource;
                    OnResourceChanged?.Invoke(resourceType, resource.Current, resource.Max);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Update all ticking systems (cooldowns, buffs, resources).
        /// Call this once per frame from the connector/network manager.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            // Tick ability cooldowns
            foreach (var abilityKvp in _abilities)
            {
                var ability = abilityKvp.Value;
                var wasAvailable = ability.IsAvailable;
                ability.TickCooldown(deltaSeconds);
                _abilities[abilityKvp.Key] = ability;

                if (wasAvailable != ability.IsAvailable)
                {
                    OnAbilityAvailableChanged?.Invoke(ability.ID, ability.IsAvailable, ability.CooldownRemaining);
                }
            }

            // Tick buffs and remove expired ones
            var expiredBuffs = new List<int>();
            foreach (var buffKvp in _buffs)
            {
                var buff = buffKvp.Value;
                buff.Tick(deltaSeconds);
                _buffs[buffKvp.Key] = buff;

                if (!buff.IsActive)
                {
                    expiredBuffs.Add(buffKvp.Key);
                }
            }

            foreach (var buffID in expiredBuffs)
            {
                RemoveBuff(buffID);
            }

            // Tick resources (regeneration)
            foreach (var resourceKvp in _resources)
            {
                var resource = resourceKvp.Value;
                resource.Tick(deltaSeconds);
                _resources[resourceKvp.Key] = resource;
            }
        }

        /// <summary>
        /// Clear all game state (called on disconnect or new game).
        /// </summary>
        public void Clear()
        {
            _units.Clear();
            _abilities.Clear();
            _buffs.Clear();
            _resources.Clear();
        }
    }
}
