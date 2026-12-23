using NUnit.Framework;
using Seyren.System.Actions;
using Seyren.System.Buffs;
using Seyren.System.Units;
using Seyren.System.States;
using Seyren.Universe;
using UnityEngine;
using System;
using Seyren.System.Common;

namespace Seyren.Tests.System
{
    [TestFixture]
    public class ActionCancellationTests
    {
        private ITime mockTime;
        private MockCastAction castAction;

        [SetUp]
        public void Setup()
        {
            mockTime = new MockTime(0.1f); // 100ms per frame
            castAction = new MockCastAction(2.0f); // 2 second cast
        }

        [Test]
        public void Cancel_OnFirstFrame_CompletesImmediately()
        {
            // Arrange
            bool cancelledEventFired = false;
            castAction.OnCancelled += (_) => cancelledEventFired = true;

            // Act
            castAction.Start();
            castAction.Cancel();

            // Assert
            Assert.IsTrue(castAction.IsCompleted, "Action should be completed after cancel");
            Assert.IsTrue(cancelledEventFired, "OnCancelled event should fire");
            Assert.AreEqual(0f, castAction.ElapsedTime, "Elapsed time should not progress after cancel");
        }

        [Test]
        public void Cancel_OnMidCast_StopsCountdown()
        {
            // Arrange
            castAction.Start();
            var mockTime1 = new MockTime(0.5f);

            // Act
            castAction.Loop(mockTime1);
            float midCastTime = castAction.ElapsedTime;
            
            castAction.Cancel();
            var mockTime2 = new MockTime(0.1f);
            castAction.Loop(mockTime2);
            float afterCancelTime = castAction.ElapsedTime;

            // Assert
            Assert.IsTrue(castAction.IsCompleted, "Action should complete after cancel");
            Assert.AreEqual(midCastTime, afterCancelTime, "Elapsed time should not change after cancel");
        }

        [Test]
        public void Cancel_BeforeStart_CanCancelUnstartedAction()
        {
            // Arrange
            bool cancelledEventFired = false;
            castAction.OnCancelled += (_) => cancelledEventFired = true;

            // Act
            castAction.Cancel();

            // Assert
            Assert.IsTrue(castAction.IsCompleted, "Unstarted action should complete on cancel");
            Assert.IsTrue(cancelledEventFired, "OnCancelled should fire even if not started");
        }

        [Test]
        public void Cancel_LoopIgnoresProgressAfterCancel()
        {
            // Arrange
            castAction.Start();
            var mockTime1 = new MockTime(0.3f);
            castAction.Loop(mockTime1); // Progress to 0.3s

            // Act
            castAction.Cancel();
            float timeBeforePostCancelLoop = castAction.ElapsedTime;
            
            var mockTime2 = new MockTime(0.5f);
            castAction.Loop(mockTime2); // Try to progress further
            float timeAfterPostCancelLoop = castAction.ElapsedTime;

            // Assert
            Assert.AreEqual(timeBeforePostCancelLoop, timeAfterPostCancelLoop, 
                "Loop should not progress elapsed time after cancel");
        }

        [Test]
        public void Cancel_MultipleCallsAreIdempotent()
        {
            // Arrange
            int cancelEventCount = 0;
            castAction.OnCancelled += (_) => cancelEventCount++;
            castAction.Start();

            // Act
            castAction.Cancel();
            int firstCancelCount = cancelEventCount;
            castAction.Cancel();
            int secondCancelCount = cancelEventCount;

            // Assert
            Assert.AreEqual(1, firstCancelCount, "First cancel should fire event");
            Assert.AreEqual(1, secondCancelCount, "Second cancel should not fire additional event");
        }

        [Test]
        public void Cancel_StopIsCalledOnCancel()
        {
            // Arrange
            castAction.Start();
            bool stopCalled = false;
            castAction.OnStoppedDelegate = () => stopCalled = true;

            // Act
            castAction.Cancel();

            // Assert
            Assert.IsTrue(stopCalled, "Stop() should be called during Cancel()");
        }
    }

    /// <summary>
    /// Mock IAction for testing cancel mechanics
    /// </summary>
    public class MockCastAction : IAction
    {
        private float duration;
        private float elapsedTime;
        private bool started;
        private bool completed;
        private bool cancelled;

        private GameEventHandler<IAction> onStarted;
        private GameEventHandler<IAction> onStopped;
        private GameEventHandler<IAction> onCompleted;
        private GameEventHandler<IAction> onCancelled;
        
        public event GameEventHandler<IAction> OnStarted
        {
            add { onStarted += value; }
            remove { onStarted -= value; }
        }

        public event GameEventHandler<IAction> OnStopped
        {
            add { onStopped += value; }
            remove { onStopped -= value; }
        }

        public event GameEventHandler<IAction> OnCompleted
        {
            add { onCompleted += value; }
            remove { onCompleted -= value; }
        }

        public event GameEventHandler<IAction> OnCancelled
        {
            add { onCancelled += value; }
            remove { onCancelled -= value; }
        }
        
        public Action OnStoppedDelegate;

        public MockCastAction(float castDuration)
        {
            duration = castDuration;
            elapsedTime = 0f;
        }

        public string ID => "mock_cast_action";
        public int ActionType => 0;
        public bool IsStarted => started;
        public bool IsCompleted => completed;
        public float ElapsedTime => elapsedTime;

        public Error RunCondition() => null;

        public void Start()
        {
            started = true;
            onStarted?.Invoke(this);
        }

        public void Stop()
        {
            OnStoppedDelegate?.Invoke();
            onStopped?.Invoke(this);
        }

        public void Loop(ITime time)
        {
            if (!started || cancelled) return;

            elapsedTime += time.DeltaTime;
            if (elapsedTime >= duration)
            {
                completed = true;
                onCompleted?.Invoke(this);
                Stop();
            }
        }

        public void Cancel()
        {
            if (completed) return;
            
            cancelled = true;
            completed = true;
            onCancelled?.Invoke(this);
            Stop();
        }
    }

    /// <summary>
    /// Mock time for testing
    /// </summary>
    /// <summary>
    /// Mock time for testing
    /// </summary>
    public class MockTime : ITime
    {
        private float deltaTime;
        private GameEventHandler<ITime> onTick;

        public MockTime(float dt = 0.016f)
        {
            deltaTime = dt;
        }

        public event GameEventHandler<ITime> OnTick
        {
            add { onTick += value; }
            remove { onTick -= value; }
        }

        public float DeltaTime => deltaTime;
        public float CurrentTime { get; set; }
    }
}
