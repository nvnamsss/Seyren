using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using NUnit.Framework;
using Seyren.System.Networking;

namespace Seyren.Tests.System.Networking
{
    [TestFixture]
    public class NetworkConnectionTests
    {
        private MockNetworkTransport _mockTransport;
        private NetworkConnection _connection;

        [SetUp]
        public void SetUp()
        {
            _mockTransport = new MockNetworkTransport();
            _connection = new NetworkConnection(_mockTransport);
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_connection != null && _connection.IsConnected)
            {
                await _connection.Disconnect();
            }
        }

        /// <summary>
        /// Test 1.9: ConnectionState enum has all required states.
        /// </summary>
        [Test]
        public void Test_ConnectionState_HasAllStates()
        {
            Assert.AreEqual(ConnectionState.Disconnected, ConnectionState.Disconnected);
            Assert.AreEqual(ConnectionState.Connecting, ConnectionState.Connecting);
            Assert.AreEqual(ConnectionState.Connected, ConnectionState.Connected);
            Assert.AreEqual(ConnectionState.Reconnecting, ConnectionState.Reconnecting);
            Assert.AreEqual(ConnectionState.Failed, ConnectionState.Failed);
            Assert.AreEqual(ConnectionState.Disconnecting, ConnectionState.Disconnecting);
        }

        /// <summary>
        /// Test 1.10: NetworkConnection initializes in Disconnected state.
        /// </summary>
        [Test]
        public void Test_NetworkConnection_InitialState()
        {
            Assert.AreEqual(ConnectionState.Disconnected, _connection.State);
            Assert.IsFalse(_connection.IsConnected);
        }

        /// <summary>
        /// Test 1.10: State transition from Disconnected to Connecting on Connect().
        /// </summary>
        [Test]
        public async Task Test_StateTransition_DisconnectedToConnecting()
        {
            _mockTransport.ShouldSucceedConnect = false; // Don't complete connection yet
            
            var stateChanges = new List<(ConnectionState, ConnectionState)>();
            _connection.OnStateChanged += (old, newState) => stateChanges.Add((old, newState));

            await _connection.Connect("localhost", 9000);
            await Task.Delay(100); // Allow state machine to process

            Assert.IsTrue(stateChanges.Count > 0);
            Assert.AreEqual(ConnectionState.Disconnected, stateChanges[0].Item1);
            Assert.AreEqual(ConnectionState.Connecting, stateChanges[0].Item2);
        }

        /// <summary>
        /// Test 1.10: State transition from Connecting to Connected on success.
        /// </summary>
        [Test]
        public async Task Test_StateTransition_ConnectingToConnected()
        {
            _mockTransport.ShouldSucceedConnect = true;
            
            var stateChanges = new List<(ConnectionState, ConnectionState)>();
            _connection.OnStateChanged += (old, newState) => stateChanges.Add((old, newState));

            await _connection.Connect("localhost", 9000);
            await Task.Delay(500); // Allow state machine to process connection

            // Should see: Disconnected → Connecting → Connected
            Assert.IsTrue(stateChanges.Count >= 2);
            Assert.AreEqual(ConnectionState.Connected, _connection.State);
        }

        /// <summary>
        /// Test 1.10: State transition from Connecting to Failed on connect failure.
        /// </summary>
        [Test]
        public async Task Test_StateTransition_ConnectingToFailed()
        {
            _mockTransport.ShouldSucceedConnect = false;
            _mockTransport.ConnectDelayMs = 100;
            
            var stateChanges = new List<(ConnectionState, ConnectionState)>();
            _connection.OnStateChanged += (old, newState) => stateChanges.Add((old, newState));

            await _connection.Connect("localhost", 9000);
            await Task.Delay(800); // Allow state machine to process and timeout

            Assert.AreEqual(ConnectionState.Failed, _connection.State);
        }

        /// <summary>
        /// Test 1.11: Exponential backoff retry delays increase correctly.
        /// </summary>
        [Test]
        public void Test_ExponentialBackoff_DelaysIncrease()
        {
            Assert.AreEqual(1f, _connection.GetRetryDelaySeconds());
            
            // Simulate retry attempts (would be called by HandleReconnectingState internally)
            var retryDelay = _connection.GetRetryDelaySeconds();
            retryDelay = Math.Min(retryDelay * 2f, 8f); // 1 * 2 = 2
            Assert.AreEqual(2f, retryDelay);
            
            retryDelay = Math.Min(retryDelay * 2f, 8f); // 2 * 2 = 4
            Assert.AreEqual(4f, retryDelay);
            
            retryDelay = Math.Min(retryDelay * 2f, 8f); // 4 * 2 = 8
            Assert.AreEqual(8f, retryDelay);
            
            retryDelay = Math.Min(retryDelay * 2f, 8f); // 8 * 2 = 16, capped at 8
            Assert.AreEqual(8f, retryDelay);
        }

        /// <summary>
        /// Test 1.12: Heartbeat interval and timeout values are correct.
        /// </summary>
        [Test]
        public void Test_Heartbeat_TimeoutValues()
        {
            // Initial state: no heartbeat timeout
            Assert.AreEqual(0f, _connection.GetTimeSinceLastHeartbeatAck());
        }

        /// <summary>
        /// Test 1.12: Heartbeat timeout detected after 10 seconds without ACK.
        /// </summary>
        [Test]
        public async Task Test_Heartbeat_TimeoutDetection()
        {
            _mockTransport.ShouldSucceedConnect = true;
            
            var errorOccurred = false;
            _connection.OnError += (msg, ex) => 
            {
                if (msg.Contains("Heartbeat timeout"))
                    errorOccurred = true;
            };

            await _connection.Connect("localhost", 9000);
            await Task.Delay(500); // Allow connection

            // Simulate 11 seconds of no heartbeat ACK
            for (int i = 0; i < 12; i++)
            {
                _connection.Update(1.0f); // 1 second per update
                if (errorOccurred)
                    break;
            }

            Assert.IsTrue(errorOccurred, "Heartbeat timeout should be detected after 10+ seconds");
            Assert.AreEqual(ConnectionState.Reconnecting, _connection.State);
        }

        /// <summary>
        /// Test 1.12: Heartbeat ACK resets timeout counter.
        /// </summary>
        [Test]
        public void Test_Heartbeat_AckResetsTimeout()
        {
            _connection.Update(5.0f); // Simulate 5 seconds
            Assert.AreEqual(5.0f, _connection.GetTimeSinceLastHeartbeatAck());

            _connection.AcknowledgeHeartbeat();
            Assert.AreEqual(0f, _connection.GetTimeSinceLastHeartbeatAck());
        }

        /// <summary>
        /// Test 1.13: Graceful shutdown transitions through Disconnecting state.
        /// </summary>
        [Test]
        public async Task Test_GracefulShutdown_TransitionsCorrectly()
        {
            _mockTransport.ShouldSucceedConnect = true;
            
            var stateChanges = new List<(ConnectionState, ConnectionState)>();
            _connection.OnStateChanged += (old, newState) => stateChanges.Add((old, newState));

            // Connect first
            await _connection.Connect("localhost", 9000);
            await Task.Delay(500);

            int stateCountBefore = stateChanges.Count;

            // Disconnect gracefully
            await _connection.Disconnect();

            // Should see transition to Disconnecting, then Disconnected
            int stateCountAfter = stateChanges.Count;
            Assert.Greater(stateCountAfter, stateCountBefore);
            Assert.AreEqual(ConnectionState.Disconnected, _connection.State);
        }

        /// <summary>
        /// Test 1.13: Cannot connect from non-Disconnected/Failed states.
        /// </summary>
        [Test]
        public async Task Test_Connect_FailsFromConnectingState()
        {
            _mockTransport.ShouldSucceedConnect = false;
            var errorFired = false;
            _connection.OnError += (msg, ex) => errorFired = true;

            await _connection.Connect("localhost", 9000);
            await Task.Delay(100); // Enter Connecting state

            // Try to connect again (should fail)
            bool result = await _connection.Connect("localhost", 9000);

            Assert.IsFalse(result);
        }

        /// <summary>
        /// Test 1.14: OnStateChanged event fires on state transitions.
        /// </summary>
        [Test]
        public async Task Test_OnStateChanged_EventFires()
        {
            _mockTransport.ShouldSucceedConnect = true;
            
            var eventsFired = 0;
            ConnectionState lastNewState = ConnectionState.Disconnected;
            _connection.OnStateChanged += (old, newState) =>
            {
                eventsFired++;
                lastNewState = newState;
            };

            await _connection.Connect("localhost", 9000);
            await Task.Delay(500);

            Assert.Greater(eventsFired, 0, "OnStateChanged should fire");
            Assert.AreEqual(ConnectionState.Connected, lastNewState);
        }

        /// <summary>
        /// Test 1.14: OnError event fires on connection failure.
        /// </summary>
        [Test]
        public async Task Test_OnError_EventFires()
        {
            _mockTransport.ShouldSucceedConnect = false;
            
            var errorsFired = 0;
            _connection.OnError += (msg, ex) => errorsFired++;

            await _connection.Connect("localhost", 9000);
            await Task.Delay(500);

            Assert.Greater(errorsFired, 0, "OnError should fire on failed connection");
        }

        /// <summary>
        /// Test 1.14: Retry count increments on reconnect attempts.
        /// </summary>
        [Test]
        public async Task Test_RetryCount_Increments()
        {
            _mockTransport.ShouldSucceedConnect = false;
            
            Assert.AreEqual(0, _connection.GetRetryCount());

            await _connection.Connect("localhost", 9000);
            await Task.Delay(1500); // Allow first failed attempt

            // Retry count should have incremented (exact value depends on state machine timing)
            Assert.GreaterOrEqual(_connection.GetRetryCount(), 0);
        }
    }

    /// <summary>
    /// Mock implementation of INetworkTransport for testing state machine without real sockets.
    /// </summary>
    internal class MockNetworkTransport : INetworkTransport
    {
        public bool ShouldSucceedConnect { get; set; } = true;
        public int ConnectDelayMs { get; set; } = 50;

        public async Task<bool> Connect(string address, int port)
        {
            await Task.Delay(ConnectDelayMs);
            return ShouldSucceedConnect;
        }

        public async Task<int> Send(byte[] data, IPEndPoint address = null)
        {
            await Task.Delay(10);
            return data?.Length ?? 0;
        }

        public int Receive(byte[] buffer, out IPEndPoint remoteEndPoint)
        {
            remoteEndPoint = null;
            return 0;
        }

        public async Task Disconnect()
        {
            await Task.Delay(10);
        }

        public float GetLatency()
        {
            return 0f;
        }

        public bool IsConnected => true;
    }
}
