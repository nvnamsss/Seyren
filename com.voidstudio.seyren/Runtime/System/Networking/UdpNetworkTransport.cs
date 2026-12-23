using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Seyren.System.Common;

namespace Seyren.System.Networking
{
    /// <summary>
    /// UDP implementation of INetworkTransport.
    /// Handles non-blocking UDP socket communication with thread-safe send queue.
    /// </summary>
    public class UdpNetworkTransport : INetworkTransport
    {
        public static ISeyrenLogger DefaultLogger { get; set; }

        private UdpClient _udpClient;
        private IPEndPoint _remoteEndPoint;
        private bool _isConnected;
        
        // Send queue for thread-safe message buffering
        private readonly ConcurrentQueue<byte[]> _sendQueue = new();
        private CancellationTokenSource _sendLoopCts;
        private Task _sendLoopTask;
        
        // Receive loop
        private CancellationTokenSource _receiveLoopCts;
        private Task _receiveLoopTask;
        
        // Buffer management
        private readonly int _receiveBufferSize = 8192; // 8KB
        private readonly int _sendBufferSize = 4096;    // 4KB
        
        
        private float _currentLatency = 0f;
        
        public bool IsConnected => _isConnected;

        public UdpNetworkTransport(int receiveBufferSize = 8192, int sendBufferSize = 4096)
        {
            _receiveBufferSize = receiveBufferSize;
            _sendBufferSize = sendBufferSize;
        }

        /// <summary>
        /// Connect to remote UDP endpoint and start send/receive loops.
        /// </summary>
        public async Task<bool> Connect(string address, int port)
        {
            try
            {
                // Resolve address
                var addresses = await Dns.GetHostAddressesAsync(address);
                if (addresses.Length == 0)
                {
                    DefaultLogger?.Log($"[UDP] Failed to resolve address: {address}");
                    return false;
                }

                _remoteEndPoint = new IPEndPoint(addresses[0], port);
                
                // Create UdpClient with the correct address family (IPv4 or IPv6)
                _udpClient = new UdpClient(_remoteEndPoint.AddressFamily);
                _udpClient.Client.ReceiveBufferSize = _receiveBufferSize;
                _udpClient.Client.SendBufferSize = _sendBufferSize;

                // Set non-blocking mode
                _udpClient.Client.Blocking = false;

                // Bind to any local address with matching address family
                IPAddress bindAddress = _remoteEndPoint.AddressFamily == AddressFamily.InterNetwork 
                    ? IPAddress.Any 
                    : IPAddress.IPv6Any;
                _udpClient.Client.Bind(new IPEndPoint(bindAddress, 0));

                _isConnected = true;

                // Start send and receive loops
                _sendLoopCts = new CancellationTokenSource();
                _receiveLoopCts = new CancellationTokenSource();

                _sendLoopTask = SendLoop(_sendLoopCts.Token);
                _receiveLoopTask = ReceiveLoop(_receiveLoopCts.Token);

                DefaultLogger?.Log($"[UDP] Connected to {_remoteEndPoint}");
                DefaultLogger?.Log($"[UDP] SendLoop and ReceiveLoop tasks created. UdpClient={_udpClient != null}");
                return true;
            }
            catch (Exception ex)
            {
                DefaultLogger?.Error($"[UDP] Connection failed: {ex.Message}");
                _isConnected = false;
                return false;
            }
        }

        /// <summary>
        /// Queue message for sending (thread-safe).
        /// </summary>
        public async Task<int> Send(byte[] data, IPEndPoint address = null)
        {
            if (!_isConnected)
            {
                DefaultLogger?.Warn("[UDP] Cannot send: not connected");
                return 0;
            }

            if (data == null || data.Length == 0)
            {
                return 0;
            }

            // Enqueue for send loop
            _sendQueue.Enqueue(data);
                DefaultLogger?.Log($"[UDP] Queued message: {data.Length} bytes. Queue size: {_sendQueue.Count}");
            return data.Length;
        }

        /// <summary>
        /// Receive from socket (non-blocking).
        /// Returns 0 if no data available.
        /// </summary>
        public int Receive(byte[] buffer, out IPEndPoint remoteEndPoint)
        {
            remoteEndPoint = null;

            if (!_isConnected || _udpClient == null)
            {
                return 0;
            }

            try
            {
                // Non-blocking receive
                if (_udpClient.Available > 0)
                {
                    remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = _udpClient.Receive(ref remoteEndPoint);
                    Array.Copy(data, buffer, Math.Min(data.Length, buffer.Length));
                    return data.Length;
                }
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock)
            {
                // No data available (expected in non-blocking mode)
            }
            catch (Exception ex)
            {
                DefaultLogger?.Error($"[UDP] Receive error: {ex.Message}");
            }

            return 0;
        }

        /// <summary>
        /// Disconnect and cleanup resources.
        /// </summary>
        public async Task Disconnect()
        {
            _isConnected = false;

            // Stop send and receive loops
            _sendLoopCts?.Cancel();
            _receiveLoopCts?.Cancel();

            try
            {
                if (_sendLoopTask != null)
                    await _sendLoopTask;
                if (_receiveLoopTask != null)
                    await _receiveLoopTask;
            }
            catch (OperationCanceledException)
            {
                // Expected when cancelling
            }

            _udpClient?.Dispose();
            _sendLoopCts?.Dispose();
            _receiveLoopCts?.Dispose();

            DefaultLogger?.Log("[UDP] Disconnected");
        }

        /// <summary>
        /// Get current round-trip latency in milliseconds.
        /// </summary>
        public float GetLatency()
        {
            return _currentLatency;
        }

        /// <summary>
        /// Background task: send messages from queue to server.
        /// </summary>
        private async Task SendLoop(CancellationToken cancellationToken)
        {
            int sentCount = 0;
            int loopCount = 0;
            DefaultLogger?.Log("[UDP] SendLoop STARTED");
            
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    loopCount++;
                    if (loopCount % 1000 == 0)
                    {
                        DefaultLogger?.Log($"[UDP] SendLoop tick: {loopCount}, Queue size: {_sendQueue.Count}, Sent so far: {sentCount}");
                    }
                    
                    if (_sendQueue.TryDequeue(out byte[] data))
                    {
                        DefaultLogger?.Log($"[UDP] SendLoop: Dequeued {data.Length} bytes. UdpClient={_udpClient != null}, RemoteEndPoint={_remoteEndPoint != null}");
                        
                        if (_udpClient != null && _remoteEndPoint != null)
                        {
                            DefaultLogger?.Log($"[UDP] SendLoop: About to send {data.Length} bytes to {_remoteEndPoint}");
                            await _udpClient.SendAsync(data, data.Length, _remoteEndPoint);
                            sentCount++;
                            DefaultLogger?.Log($"[UDP] SendLoop: Sent packet #{sentCount} ({data.Length} bytes) to {_remoteEndPoint}");
                        }
                        else
                        {
                            DefaultLogger?.Error($"[UDP] SendLoop ERROR: Cannot send - UdpClient={_udpClient != null}, RemoteEndPoint={_remoteEndPoint != null}");
                        }
                    }
                    else
                    {
                        // No data, yield to prevent spinning
                        await Task.Delay(1, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    DefaultLogger?.Error($"[UDP] SendLoop error: {ex.Message}\n{ex.StackTrace}");
                    await Task.Delay(10, cancellationToken);
                }
            }
            DefaultLogger?.Log($"[UDP] SendLoop exiting. Total sent: {sentCount}, Total loops: {loopCount}");
        }

        /// <summary>
        /// Background task: receive messages from socket.
        /// (This is a placeholder; actual receive handling should be in connector layer)
        /// </summary>
        private async Task ReceiveLoop(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Receive is handled by the connector layer via Receive() method
                    // This loop just prevents the task from exiting
                    await Task.Delay(100, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    DefaultLogger?.Error($"[UDP] ReceiveLoop error: {ex.Message}");
                    await Task.Delay(10, cancellationToken);
                }
            }
        }

        /// <summary>
        /// Update latency measurement (called by higher layers with ping/pong timing).
        /// </summary>
        public void UpdateLatency(float milliseconds)
        {
            _currentLatency = milliseconds;
        }
    }
}
