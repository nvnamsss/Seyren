using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Mirror of game-server's networking.Message structure from internal/networking/message.go
    /// Used for proper protocol compatibility with game-server.
    /// Message format (JSON):
    /// {
    ///   "meta": {
    ///     "id": "uuid-string",
    ///     "chunk_type": 1,
    ///     "size": N
    ///   },
    ///   "data": "base64-encoded-payload"
    /// }
    /// </summary>
    internal class GS1ProtocolMessage
    {
        public string Id { get; set; }
        public int ChunkType { get; set; }
        public int Size { get; set; }
        public string Data { get; set; } // base64-encoded

        public GS1ProtocolMessage(string id, byte[] payload)
        {
            Id = id;
            ChunkType = 1; // MessageTypeOnce
            Size = payload.Length;
            // Base64-encode the payload (matches game-server's json.Marshal behavior)
            Data = global::System.Convert.ToBase64String(payload);
        }

        /// <summary>
        /// Serialize to JSON matching game-server's Message.Marshal() output.
        /// </summary>
        public string ToJson()
        {
            // Manually construct JSON to match game-server format exactly
            return $"{{\"meta\":{{\"id\":\"{Id}\",\"chunk_type\":{ChunkType},\"size\":{Size}}},\"data\":\"{Data}\"}}";
        }
    }


    /// <summary>
    /// Game server connector implementing the GS1 protocol.
    /// 
    /// GS1 Protocol Sequence:
    ///   1. Client → Server: {"Type":"handshake"}
    ///   2. Server → Client: (accepts, moves to ID stage)
    ///   3. Client → Server: {"Type":"id"}
    ///   4. Server → Client: (accepts, moves to Logic stage)
    ///   5. Client → Server: {"Type":"logic","Data":"<game_logic_json>"}
    /// 
    /// Message Framing (matches game-server/internal/networking/message.go):
    /// Each GS1 JSON message is wrapped in game-server's Message struct:
    ///   {
    ///     "meta": {"id": "uuid", "type": 1, "size": N},
    ///     "data": "[base64-encoded GS1 JSON]"
    ///   }
    /// This matches trace_client's networking.NewMessage(gs1Json).Marshal() pattern.
    /// 
    /// Game-server is event-driven and does NOT send heartbeats.
    /// This connector communicates directly via UdpNetworkTransport (no heartbeat mechanism).
    /// </summary>
    public class GS1Connector : IGameConnector
    {
        private readonly INetworkTransport _transport;
        private bool _isConnected = false;
        private bool _handshakeComplete = false;
        private Queue<NetworkMessage> _incomingQueue = new Queue<NetworkMessage>();
        private float _lastReceiveTime = 0f;
        private float _latencyMs = 0f;
        
        public event Action<NetworkMessage> OnMessageReceived;
        public event Action<string, Exception> OnError;
        public event Action<ConnectionState> OnStateChanged;
        
        public bool IsConnected => _isConnected;
        public float LatencyMs => _latencyMs;

        public GS1Connector(INetworkTransport transport)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// Connect with GS1 protocol handshake.
        /// Sequence: transport connect → handshake → id → ready for logic
        /// Note: Game-server is event-driven, no heartbeat expected.
        /// </summary>
        public IEnumerator<object> Connect(string address, int port)
        {
            Debug.Log($"[GS1] Connecting to {address}:{port}...");
            
            // Step 1: Connect transport
            yield return _transport.Connect(address, port);
            _isConnected = true;
            OnStateChanged?.Invoke(ConnectionState.Connected);
            Debug.Log("[GS1] Transport connected");

            // Step 2: Send handshake message wrapped in NetworkMessage frame
            var hsPayload = CreateGS1MessagePayload("handshake", null);
            _ = SendFramedMessageAsync(hsPayload);
            yield return new WaitForSeconds(0.3f);
            Debug.Log("[GS1] Handshake sent");

            // Step 3: Send ID message wrapped in NetworkMessage frame
            var idPayload = CreateGS1MessagePayload("id", null);
            _ = SendFramedMessageAsync(idPayload);
            yield return new WaitForSeconds(0.3f);
            Debug.Log("[GS1] ID sent");

            _handshakeComplete = true;
            Debug.Log("[GS1] Handshake complete ✓ Ready for game logic");
        }

        /// <summary>
        /// Send a network message wrapped in GS1 protocol frame.
        /// Only allowed after handshake is complete.
        /// </summary>
        public void SendMessage(NetworkMessage message)
        {
            if (!_handshakeComplete)
            {
                OnError?.Invoke("Handshake incomplete", new InvalidOperationException("Cannot send before handshake complete"));
                return;
            }

            if (message == null)
                throw new ArgumentNullException(nameof(message));

            try
            {
                // Payload is UTF8 string from factory (e.g., "1|player-A|0|0|0")
                byte[] gs1Payload = CreateGS1MessagePayload("logic", message.Payload);
                SendFramedMessageAsync(gs1Payload);
                Debug.Log($"[GS1] Queued {message.Type}: {gs1Payload.Length} bytes");
            }
            catch (Exception ex)
            {
                OnError?.Invoke("Send failed", ex);
            }
        }

        /// <summary>
        /// Tick the connector (called once per frame).
        /// Processes incoming messages from server, decodes them, and fires OnMessageReceived.
        /// NOTE: No heartbeat mechanism - game-server is event-driven.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (!_isConnected) return;
            
            // Process any pending messages from the transport
            try
            {
                _lastReceiveTime += deltaSeconds;
                
                // Receive and decode messages from transport
                var buffer = new byte[65536]; // 64KB buffer for UDP datagram
                global::System.Net.IPEndPoint remoteEndPoint = null;
                int bytesReceived = _transport.Receive(buffer, out remoteEndPoint);
                
                if (bytesReceived > 0)
                {
                    ProcessIncomingMessage(buffer, bytesReceived);
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke("Tick error", ex);
            }
        }

        /// <summary>
        /// Decode and process a received message frame.
        /// Frame format (GS1ProtocolMessage): {"meta":{"id":"...", "chunk_type":1, "size":N}, "data":"base64-payload"}
        /// Payload is base64-encoded GS1 JSON: {"Type":"...", "Data":"base64-encoded-game-message"}
        /// Game message is base64-encoded binary: "1|player-A|0|0|0" etc.
        /// </summary>
        private void ProcessIncomingMessage(byte[] buffer, int length)
        {
            try
            {
                // Decode the frame (GS1ProtocolMessage wrapper)
                string frameJson = Encoding.UTF8.GetString(buffer, 0, length);
                Debug.Log($"[GS1] Frame JSON: {frameJson}");
                
                // Manually extract the base64 data field from the frame JSON
                // Frame format: {"meta":{"id":"...", "chunk_type":1, "size":N}, "data":"<base64>"}
                string base64Data = ExtractBase64DataField(frameJson);
                
                if (string.IsNullOrEmpty(base64Data))
                {
                    Debug.LogWarning($"[GS1] Received frame with no data field. Raw: {frameJson}");
                    return;
                }

                Debug.Log($"[GS1] Extracted base64 data: {base64Data.Substring(0, base64Data.Length > 50 ? 50 : base64Data.Length)}...");

                // The frame.data is base64-encoded GS1 JSON payload
                byte[] gs1JsonBytes = global::System.Convert.FromBase64String(base64Data);
                string gs1Json = Encoding.UTF8.GetString(gs1JsonBytes);
                Debug.Log($"[GS1] Decoded GS1 JSON: {gs1Json}");
                
                // Parse the GS1 protocol message using simple JSON parsing
                // Format: {"Type":"...", "Data":"base64"}
                var protocolMsg = ParseProtocolMessage(gs1Json);
                if (protocolMsg == null)
                {
                    Debug.LogWarning("[GS1] Failed to parse GS1 protocol message");
                    return;
                }


                // Only process logic messages - handshake/id are handled during connect
                if (protocolMsg.Type == "logic")
                {
                    // The Data field is base64-encoded game message payload
                    if (string.IsNullOrEmpty(protocolMsg.Data))
                    {
                        Debug.LogWarning("[GS1] Logic message has no data");
                        return;
                    }

                    byte[] gameMessageBytes = global::System.Convert.FromBase64String(protocolMsg.Data);
                    
                    // Determine message type from payload prefix
                    string payload = Encoding.UTF8.GetString(gameMessageBytes);
                    NetworkMessageType msgType = DetermineMessageType(payload);
                    
                    // Create NetworkMessage and fire event
                    var networkMsg = new NetworkMessage
                    {
                        Type = msgType,
                        Payload = gameMessageBytes
                    };
                    
                    OnMessageReceived?.Invoke(networkMsg);
                    Debug.Log($"[GS1] Decoded {msgType}: {payload}");
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke("Message decode error", ex);
                Debug.LogError($"[GS1] Failed to decode message: {ex.Message}\n{ex.StackTrace}");
            }
        }

        /// <summary>
        /// Extract the base64 "data" field value from GS1ProtocolMessage JSON.
        /// Simple string parsing to avoid JsonUtility limitations.
        /// Frame format: {"meta":{"id":"...", "chunk_type":1, "size":N}, "data":"<base64-string>"}
        /// </summary>
        private string ExtractBase64DataField(string json)
        {
            try
            {
                // Look for "data":"<base64-string>" pattern
                // Note: The value ends at the closing } or the next comma
                const string dataPrefix = "\"data\":\"";
                int dataStart = json.IndexOf(dataPrefix);
                if (dataStart == -1)
                {
                    Debug.LogWarning("[GS1] 'data' field not found in JSON");
                    return null;
                }
                
                dataStart += dataPrefix.Length; // Move past "data":"
                
                // The data field ends at the closing quote before } or ,
                // Base64 strings contain alphanumerics, +, /, and = only
                int dataEnd = dataStart;
                while (dataEnd < json.Length && json[dataEnd] != '"')
                {
                    dataEnd++;
                }
                
                if (dataEnd >= json.Length)
                {
                    Debug.LogWarning("[GS1] Closing quote for 'data' field not found");
                    return null;
                }
                
                string result = json.Substring(dataStart, dataEnd - dataStart);
                Debug.Log($"[GS1] Extracted {result.Length} chars of base64 data");
                return result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GS1] Error extracting data field: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Parse GS1 protocol message JSON manually (avoids JsonUtility limitations).
        /// Format: {"Type":"...", "Data":"..."}
        /// </summary>
        private ProtocolMessageData ParseProtocolMessage(string json)
        {
            try
            {
                var result = new ProtocolMessageData();
                
                // Extract Type field
                int typeStart = json.IndexOf("\"Type\":\"");
                if (typeStart != -1)
                {
                    typeStart += 8; // Skip past "Type":"
                    int typeEnd = json.IndexOf("\"", typeStart);
                    if (typeEnd != -1)
                    {
                        result.Type = json.Substring(typeStart, typeEnd - typeStart);
                    }
                }
                
                // Extract Data field
                int dataStart = json.IndexOf("\"Data\":\"");
                if (dataStart != -1)
                {
                    dataStart += 8; // Skip past "Data":"
                    int dataEnd = json.IndexOf("\"", dataStart);
                    if (dataEnd != -1)
                    {
                        result.Data = json.Substring(dataStart, dataEnd - dataStart);
                    }
                }
                
                return result;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Determine the network message type from the payload string.
        /// Format patterns:
        /// - SpawnUnit: "1|ref-id|x|y|z"
        /// - DealDamage: "source|target|amount|type"
        /// Returns SpawnUnit if format doesn't match any known type (will be re-parsed by handler).
        /// </summary>
        private NetworkMessageType DetermineMessageType(string payload)
        {
            if (string.IsNullOrEmpty(payload))
                return NetworkMessageType.SpawnUnit; // Default fallback

            string[] parts = payload.Split('|');
            
            // SpawnUnit messages have 5 parts: ID|RefID|X|Y|Z
            // This is identifiable by the format (numeric|uuid-like|float|float|float)
            if (parts.Length == 5)
            {
                if (int.TryParse(parts[0], out _) && 
                    float.TryParse(parts[2], out _) && 
                    float.TryParse(parts[3], out _) && 
                    float.TryParse(parts[4], out _))
                {
                    return NetworkMessageType.SpawnUnit;
                }
            }

            // DealDamage has 4 parts: SourceID|TargetID|Amount|Type
            if (parts.Length == 4)
            {
                if (int.TryParse(parts[0], out _) && 
                    int.TryParse(parts[1], out _) && 
                    float.TryParse(parts[2], out _))
                {
                    return NetworkMessageType.DealDamage;
                }
            }

            // Unknown format - log warning and skip
            Debug.LogWarning($"[GS1] Unknown message format: {payload}");
            return NetworkMessageType.SpawnUnit; // Fallback (will be ignored by handler if not recognized)
        }

        /// <summary>
        /// Simple data holder for parsed GS1 protocol message.
        /// </summary>
        private class ProtocolMessageData
        {
            public string Type;
            public string Data;
        }

        /// <summary>
        /// Disconnect from server and reset handshake state.
        /// </summary>
        public IEnumerator<object> Disconnect()
        {
            _handshakeComplete = false;
            _isConnected = false;
            OnStateChanged?.Invoke(ConnectionState.Disconnected);
            yield return _transport.Disconnect();
            Debug.Log("[GS1] Disconnected");
        }

        /// <summary>
        /// Create a GS1-formatted JSON message as bytes.
        /// Format: {"Type":"...", "Data":"..."} (Data only present for logic messages)
        /// Data field is base64-encoded to match game-server's ProtocolMessage.Data []byte expectation.
        /// This is the GS1 protocol payload that will be wrapped in a NetworkMessage frame.
        /// </summary>
        private byte[] CreateGS1MessagePayload(string type, byte[] data)
        {
            if (data == null || data.Length == 0)
            {
                // Handshake/ID: empty frame
                string json = $"{{\"Type\":\"{type}\"}}";
                return Encoding.UTF8.GetBytes(json);
            }

            // Logic message: base64-encode the data to match Go struct expectation
            // game-server's ProtocolMessage.Data is []byte, which unmarshals from base64-encoded JSON string
            string dataBase64 = global::System.Convert.ToBase64String(data);
            string logicJson = $"{{\"Type\":\"{type}\",\"Data\":\"{dataBase64}\"}}";
            return Encoding.UTF8.GetBytes(logicJson);
        }

        /// <summary>
        /// Wrap a GS1 message payload in game-server's Message protocol frame and send it.
        /// This matches game-server's networking.NewMessage().Marshal() pattern.
        /// Async version queues message for background thread delivery.
        /// </summary>
        private async Task SendFramedMessageAsync(byte[] gs1Payload)
        {
            if (gs1Payload == null || gs1Payload.Length == 0)
            {
                OnError?.Invoke("GS1 payload cannot be empty", null);
                return;
            }

            try
            {
                // Create game-server Message structure with base64-encoded payload
                var protocolMsg = new GS1ProtocolMessage(
                    global::System.Guid.NewGuid().ToString(),
                    gs1Payload
                );

                // Serialize to JSON (matches game-server's json.Marshal)
                string json = protocolMsg.ToJson();
                byte[] framedBytes = Encoding.UTF8.GetBytes(json);

                // Send the framed message to the transport (async queuing)
                int sentBytes = await _transport.Send(framedBytes, null);
                
                Debug.Log($"[GS1] Queuing & sending: {framedBytes.Length} bytes (GS1 payload: {gs1Payload.Length} bytes)");
            }
            catch (Exception ex)
            {
                OnError?.Invoke("Frame wrapping failed", ex);
            }
        }
    }
}
