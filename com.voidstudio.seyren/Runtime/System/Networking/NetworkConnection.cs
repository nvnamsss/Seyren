using System;
using System.Threading;
using System.Threading.Tasks;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Event handler for connection state changes.
    /// </summary>
    public delegate void ConnectionStateChangedHandler(ConnectionState oldState, ConnectionState newState);

    /// <summary>
    /// Event handler for connection errors.
    /// </summary>
    public delegate void ConnectionErrorHandler(string errorMessage, Exception innerException = null);

    /// <summary>
    /// Manages connection state machine lifecycle with exponential backoff retry,
    /// heartbeat monitoring, and graceful shutdown.
    /// </summary>
    public class NetworkConnection
    {
        private readonly INetworkTransport _transport;
        private ConnectionState _currentState;
        private int _retryCount;
        private float _retryDelaySeconds;
        
        // Exponential backoff configuration: 1s → 2s → 4s → 8s max
        private readonly float _initialRetryDelaySeconds = 1f;
        private readonly float _maxRetryDelaySeconds = 8f;
        private readonly int _maxRetryAttempts = 5; // 5 retries before failure
        
        // Heartbeat configuration: ping every 5s, timeout after 10s
        private readonly float _heartbeatIntervalSeconds = 5f;
        private readonly float _heartbeatTimeoutSeconds = 10f;
        private float _timeSinceLastHeartbeatAck = 0f;
        private float _timeSinceLastHeartbeatSent = 0f;
        private bool _heartbeatPending = false;
        
        // Timers and lifecycle
        private CancellationTokenSource _stateMachineCts;
        private Task _stateMachineTask;
        
        /// <summary>
        /// Current connection state.
        /// </summary>
        public ConnectionState State => _currentState;

        /// <summary>
        /// True when in Connected state and ready for send/receive.
        /// </summary>
        public bool IsConnected => _currentState == ConnectionState.Connected;

        /// <summary>
        /// Fired when connection state changes.
        /// </summary>
        public event ConnectionStateChangedHandler OnStateChanged;

        /// <summary>
        /// Fired when a connection error occurs (will attempt reconnect or fail).
        /// </summary>
        public event ConnectionErrorHandler OnError;

        /// <summary>
        /// Create a new network connection manager.
        /// </summary>
        public NetworkConnection(INetworkTransport transport)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _currentState = ConnectionState.Disconnected;
            _retryCount = 0;
            _retryDelaySeconds = _initialRetryDelaySeconds;
        }

        /// <summary>
        /// Initiate connection to remote server. Starts state machine loop.
        /// </summary>
        public async Task<bool> Connect(string address, int port)
        {
            if (_currentState != ConnectionState.Disconnected && _currentState != ConnectionState.Failed)
            {
                OnError?.Invoke($"Cannot connect from state {_currentState}; must be Disconnected or Failed");
                return false;
            }

            // Transition to Connecting
            TransitionTo(ConnectionState.Connecting);
            _retryCount = 0;
            _retryDelaySeconds = _initialRetryDelaySeconds;

            // Start background state machine loop
            _stateMachineCts = new CancellationTokenSource();
            _stateMachineTask = RunStateMachineLoop(address, port, _stateMachineCts.Token);

            return true;
        }

        /// <summary>
        /// Gracefully disconnect. Flushes pending messages before closing connection.
        /// </summary>
        public async Task Disconnect()
        {
            if (_currentState == ConnectionState.Disconnected)
            {
                return;
            }

            if (_currentState != ConnectionState.Disconnecting)
            {
                TransitionTo(ConnectionState.Disconnecting);
            }

            // Cancel state machine loop
            _stateMachineCts?.Cancel();
            if (_stateMachineTask != null)
            {
                try
                {
                    await _stateMachineTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Expected when cancelling
                }
            }

            // Close transport
            await _transport.Disconnect().ConfigureAwait(false);
            
            TransitionTo(ConnectionState.Disconnected);
            _retryCount = 0;
            _timeSinceLastHeartbeatAck = 0f;
            _timeSinceLastHeartbeatSent = 0f;
            _heartbeatPending = false;
        }

        /// <summary>
        /// Get current retry delay in seconds.
        /// </summary>
        public float GetRetryDelaySeconds() => _retryDelaySeconds;

        /// <summary>
        /// Get number of retry attempts made.
        /// </summary>
        public int GetRetryCount() => _retryCount;

        /// <summary>
        /// Get time since last heartbeat ACK in seconds (for monitoring health).
        /// </summary>
        public float GetTimeSinceLastHeartbeatAck() => _timeSinceLastHeartbeatAck;

        /// <summary>
        /// Acknowledge heartbeat received from server (resets timeout counter).
        /// </summary>
        public void AcknowledgeHeartbeat()
        {
            _timeSinceLastHeartbeatAck = 0f;
            _heartbeatPending = false;
        }

        /// <summary>
        /// Update called each frame to advance timers and state machine logic.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (_currentState == ConnectionState.Connected)
            {
                _timeSinceLastHeartbeatAck += deltaTime;
                _timeSinceLastHeartbeatSent += deltaTime;

                // Check heartbeat timeout (no ACK for 10 seconds)
                if (_timeSinceLastHeartbeatAck >= _heartbeatTimeoutSeconds)
                {
                    OnError?.Invoke($"Heartbeat timeout after {_heartbeatTimeoutSeconds}s");
                    TransitionTo(ConnectionState.Reconnecting);
                    _retryCount = 0;
                    _retryDelaySeconds = _initialRetryDelaySeconds;
                }

                // Send heartbeat if interval elapsed
                if (_timeSinceLastHeartbeatSent >= _heartbeatIntervalSeconds && !_heartbeatPending)
                {
                    _timeSinceLastHeartbeatSent = 0f;
                    _heartbeatPending = true;
                    // Heartbeat sending is handled by higher-level code (SendHeartbeat method)
                }
            }
        }

        /// <summary>
        /// Check if heartbeat should be sent (interval elapsed and not pending).
        /// </summary>
        public bool ShouldSendHeartbeat() => _currentState == ConnectionState.Connected && _heartbeatPending;

        /// <summary>
        /// Mark heartbeat as sent (called by higher-level code after sending heartbeat message).
        /// </summary>
        public void MarkHeartbeatSent()
        {
            _heartbeatPending = true;
        }

        /// <summary>
        /// Background state machine loop handling connection lifecycle.
        /// </summary>
        private async Task RunStateMachineLoop(string address, int port, CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    switch (_currentState)
                    {
                        case ConnectionState.Connecting:
                            await HandleConnectingState(address, port, cancellationToken);
                            break;

                        case ConnectionState.Reconnecting:
                            await HandleReconnectingState(address, port, cancellationToken);
                            break;

                        case ConnectionState.Connected:
                            // Connected state is handled by Update() method and heartbeat logic
                            await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
                            break;

                        case ConnectionState.Disconnecting:
                            // Wait for pending messages to flush
                            await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                            TransitionTo(ConnectionState.Disconnected);
                            break;

                        case ConnectionState.Failed:
                        case ConnectionState.Disconnected:
                            // Idle state, wait for external command
                            await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
                            break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when cancelling
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"State machine error: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Handle Connecting state: attempt initial connection.
        /// </summary>
        private async Task HandleConnectingState(string address, int port, CancellationToken cancellationToken)
        {
            try
            {
                bool connected = await _transport.Connect(address, port).ConfigureAwait(false);
                
                if (connected)
                {
                    _retryCount = 0;
                    _timeSinceLastHeartbeatAck = 0f;
                    _timeSinceLastHeartbeatSent = 0f;
                    TransitionTo(ConnectionState.Connected);
                }
                else
                {
                    OnError?.Invoke("Failed to connect to server");
                    TransitionTo(ConnectionState.Failed);
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Connection attempt failed: {ex.Message}", ex);
                TransitionTo(ConnectionState.Failed);
            }

            await Task.Delay(100, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Handle Reconnecting state: apply exponential backoff and retry.
        /// </summary>
        private async Task HandleReconnectingState(string address, int port, CancellationToken cancellationToken)
        {
            if (_retryCount >= _maxRetryAttempts)
            {
                OnError?.Invoke($"Max retries ({_maxRetryAttempts}) exceeded; connection failed");
                TransitionTo(ConnectionState.Failed);
                return;
            }

            // Wait for exponential backoff period
            int delayMillis = (int)(_retryDelaySeconds * 1000);
            OnError?.Invoke($"Reconnecting in {_retryDelaySeconds}s (attempt {_retryCount + 1}/{_maxRetryAttempts})");
            
            try
            {
                await Task.Delay(delayMillis, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            // Attempt reconnect
            try
            {
                bool connected = await _transport.Connect(address, port).ConfigureAwait(false);
                
                if (connected)
                {
                    _retryCount = 0;
                    _retryDelaySeconds = _initialRetryDelaySeconds;
                    _timeSinceLastHeartbeatAck = 0f;
                    _timeSinceLastHeartbeatSent = 0f;
                    TransitionTo(ConnectionState.Connected);
                }
                else
                {
                    _retryCount++;
                    _retryDelaySeconds = Math.Min(_retryDelaySeconds * 2f, _maxRetryDelaySeconds);
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Reconnection attempt failed: {ex.Message}", ex);
                _retryCount++;
                _retryDelaySeconds = Math.Min(_retryDelaySeconds * 2f, _maxRetryDelaySeconds);
            }
        }

        /// <summary>
        /// Transition to a new state and fire OnStateChanged event.
        /// </summary>
        private void TransitionTo(ConnectionState newState)
        {
            if (_currentState != newState)
            {
                ConnectionState oldState = _currentState;
                _currentState = newState;
                OnStateChanged?.Invoke(oldState, newState);
            }
        }
    }
}
