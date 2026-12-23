using System;
using System.Collections.Generic;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Tracks pending requests and their response callbacks with automatic timeout handling.
    /// </summary>
    public class RequestTracker
    {
        /// <summary>Default timeout for pending requests (30 seconds in milliseconds).</summary>
        private const float DEFAULT_REQUEST_TIMEOUT_MS = 30000f;

        /// <summary>Pending request handlers indexed by RequestId.</summary>
        private Dictionary<uint, PendingRequestBase> _pendingRequests = new Dictionary<uint, PendingRequestBase>();

        /// <summary>Next request ID to allocate.</summary>
        private uint _nextRequestId = 1;

        /// <summary>Timeout duration for all requests in milliseconds (configurable).</summary>
        public float TimeoutMs { get; set; } = DEFAULT_REQUEST_TIMEOUT_MS;

        /// <summary>
        /// <summary>
        /// Register a pending request with typed callback handler.
        /// </summary>
        /// <typeparam name="T">Response result type.</typeparam>
        /// <param name="onResponse">Callback fired when response arrives or times out.</param>
        /// <returns>The allocated RequestId.</returns>
        public uint RegisterRequest<T>(Action<ResponseMessage<T>> onResponse)
        {
            uint requestId = _nextRequestId++;
            
            _pendingRequests[requestId] = new PendingRequest<T>
            {
                RequestId = requestId,
                CreatedAtTimeMs = GetCurrentTimeMs(),
                OnResponse = onResponse
            };
            return requestId;
        }

        /// <summary>
        /// Receive a response and fire the corresponding callback.
        /// </summary>
        /// <typeparam name="T">Response result type.</typeparam>
        /// <param name="response">The response message.</param>
        /// <returns>True if callback was found and fired; false if no pending request matched.</returns>
        public bool ReceiveResponse<T>(ResponseMessage<T> response)
        {
            if (!_pendingRequests.TryGetValue(response.RequestId, out var pending))
            {
                return false;
            }

            _pendingRequests.Remove(response.RequestId);

            // Cast to generic pending request and invoke callback
            var typedPending = pending as PendingRequest<T>;
            if (typedPending != null && typedPending.OnResponse != null)
            {
                typedPending.OnResponse.Invoke(response);
            }

            return true;
        }

        /// <summary>
        /// Update pending requests and fire timeout callbacks for expired requests.
        /// Call this every frame or regularly to process timeouts.
        /// </summary>
        public void Update()
        {
            double currentTimeMs = GetCurrentTimeMs();
            var expiredRequestIds = new List<uint>();

            foreach (var kvp in _pendingRequests)
            {
                double elapsedMs = currentTimeMs - kvp.Value.CreatedAtTimeMs;
                if (elapsedMs > TimeoutMs)
                {
                    expiredRequestIds.Add(kvp.Key);
                }
            }

            // Fire timeout callbacks for expired requests
            foreach (uint requestId in expiredRequestIds)
            {
                var pending = _pendingRequests[requestId];
                _pendingRequests.Remove(requestId);
                pending.InvokeErrorCallback(ResponseErrorCode.Timeout, "Request timed out");
            }
        }

        /// <summary>
        /// Cancel a pending request and fire its callback with error.
        /// </summary>
        public bool CancelRequest(uint requestId, string reason = "Request cancelled")
        {
            if (!_pendingRequests.TryGetValue(requestId, out var pending))
            {
                return false;
            }

            _pendingRequests.Remove(requestId);
            pending.InvokeErrorCallback(ResponseErrorCode.Rejected, reason);
            return true;
        }

        /// <summary>Get pending request count.</summary>
        public int GetPendingRequestCount() => _pendingRequests.Count;

        /// <summary>Clear all pending requests.</summary>
        public void Clear()
        {
            _pendingRequests.Clear();
        }

        // A double: the milliseconds since year 1 (about 6e13) do not fit a float's 24 bits, which rounds a 150 ms wait to nothing.
        private double GetCurrentTimeMs()
        {
            return DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerMillisecond;
        }

        /// <summary>
        /// Internal base class for tracking pending request state.
        /// </summary>
        private abstract class PendingRequestBase
        {
            public uint RequestId { get; set; }
            public double CreatedAtTimeMs { get; set; }
            /// <summary>Fire error callback for timeout or cancellation.</summary>
            public abstract void InvokeErrorCallback(ResponseErrorCode errorCode, string errorMessage);
        }

        /// <summary>
        /// Generic pending request tracker for typed callbacks.
        /// </summary>
        private class PendingRequest<T> : PendingRequestBase
        {
            public Action<ResponseMessage<T>> OnResponse { get; set; }
            
            public override void InvokeErrorCallback(ResponseErrorCode errorCode, string errorMessage)
            {
                if (OnResponse != null)
                {
                    var errorResponse = new GenericResponseMessage<T>(RequestId, errorCode, errorMessage);
                    OnResponse.Invoke(errorResponse);
                }
            }
        }
    }

    /// <summary>
    /// Generic response message for internal timeout/cancel operations with typed result.
    /// </summary>
    internal class GenericResponseMessage<T> : ResponseMessage<T>
    {
        public GenericResponseMessage(uint requestId, ResponseErrorCode errorCode, string errorMessage)
            : base(requestId, default(T), errorCode, errorMessage)
        {
        }
    }

    /// <summary>
    /// Non-generic response message for errors (if needed for internal use).
    /// </summary>
    internal class GenericResponseMessage : ResponseMessageBase
    {
        public GenericResponseMessage(uint requestId, ResponseErrorCode errorCode, string errorMessage)
        {
            RequestId = requestId;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
            CreatedAtTimestamp = (uint)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond % uint.MaxValue);
        }
    }
}
