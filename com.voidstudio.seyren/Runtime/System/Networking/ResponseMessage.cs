using System;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Error codes for request/response protocol.
    /// </summary>
    public enum ResponseErrorCode : byte
    {
        /// <summary>Request succeeded, no error.</summary>
        Success = 0,

        /// <summary>Request was invalid (malformed, missing data).</summary>
        InvalidRequest = 1,

        /// <summary>Server rejected request (validation failed, insufficient resources, cooldown active, etc.).</summary>
        Rejected = 2,

        /// <summary>Request timed out (server did not respond within timeout window).</summary>
        Timeout = 3,

        /// <summary>Server internal error (exception, database error, etc.).</summary>
        ServerError = 4,

        /// <summary>Request not found (server has no record of requestID).</summary>
        NotFound = 5,

        /// <summary>Generic/unknown error.</summary>
        Unknown = 255
    }

    /// <summary>
    /// Non-generic base class for response messages with error handling.
    /// </summary>
    public abstract class ResponseMessageBase
    {
        /// <summary>Request ID this response corresponds to (for matching request ↔ response).</summary>
        public uint RequestId { get; protected set; }

        /// <summary>Error code indicating success or failure reason.</summary>
        public ResponseErrorCode ErrorCode { get; protected set; }

        /// <summary>Human-readable error message (when ErrorCode != Success).</summary>
        public string ErrorMessage { get; protected set; }

        /// <summary>Timestamp when response was created on server (milliseconds since epoch).</summary>
        public uint CreatedAtTimestamp { get; protected set; }

        /// <summary>Returns true if ErrorCode is Success.</summary>
        public bool IsSuccess => ErrorCode == ResponseErrorCode.Success;

        /// <summary>Gets a formatted error description string.</summary>
        public virtual string GetErrorDescription()
        {
            if (IsSuccess) return "Success";
            return $"{ErrorCode}: {ErrorMessage}";
        }
    }

    /// <summary>
    /// Base class for response messages corresponding to a RequestMessage.
    /// Includes error handling and result correlation via RequestId.
    /// </summary>
    public abstract class ResponseMessage<T> : ResponseMessageBase
    {
        /// <summary>The actual response result/data.</summary>
        public T Result { get; protected set; }

        protected ResponseMessage(uint requestId, T result, ResponseErrorCode errorCode = ResponseErrorCode.Success, string errorMessage = "")
        {
            RequestId = requestId;
            Result = result;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage ?? "";
            CreatedAtTimestamp = (uint)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond % uint.MaxValue);
        }
    }
}
