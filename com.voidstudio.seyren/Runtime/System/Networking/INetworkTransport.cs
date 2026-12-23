using System;
using System.Net;
using System.Threading.Tasks;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Low-level network transport interface for UDP communication.
    /// Handles socket-level operations: connect, send, receive, disconnect, latency measurement.
    /// </summary>
    public interface INetworkTransport
    {
        /// <summary>
        /// Establish connection to remote UDP endpoint.
        /// </summary>
        /// <param name="address">Server IP address or hostname</param>
        /// <param name="port">Server port</param>
        /// <returns>True if connection initiated successfully</returns>
        Task<bool> Connect(string address, int port);

        /// <summary>
        /// Send raw bytes to the connected endpoint.
        /// </summary>
        /// <param name="data">Byte array to send</param>
        /// <param name="address">Destination UDP address (optional; if null, sends to connected endpoint)</param>
        /// <returns>Number of bytes sent</returns>
        Task<int> Send(byte[] data, IPEndPoint address = null);

        /// <summary>
        /// Receive raw bytes from the socket (non-blocking).
        /// </summary>
        /// <param name="buffer">Buffer to store received data</param>
        /// <param name="remoteEndPoint">Out parameter containing sender's address</param>
        /// <returns>Number of bytes received; 0 if no data available</returns>
        int Receive(byte[] buffer, out IPEndPoint remoteEndPoint);

        /// <summary>
        /// Close the connection and release resources.
        /// </summary>
        Task Disconnect();

        /// <summary>
        /// Get current round-trip latency in milliseconds.
        /// Calculated from ping/pong measurements.
        /// </summary>
        /// <returns>Latency in milliseconds</returns>
        float GetLatency();

        /// <summary>
        /// Check if transport is currently connected.
        /// </summary>
        bool IsConnected { get; }
    }
}
