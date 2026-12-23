using System;
using System.Collections.Generic;
using Seyren.Universe;

namespace Seyren.System.Actions
{
    public abstract class ActionQueue : ILoop
    {
        public abstract void Enqueue(IAction action);
        public abstract IAction Dequeue();
        public abstract IAction Peek();

        public abstract bool IsEmpty();

        public abstract void Loop(ITime time);
        public abstract void Clear();
    }

    /// <summary>
    /// ActionQueue is a queue of actions that can be executed in order.
    /// Only one action can be executed at a time.
    /// Supports interruption via interrupt callbacks (e.g. from buff system).
    /// </summary>
    public class LabActionQueue : ActionQueue
    {
        private Queue<IAction> queue = new Queue<IAction>();
        private Action<LabActionQueue> _interruptCallback;

        public override void Enqueue(IAction action)
        {
            queue.Enqueue(action);
        }

        public override IAction Dequeue()
        {
            return queue.Dequeue();
        }

        public override IAction Peek()
        {
            return queue.Count > 0 ? queue.Peek() : null;
        }

        public override bool IsEmpty()
        {
            return queue.Count == 0;
        }

        /// <summary>
        /// Register a callback that handles action interruption (e.g., from buff application).
        /// Called by buff system when an interrupting buff is applied to the unit.
        /// </summary>
        /// <param name="callback">Callback to invoke when interrupt is needed</param>
        public void RegisterInterruptCallback(Action<LabActionQueue> callback)
        {
            _interruptCallback = callback;
        }

        /// <summary>
        /// Cancel the current action (if any) via interrupt mechanism.
        /// Used by buff system to interrupt actions when CC is applied.
        /// </summary>
        public void InterruptCurrentAction()
        {
            if (queue.Count > 0)
            {
                IAction currentAction = queue.Peek();
                if (!currentAction.IsCompleted && currentAction is { })
                {
                    // Cancel the action if it supports cancellation
                    currentAction.Cancel();
                }
            }
        }

        public override void Loop(ITime time)
        {
            while (queue.Count > 0 && queue.Peek().IsCompleted)
            {
                queue.Dequeue();
            }

            if (queue.Count > 0)
            {
                IAction action = queue.Peek();
                if (!action.IsStarted)
                {
                    action.Start();
                }
                
                action.Loop(time);
            }
        }

        public override void Clear()
        {
            while (queue.Count > 0)
            {
                IAction action = queue.Dequeue();
                action.Stop();
            }
        }
    }
}