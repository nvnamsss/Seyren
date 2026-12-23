using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Online connector implementation using UDP transport.
    /// Wraps INetworkTransport and provides message-level abstraction for game communication.
    /// Simplified synchronous wrapper (async operations handled via Tick updates).
    /// </summary>
    public class OnlineConnector : IGameConnector
    {
        private readonly INetworkTransport _transport;
        private readonly NetworkSerializer _serializer;
        private NetworkConnection _connection;
        private bool _isConnected;
        private float _latencyMs;
        private float _lastHeartbeatTime;
        private const float HeartbeatInterval = 5f;

        /// <summary>
        /// Fired when a message is received from the server.
        /// </summary>
        public event Action<NetworkMessage> OnMessageReceived;

        /// <summary>
        /// Fired when an error occurs.
        /// </summary>
        public event Action<string, Exception> OnError;

        /// <summary>
        /// Fired when connection state changes.
        /// </summary>
        public event Action<ConnectionState> OnStateChanged;

        public bool IsConnected => _isConnected;
        public float LatencyMs => _latencyMs;

        public OnlineConnector(INetworkTransport transport)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _serializer = new NetworkSerializer();
            _connection = null;
            _isConnected = false;
            _latencyMs = 0f;
            _lastHeartbeatTime = 0f;
        }

        /// <summary>
        /// Establish a connection to the game server (async coroutine support).
        /// </summary>
        public IEnumerator<object> Connect(string address, int port)
        {
            if (_isConnected)
            {
                OnError?.Invoke("Already connected", new InvalidOperationException("Cannot connect while already connected"));
                yield break;
            }

            Exception connectException = null;
            
            try
            {
                _connection = new NetworkConnection(_transport);
                _connection.OnStateChanged += HandleConnectionStateChanged;
                _connection.OnError += HandleConnectionError;

                // Note: Connect returns a Task. For coroutine support, start it and wait via Tick updates.
                var connectTask = _connection.Connect(address, port);
            }
            catch (Exception ex)
            {
                connectException = ex;
            }

            if (connectException != null)
            {
                _isConnected = false;
                OnError?.Invoke("Connection failed", connectException);
                OnStateChanged?.Invoke(ConnectionState.Failed);
                yield break;
            }

            // Wait a few frames for connection to establish (simplified approach)
            int waitFrames = 0;
            while (!_connection.IsConnected && waitFrames < 100)
            {
                waitFrames++;
                yield return null;
            }

            if (_connection.IsConnected)
            {
                _isConnected = true;
                _lastHeartbeatTime = 0f;
                OnStateChanged?.Invoke(ConnectionState.Connected);
            }
            else
            {
                _isConnected = false;
                OnError?.Invoke("Connection timeout", new TimeoutException("Failed to connect within timeout"));
                OnStateChanged?.Invoke(ConnectionState.Failed);
            }
        }

        /// <summary>
        /// Disconnect gracefully from the server (async coroutine support).
        /// </summary>
        public IEnumerator<object> Disconnect()
        {
            if (!_isConnected)
                yield break;

            Exception disconnectException = null;
            
            try
            {
                // Send disconnect message
                var disconnectMsg = NetworkMessageFactory.CreateDisconnect("User initiated");
                SendMessage(disconnectMsg);

                // Close connection (returns Task)
                if (_connection != null)
                {
                    var disconnectTask = _connection.Disconnect();
                }
            }
            catch (Exception ex)
            {
                disconnectException = ex;
            }

            if (disconnectException != null)
            {
                OnError?.Invoke("Disconnect error", disconnectException);
            }

            // Wait for disconnect to complete
            int waitFrames = 0;
            while (_connection != null && !_connection.State.Equals(ConnectionState.Disconnected) && waitFrames < 50)
            {
                waitFrames++;
                yield return null;
            }

            _isConnected = false;
            OnStateChanged?.Invoke(ConnectionState.Disconnected);
        }

        /// <summary>
        /// Send a message to the server.
        /// </summary>
        public void SendMessage(NetworkMessage message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            if (!_isConnected || _transport == null)
            {
                Console.WriteLine($"[SendMessage] ERROR: Cannot send - IsConnected={_isConnected}, Transport={_transport != null}");
                OnError?.Invoke("Not connected", new InvalidOperationException("Cannot send message while disconnected"));
                return;
            }

            try
            {
                Console.WriteLine($"[SendMessage] Serializing message type: {message.Type}");
                byte[] serializedData = _serializer.Serialize(message);
                Console.WriteLine($"[SendMessage] Serialized to {serializedData.Length} bytes");

                // Optionally compress if large enough
                if (serializedData.Length > 4096)
                {
                    serializedData = _serializer.Compress(serializedData);
                    Console.WriteLine($"[SendMessage] Compressed to {serializedData.Length} bytes");
                }

                // Send via transport - fire and forget the async task
                // The transport's Send method enqueues immediately, so we don't need to await
                Console.WriteLine($"[SendMessage] Calling transport.Send() with {serializedData.Length} bytes");
                var sendTask = _transport.Send(serializedData, null);
                Console.WriteLine($"[SendMessage] transport.Send() returned");
                
                // Optionally log errors if send fails
                sendTask.ContinueWith(task =>
                {
                    if (task.IsFaulted)
                    {
                        Console.WriteLine($"[SendMessage] Send task faulted: {task.Exception}");
                        OnError?.Invoke("Send task failed", task.Exception);
                    }
                }, TaskScheduler.Default);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SendMessage] Exception: {ex.Message}\n{ex.StackTrace}");
                OnError?.Invoke("Send failed", ex);
            }
        }

        /// <summary>
        /// Update the connector (tick network loop).
        /// Call once per frame.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (!_isConnected)
                return;

            try
            {
                // Update connection heartbeat logic
                if (_connection != null)
                {
                    _connection.Update(deltaSeconds);
                    
                    // Check if heartbeat should be sent
                    if (_connection.ShouldSendHeartbeat())
                    {
                        Console.WriteLine("[Connector] Sending heartbeat...");
                        var hbMsg = NetworkMessageFactory.CreateHeartbeat();
                        Console.WriteLine($"[Connector] Heartbeat created: Type={hbMsg.Type}, ID={hbMsg.MessageID}");
                        SendMessage(hbMsg);
                        _connection.MarkHeartbeatSent();
                        Console.WriteLine("[Connector] Heartbeat sent and marked");
                    }
                }

                // Receive messages
                byte[] buffer = new byte[65536];
                IPEndPoint remoteEndpoint;
                int bytesReceived = _transport.Receive(buffer, out remoteEndpoint);
                while (bytesReceived > 0)
                {
                    byte[] receivedData = new byte[bytesReceived];
                    Array.Copy(buffer, receivedData, bytesReceived);
                    
                    if (receivedData == null || receivedData.Length == 0)
                    {
                        bytesReceived = _transport.Receive(buffer, out remoteEndpoint);
                        continue;
                    }

                    try
                    {
                        // Try to decompress if gzip
                        try
                        {
                            var decompressed = _serializer.Decompress(receivedData);
                            if (decompressed != receivedData && decompressed.Length > 0)
                            {
                                receivedData = decompressed;
                            }
                        }
                        catch
                        {
                            // Not compressed, continue with original data
                        }

                        NetworkMessage message = _serializer.Deserialize(receivedData);
                        
                        // Handle heartbeat acknowledgment
                        if (message.Type == NetworkMessageType.HeartbeatAck)
                        {
                            _connection?.AcknowledgeHeartbeat();
                        }
                        
                        OnMessageReceived?.Invoke(message);
                    }
                    catch (Exception ex)
                    {
                        OnError?.Invoke("Message deserialization failed", ex);
                    }
                    
                    // Get next message
                    bytesReceived = _transport.Receive(buffer, out remoteEndpoint);
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke("Tick error", ex);
            }
        }

        private void HandleConnectionStateChanged(ConnectionState oldState, ConnectionState newState)
        {
            OnStateChanged?.Invoke(newState);
            
            if (newState == ConnectionState.Connected)
            {
                _isConnected = true;
            }
            else if (newState == ConnectionState.Failed || newState == ConnectionState.Disconnected)
            {
                _isConnected = false;
            }
        }

        private void HandleConnectionError(string errorMessage, Exception innerException)
        {
            OnError?.Invoke(errorMessage, innerException);
        }
    }
}
