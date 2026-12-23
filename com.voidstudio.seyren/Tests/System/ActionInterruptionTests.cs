using NUnit.Framework;
using Seyren.System.Actions;
using Seyren.System.Buffs;
using Seyren.System.Units;
using Seyren.System.States;
using System;
using System.Collections.Generic;

namespace Seyren.Tests.System
{
    [TestFixture]
    public class ActionInterruptionTests
    {
        private MockActionQueue actionQueue;
        private MockCastAction castAction;
        private InterruptingBuffBuff stunnedBuff;

        [SetUp]
        public void Setup()
        {
            actionQueue = new MockActionQueue();
            castAction = new MockCastAction(2.0f);
            // Create buff with null units for this test
            stunnedBuff = new TestStunBuff(null, null, 2.0f);
        }

        [Test]
        public void InterruptingBuff_CancelsCurrentAction()
        {
            // Arrange
            int interruptCallCount = 0;
            actionQueue.OnActionInterrupted += (_) => interruptCallCount++;
            
            actionQueue.Enqueue(castAction);
            castAction.Start();

            // Act
            stunnedBuff.OnInterruptCallback?.Invoke(null);
            
            // Assert
            Assert.IsTrue(castAction.IsCompleted, "Action should be completed after interrupt");
            Assert.AreEqual(1, interruptCallCount, "Interrupt event should fire once");
        }

        [Test]
        public void InterruptingBuff_CanInterruptPropertyIsTrue()
        {
            // Assert
            Assert.IsTrue(stunnedBuff.CanInterrupt, "Interrupting buff should have CanInterrupt = true");
        }

        [Test]
        public void InterruptCallback_FiresCorrectly()
        {
            // Arrange
            int callbackInvocations = 0;

            Action<IUnit> callback = (unit) =>
            {
                callbackInvocations++;
            };

            stunnedBuff.OnInterruptCallback = callback;

            // Act
            stunnedBuff.OnInterruptCallback?.Invoke(null);

            // Assert
            Assert.AreEqual(1, callbackInvocations, "Callback should be invoked exactly once");
        }

        [Test]
        public void InterruptCallback_CanBeNull()
        {
            // Arrange
            stunnedBuff.OnInterruptCallback = null;

            // Act & Assert - Should not throw
            Assert.DoesNotThrow(() =>
            {
                stunnedBuff.OnInterruptCallback?.Invoke(null);
            }, "Null callback should not throw");
        }

        [Test]
        public void InterruptingBuff_InterruptCallbackIsReplaceable()
        {
            // Arrange
            int firstCallCount = 0;
            int secondCallCount = 0;

            stunnedBuff.OnInterruptCallback = (_) => firstCallCount++;
            stunnedBuff.OnInterruptCallback?.Invoke(null);

            // Act - Replace callback
            stunnedBuff.OnInterruptCallback = (_) => secondCallCount++;
            stunnedBuff.OnInterruptCallback?.Invoke(null);

            // Assert
            Assert.AreEqual(1, firstCallCount, "First callback should be called once");
            Assert.AreEqual(1, secondCallCount, "Second callback should be called once");
        }

        [Test]
        public void InterruptingBuff_WithMultipleActions()
        {
            // Arrange
            var action1 = new MockCastAction(2.0f);
            var action2 = new MockCastAction(1.5f);

            actionQueue.Enqueue(action1);
            action1.Start();

            // Act - Interrupt first action
            stunnedBuff.OnInterruptCallback?.Invoke(null);
            Assert.IsTrue(action1.IsCompleted, "First action should be cancelled");

            // Now queue and start second action
            actionQueue.Enqueue(action2);
            action2.Start();

            // Interrupt second action with different buff
            var stun2 = new TestStunBuff(null, null, 1.0f);
            stun2.OnInterruptCallback?.Invoke(null);

            // Assert
            Assert.IsTrue(action2.IsCompleted, "Second action should be cancelled");
        }
    }

    /// <summary>
    /// Mock ActionQueue for testing interrupt mechanics
    /// </summary>
    public class MockActionQueue
    {
        private Queue<IAction> queue = new Queue<IAction>();
        public event Action<IAction> OnActionInterrupted;

        public void Enqueue(IAction action) => queue.Enqueue(action);
        
        public IAction Peek() => queue.Count > 0 ? queue.Peek() : null;

        public void InterruptCurrentAction()
        {
            if (queue.Count > 0)
            {
                IAction current = queue.Peek();
                current?.Cancel();
                OnActionInterrupted?.Invoke(current);
            }
        }
    }

    /// <summary>
    /// Test stun buff that interrupts
    /// </summary>
    public class TestStunBuff : InterruptingBuffBuff
    {
        public TestStunBuff(IUnit owner, IUnit target, float duration)
            : base(owner, target, duration, "test_stun")
        {
        }

        public override void OnApply()
        {
            // Test implementation
        }

        public override void OnExpire()
        {
            // Test implementation
        }
    }

    /// <summary>
    /// Test normal buff that does NOT interrupt
    /// </summary>
    public class TestNormalBuff : InterruptingBuffBuff
    {
        public TestNormalBuff(IUnit owner, IUnit target, float duration)
            : base(owner, target, duration, "test_normal")
        {
        }

        public override bool CanInterrupt => false; // Override to disable interruption

        public override void OnApply()
        {
            // Test implementation
        }

        public override void OnExpire()
        {
            // Test implementation
        }
    }
}
