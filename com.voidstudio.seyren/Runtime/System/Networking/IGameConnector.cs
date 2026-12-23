using System;
using System.Collections.Generic;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Unified interface for game client-server communication.
    /// Abstracts transport layer (TCP/UDP) and message serialization.
    /// </summary>
    public interface IGameConnector
    {
        /// <summary>
        /// Connect to the game server.
        /// </summary>
        IEnumerator<object> Connect(string address, int port);

        /// <summary>
        /// Disconnect from the game server gracefully.
        /// </summary>
        IEnumerator<object> Disconnect();

        /// <summary>
        /// Check if currently connected to the server.
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Get the current connection latency in milliseconds.
        /// </summary>
        float LatencyMs { get; }

        /// <summary>
        /// Send a network message to the server.
        /// </summary>
        void SendMessage(NetworkMessage message);

        /// <summary>
        /// Fired when a network message is received from the server.
        /// </summary>
        event Action<NetworkMessage> OnMessageReceived;

        /// <summary>
        /// Fired when a connection error occurs.
        /// </summary>
        event Action<string, Exception> OnError;

        /// <summary>
        /// Fired when connection state changes (Connect/Disconnect/Reconnect/Failed).
        /// </summary>
        event Action<ConnectionState> OnStateChanged;

        /// <summary>
        /// Update the connector (tick network loop).
        /// Call once per frame from the main game loop.
        /// </summary>
        void Tick(float deltaSeconds);
    }
}
