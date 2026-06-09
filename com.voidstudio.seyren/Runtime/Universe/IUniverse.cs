using System;
using System.Collections.Generic;
using Seyren.System.Abilities;
using Seyren.System.Damages;
using Seyren.System.Common;
using Seyren.System.Units;
using Seyren.System.Items;
using Seyren.System.Buffs;
using UnityEngine;
using Seyren.System.Knockup;
using Seyren.System.Displacement;
using Seyren.Gameplay;

namespace Seyren.Universe
{

    // Todo: IUniverse now becomes an abstract class with minimum implementation
    public interface IUniverse
    {
        abstract ITime Time { get; }
        abstract ISpace Space { get; }

        void CallAPI<T1, T2, T3>(T1 p1, T2 p2, T3 p3);
        // This function allow the client to call an API function with a name and parameters
        void CallAPI(string functionName, object[] parameters);

        // Need a function to allow the Universe notify changed to the client
        IUnit SpawnUnit(string unitID, Vector3 location, Quaternion rotation);
        void MoveTo(string unitID, Vector3 location);
    }



    /// <summary>
    /// Represents an abstract base class for universe simulation.
    /// A universe contains fundamental components like time and space, and processes periodic updates through a loop mechanism.
    /// </summary>
    /// <remarks>
    /// The Universe class serves as a foundation for creating different types of universe simulations.
    /// It manages the temporal and spatial aspects through ITime and ISpace interfaces.
    /// The class implements a tick-based update system where the Loop method is called on each time tick.
    /// </remarks>
    /// <seealso cref="ITime"/>
    /// <seealso cref="ISpace"/>
    public abstract class Universe
    {
        // List event here
        public event GameEventHandler<IUnit, Damage> OnUnitTookDamage;
        public event GameEventHandler<IUnit> OnUnitDied;
        public event GameEventHandler<IUnit> OnUnitCreated;
        public event GameEventHandler<IUnit> OnUnitRemoved;

        public ITime Time { get; }
        public ISpace Space { get; }
        public IAbilitySystem AbilitySystem { get; set; }
        public KnockupSystem KnockupSystem { get; set; }
        public DisplacementSystem DisplacementSystem { get; set; }
        public BuffSystem BuffSystem { get; set; }
        public DamageOverTimeManager DamageOverTimeManager { get; set; }
        public IOnHitProcManager ProcManager { get; set; }
        private CoreGameplay gameplay;
        private Dictionary<Type, object> _idGenerators;

        public Universe(ITime time, ISpace space)
        {
            this.Time = time;
            this.Space = space;
            this.DamageOverTimeManager = new DamageOverTimeManager();
            this._idGenerators = new Dictionary<Type, object>();
            
            // Initialize ID generators for all major entity types
            GetIdGenerator<IUnit>();
            GetIdGenerator<IItem>();
            GetIdGenerator<IBuff>();
            GetIdGenerator<Ability>();
            GetIdGenerator<DamageOverTime>();
        }

        /// <summary>
        /// Gets the ID generator for the specified entity type.
        /// Creates a new generator if one doesn't exist yet.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <returns>The ID generator for type T.</returns>
        public IIdGenerator<T> GetIdGenerator<T>() where T : class
        {
            Type key = typeof(T);
            if (!_idGenerators.TryGetValue(key, out var generator))
            {
                generator = new AutoIncrementIdGenerator<T>();
                _idGenerators[key] = generator;
            }
            return (IIdGenerator<T>)generator;
        }

        public void Initialize()
        {
            Time.OnTick += loop;
            DamageEngine.OnInflictedDamage += (damage) =>
            {
                OnUnitTookDamage?.Invoke(damage.Target, damage);
            };
        }

        /*
        Logic goes here
        This function will be called every tick of the time
        */
        /// <summary>
        /// Logic goes here.
        /// This function will be called every tick of the time.
        /// </summary>
        public abstract void Loop();
        private void loop(ITime time)
        {
            Loop();
            if (gameplay != null)
            {
                gameplay.Loop(time);
            }
        }

        /// <summary>
        /// Creates a new unit in the universe at the specified location and rotation.
        /// </summary>
        /// <param name="unitID">The type identifier for the unit</param>
        /// <param name="location">The spawn position of the unit</param>
        /// <param name="rotation">The initial rotation of the unit</param>
        /// <returns>The created unit instance</returns>
        public virtual void CreateUnit(IUnit unit)
        {
            OnUnitCreated?.Invoke(unit);

            Space.AddUnit(unit);
        }

        public virtual void KillUnit(IUnit unit)
        {
            Space.RemoveUnit(unit);
            OnUnitDied?.Invoke(unit);
            // change state to dead
        }

        /// <summary>
        /// Removes a unit from the universe immediately and triggers OnUnitRemoved event.
        /// Use this to clean up units that should be destroyed (e.g., subscribe to OnUnitRemoved to destroy GameObjects).
        /// </summary>
        public virtual void RemoveUnit(IUnit unit)
        {
            Space.RemoveUnit(unit);
            OnUnitRemoved?.Invoke(unit);
        }

        public virtual void SetGameplay(CoreGameplay gameplay)
        {
            this.gameplay = gameplay;
        }
    }
}