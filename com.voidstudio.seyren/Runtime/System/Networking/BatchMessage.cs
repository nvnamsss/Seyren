using System;
using System.Collections.Generic;
using System.IO;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Container for batching multiple messages into a single network packet.
    /// Reduces network overhead when sending many small messages at once.
    /// </summary>
    public class BatchMessage
    {
        /// <summary>
        /// Maximum number of messages per batch (recommended: 2–10).
        /// </summary>
        private const int MaxMessagesPerBatch = 10;

        /// <summary>
        /// Messages in this batch.
        /// </summary>
        public List<NetworkMessage> Messages { get; private set; }

        /// <summary>
        /// When this batch was created (for timeout detection).
        /// </summary>
        public float CreatedAtTime { get; private set; }

        /// <summary>
        /// Maximum age before batch should be flushed (seconds).
        /// </summary>
        public float MaxAgeSeconds { get; set; } = 0.1f;

        public BatchMessage(float createdAtTime = 0f)
        {
            Messages = new List<NetworkMessage>();
            CreatedAtTime = createdAtTime;
        }

        /// <summary>
        /// Check if batch is full and should be sent immediately.
        /// </summary>
        public bool IsFull => Messages.Count >= MaxMessagesPerBatch;

        /// <summary>
        /// Check if batch has expired and should be flushed.
        /// </summary>
        public bool IsExpired(float currentTime)
        {
            return currentTime - CreatedAtTime >= MaxAgeSeconds;
        }

        /// <summary>
        /// Add a message to this batch.
        /// Returns false if batch is full or message is too large.
        /// </summary>
        public bool TryAddMessage(NetworkMessage message)
        {
            if (message == null)
                return false;

            if (IsFull)
                return false;

            // Rough size check: each message ~100 bytes + payload
            int estimatedSize = GetEstimatedSize() + message.PayloadSize + 100;
            if (estimatedSize > 65536)
                return false;

            Messages.Add(message);
            return true;
        }

        /// <summary>
        /// Clear all messages from this batch.
        /// </summary>
        public void Clear()
        {
            Messages.Clear();
        }

        /// <summary>
        /// Get the approximate total size of all messages in bytes.
        /// </summary>
        public int GetEstimatedSize()
        {
            int size = 0;
            foreach (var msg in Messages)
            {
                size += msg.GetTotalSize();
            }
            return size;
        }

        /// <summary>
        /// Serialize this batch into a single NetworkMessage.
        /// </summary>
        public NetworkMessage ToNetworkMessage(NetworkSerializer serializer)
        {
            if (Messages.Count == 0)
                return null;

            if (Messages.Count == 1)
            {
                // Single message: just return it directly
                return Messages[0];
            }

            // Multiple messages: wrap in Batch message
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                // Write message count
                writer.Write((ushort)Messages.Count);

                // Write each message (type + serialized data)
                foreach (var msg in Messages)
                {
                    writer.Write((byte)msg.Type);
                    writer.Write((uint)msg.MessageID);
                    writer.Write(msg.Sequence);
                    writer.Write(msg.Timestamp);

                    writer.Write(msg.PayloadSize);
                    if (msg.PayloadSize > 0)
                    {
                        writer.Write(msg.Payload);
                    }
                }

                var payload = stream.ToArray();

                var batchMsg = NetworkMessage.CreateBroadcast(NetworkMessageType.Batch, payload);
                batchMsg.MessageID = Messages[0].MessageID; // Use first message ID as batch ID
                return batchMsg;
            }
        }

        /// <summary>
        /// Deserialize a batch message back into individual messages.
        /// </summary>
        public static List<NetworkMessage> FromNetworkMessage(NetworkMessage batchMessage)
        {
            var messages = new List<NetworkMessage>();

            if (batchMessage.Type != NetworkMessageType.Batch)
            {
                messages.Add(batchMessage);
                return messages;
            }

            try
            {
                using (var stream = new MemoryStream(batchMessage.Payload))
                using (var reader = new BinaryReader(stream))
                {
                    ushort messageCount = reader.ReadUInt16();

                    for (int i = 0; i < messageCount; i++)
                    {
                        var msg = new NetworkMessage();
                        msg.Type = (NetworkMessageType)reader.ReadByte();
                        msg.MessageID = reader.ReadUInt32();
                        msg.Sequence = reader.ReadUInt16();
                        msg.Timestamp = reader.ReadUInt32();

                        int payloadSize = reader.ReadInt32();
                        msg.Payload = payloadSize > 0 ? reader.ReadBytes(payloadSize) : new byte[0];

                        messages.Add(msg);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to deserialize batch message", ex);
            }

            return messages;
        }

        public override string ToString()
        {
            return $"BatchMessage({Messages.Count} messages, ~{GetEstimatedSize()} bytes)";
        }
    }
}
