using Seyren.System.Units;
using System;

namespace Seyren.System.Buffs
{
    /// <summary>
    /// Base class for buffs that interrupt actions (CC effects like stun, root, silence).
    /// When applied, these buffs automatically trigger action cancellation via their OnInterruptCallback.
    /// </summary>
    public abstract class InterruptingBuffBuff : IBuff
    {
        protected IUnit owner;
        protected IUnit target;
        protected float duration;
        protected float remainingTime;
        protected string buffId;

        public InterruptingBuffBuff(IUnit owner, IUnit target, float duration, string buffId)
        {
            this.owner = owner;
            this.target = target;
            this.duration = duration;
            this.remainingTime = duration;
            this.buffId = buffId;
        }

        public virtual string GetId() => buffId;
        public virtual IUnit GetOwner() => owner;
        public virtual IUnit GetTarget() => target;
        public virtual float GetDuration() => duration;
        public virtual float GetRemainingTime() => remainingTime;
        public virtual bool IsExpired() => remainingTime <= 0f;
        public virtual bool CanInterrupt => true;

        /// <summary>
        /// Callback invoked when this buff interrupts actions.
        /// Default: cancel current casting action
        /// </summary>
        public Action<IUnit> OnInterruptCallback { get; set; }

        public virtual void OnApply()
        {
            // Override in subclasses for specific buff effects
        }

        public virtual void OnExpire()
        {
            // Override in subclasses for cleanup
        }

        public virtual void OnTick(float deltaTime)
        {
            remainingTime -= deltaTime;
        }

        public virtual void ApplyBuffToUnit(IUnit targetUnit)
        {
            OnApply();
        }
    }
}
