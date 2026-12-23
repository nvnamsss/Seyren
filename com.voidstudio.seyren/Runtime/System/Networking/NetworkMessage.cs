using System;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Unified network message container for all client-server communication.
    /// Contains message type, serialized payload, and metadata (timestamp, sequence).
    /// </summary>
    public class NetworkMessage
    {
        /// <summary>
        /// Unique message ID for tracking request-response pairs (0 = broadcast).
        /// </summary>
        public uint MessageID { get; set; }

        /// <summary>
        /// Type of message (Login, CastAbility, UpdateUnit, etc.).
        /// </summary>
        public NetworkMessageType Type { get; set; }

        /// <summary>
        /// Serialized message payload (MessagePack binary).
        /// </summary>
        public byte[] Payload { get; set; }

        /// <summary>
        /// Server-provided sequence number for message ordering (16-bit).
        /// </summary>
        public ushort Sequence { get; set; }

        /// <summary>
        /// Server timestamp (milliseconds since epoch, 32-bit mod).
        /// </summary>
        public uint Timestamp { get; set; }

        /// <summary>
        /// Whether this message requires an acknowledgment from receiver.
        /// </summary>
        public bool RequiresAck { get; set; }

        /// <summary>
        /// Size of the payload in bytes.
        /// </summary>
        public int PayloadSize => Payload?.Length ?? 0;

        public NetworkMessage()
        {
            MessageID = 0;
            Type = NetworkMessageType.Error;
            Payload = new byte[0];
            Sequence = 0;
            Timestamp = 0;
            RequiresAck = false;
        }

        public NetworkMessage(NetworkMessageType messageType, byte[] payload = null, uint messageId = 0)
        {
            MessageID = messageId;
            Type = messageType;
            Payload = payload ?? new byte[0];
            Sequence = 0;
            Timestamp = 0;
            RequiresAck = false;
        }

        /// <summary>
        /// Create a request message with a unique message ID for tracking responses.
        /// </summary>
        public static NetworkMessage CreateRequest(NetworkMessageType type, byte[] payload, uint messageId)
        {
            return new NetworkMessage(type, payload, messageId) { RequiresAck = true };
        }

        /// <summary>
        /// Create a broadcast message (no message ID, sent to all clients).
        /// </summary>
        public static NetworkMessage CreateBroadcast(NetworkMessageType type, byte[] payload)
        {
            return new NetworkMessage(type, payload, 0) { RequiresAck = false };
        }

        /// <summary>
        /// Estimate the total message size including envelope overhead.
        /// UdpMessageEnvelope: 1 (type) + 2 (sequence) + 4 (timestamp) + payload
        /// </summary>
        public int GetTotalSize()
        {
            return 7 + PayloadSize;
        }

        /// <summary>
        /// Check if message exceeds the 64KB size limit.
        /// </summary>
        public bool ExceedsSizeLimit(int maxSize = 65536)
        {
            return GetTotalSize() > maxSize;
        }

        public override string ToString()
        {
            return $"NetworkMessage(Type={Type}, ID={MessageID}, Seq={Sequence}, PayloadSize={PayloadSize}, Timestamp={Timestamp})";
        }
    }
}
