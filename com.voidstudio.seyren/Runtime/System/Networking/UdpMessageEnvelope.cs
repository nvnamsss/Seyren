using System;
using MessagePack;

namespace Seyren.System.Networking
{
    /// <summary>
    /// UDP message envelope matching game-server protocol format.
    /// Sequence + Timestamp + Type + Payload structure for reliable ordering and latency tracking.
    /// </summary>
    [MessagePackObject]
    public struct UdpMessageEnvelope
    {
        /// <summary>
        /// 16-bit sequence number. Client increments per message sent.
        /// Used by server to detect duplicate packets and order messages.
        /// Wraps at 65535 (back to 0).
        /// </summary>
        [Key(0)]
        public ushort Sequence;

        /// <summary>
        /// 32-bit Unix timestamp in milliseconds (mod 32-bit).
        /// Client fills with current time when sending.
        /// Server uses for latency measurement and packet ordering.
        /// </summary>
        [Key(1)]
        public uint Timestamp;

        /// <summary>
        /// 8-bit message type identifier.
        /// Defines message purpose: Login (1), Action (2), Movement (3), etc.
        /// </summary>
        [Key(2)]
        public byte MessageType;

        /// <summary>
        /// Variable-length payload.
        /// Serialized game-level message (LoginRequest, CastAbility, etc.).
        /// Max size: game-server default is typically 4KB per packet.
        /// </summary>
        [Key(3)]
        public byte[] Payload;

        /// <summary>
        /// Create a new UDP message envelope with current timestamp.
        /// </summary>
        public UdpMessageEnvelope(ushort sequence, byte messageType, byte[] payload)
        {
            Sequence = sequence;
            MessageType = messageType;
            Payload = payload ?? Array.Empty<byte>();
            
            // Capture current Unix time in milliseconds
            long ticks = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
            Timestamp = (uint)(ticks & 0xFFFFFFFF); // Mod 32-bit to fit uint
        }

        /// <summary>
        /// Calculate envelope size in bytes (for bandwidth tracking).
        /// </summary>
        public int GetSize()
        {
            // Sequence (2) + Timestamp (4) + MessageType (1) + Payload length (variable)
            return 2 + 4 + 1 + (Payload?.Length ?? 0);
        }
    }
}
