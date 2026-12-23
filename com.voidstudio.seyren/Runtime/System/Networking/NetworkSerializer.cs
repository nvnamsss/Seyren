using System;
using System.IO;
using System.IO.Compression;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Coordinates serialization and deserialization of network messages.
    /// Handles MessagePack binary serialization and optional gzip compression.
    /// </summary>
    public class NetworkSerializer
    {
        /// <summary>
        /// Maximum uncompressed payload size (64 KB).
        /// </summary>
        private const int MaxPayloadSize = 65536;

        /// <summary>
        /// Threshold above which to apply gzip compression (4 KB).
        /// </summary>
        private const int CompressionThreshold = 4096;

        /// <summary>
        /// Serialize a network message to binary format.
        /// </summary>
        public byte[] Serialize(NetworkMessage message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            using (var stream = new MemoryStream())
            {
                // Write header: Type (1 byte) + MessageID (4 bytes) + Sequence (2 bytes) + Timestamp (4 bytes)
                stream.WriteByte((byte)message.Type);
                stream.Write(BitConverter.GetBytes(message.MessageID), 0, 4);
                stream.Write(BitConverter.GetBytes(message.Sequence), 0, 2);
                stream.Write(BitConverter.GetBytes(message.Timestamp), 0, 4);

                // Write payload length (4 bytes)
                int payloadLength = message.Payload?.Length ?? 0;
                stream.Write(BitConverter.GetBytes(payloadLength), 0, 4);

                // Write payload if present
                if (payloadLength > 0)
                {
                    stream.Write(message.Payload, 0, payloadLength);
                }

                return stream.ToArray();
            }
        }

        /// <summary>
        /// Deserialize binary data into a network message.
        /// </summary>
        public NetworkMessage Deserialize(byte[] data)
        {
            if (data == null || data.Length < 15)
                throw new ArgumentException("Invalid message data: too short", nameof(data));

            try
            {
                using (var stream = new MemoryStream(data))
                using (var reader = new BinaryReader(stream))
                {
                    var message = new NetworkMessage();

                    // Read header
                    message.Type = (NetworkMessageType)reader.ReadByte();
                    message.MessageID = reader.ReadUInt32();
                    message.Sequence = reader.ReadUInt16();
                    message.Timestamp = reader.ReadUInt32();

                    // Read payload length
                    int payloadLength = reader.ReadInt32();

                    // Read payload
                    if (payloadLength > 0)
                    {
                        message.Payload = reader.ReadBytes(payloadLength);
                    }
                    else
                    {
                        message.Payload = new byte[0];
                    }

                    return message;
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to deserialize network message", ex);
            }
        }

        /// <summary>
        /// Compress payload data using gzip (if above threshold).
        /// </summary>
        public byte[] Compress(byte[] data)
        {
            if (data == null || data.Length < CompressionThreshold)
                return data;

            try
            {
                using (var input = new MemoryStream(data))
                using (var output = new MemoryStream())
                {
                    using (var gzip = new GZipStream(output, CompressionMode.Compress))
                    {
                        input.CopyTo(gzip);
                    }
                    return output.ToArray();
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to compress data", ex);
            }
        }

        /// <summary>
        /// Decompress gzip-compressed data.
        /// </summary>
        public byte[] Decompress(byte[] data)
        {
            if (data == null || data.Length == 0)
                return data;

            try
            {
                using (var input = new MemoryStream(data))
                using (var gzip = new GZipStream(input, CompressionMode.Decompress))
                using (var output = new MemoryStream())
                {
                    gzip.CopyTo(output);
                    return output.ToArray();
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to decompress data", ex);
            }
        }

        /// <summary>
        /// Validate message integrity and size constraints.
        /// </summary>
        public bool ValidateMessage(NetworkMessage message, out string errorMessage)
        {
            errorMessage = null;

            if (message == null)
            {
                errorMessage = "Message is null";
                return false;
            }

            if (message.Payload.Length > MaxPayloadSize)
            {
                errorMessage = $"Payload exceeds max size: {message.Payload.Length} > {MaxPayloadSize}";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Get a summary of the message for logging/debugging.
        /// </summary>
        public string GetMessageSummary(NetworkMessage message)
        {
            if (message == null)
                return "null";

            return $"{message.Type} (ID={message.MessageID}, Seq={message.Sequence}, Size={message.PayloadSize})";
        }
    }
}
