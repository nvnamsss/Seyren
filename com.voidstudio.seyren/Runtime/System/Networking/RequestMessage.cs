using System;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Base class for request messages with automatic request ID tracking.
    /// Maps client request ID to server response for correlation.
    /// </summary>
    public abstract class RequestMessage<T>
    {
        /// <summary>Unique request ID for matching with response.</summary>
        public uint RequestId { get; private set; }

        /// <summary>The actual message payload/data.</summary>
        public T Payload { get; protected set; }

        /// <summary>Timestamp when request was created (milliseconds since epoch).</summary>
        public uint CreatedAtTimestamp { get; private set; }

        /// <summary>Whether this request requires acknowledgment from server.</summary>
        public bool RequiresAck { get; set; } = true;

        protected RequestMessage(uint requestId, T payload)
        {
            RequestId = requestId;
            Payload = payload;
            CreatedAtTimestamp = (uint)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond % uint.MaxValue);
        }

        /// <summary>Get elapsed time since request creation in milliseconds.</summary>
        public float GetElapsedTimeMs()
        {
            uint now = (uint)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond % uint.MaxValue);
            return (int)(now - CreatedAtTimestamp);
        }
    }
}
