using UnityEngine;
using Seyren.System.Units;
using System.Collections.Generic;
using Seyren.Visual;

namespace Seyren.System.Abilities
{
    public class AbilityContext
    {
        public int level;
        public IUnit caster;
        public IUnit target;
        public Vector3? location;
        // vector start and end for ability that has a line effect
        public Vector3? start;
        public Vector3? end;
        public Dictionary<string, IVisualEffect> visualEffects = new Dictionary<string, IVisualEffect>();
        /// <summary>
        /// Per-cast modifiers applied at execution time. Only modifiers in this list are applied for this cast.
        /// This allows different cast instances of the same ability to apply different modifiers without affecting
        /// ability-level modifier configuration.
        /// </summary>
        public List<IAbilityGraphModifier> modifiers = new List<IAbilityGraphModifier>();
    }

}