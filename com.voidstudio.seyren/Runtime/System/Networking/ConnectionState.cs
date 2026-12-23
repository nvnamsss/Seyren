namespace Seyren.System.Networking
{
    /// <summary>
    /// Enumeration of connection states in the network lifecycle.
    /// </summary>
    public enum ConnectionState
    {
        /// <summary>
        /// Not connected; waiting for Connect() call.
        /// Initial state and final state after disconnect.
        /// </summary>
        Disconnected = 0,

        /// <summary>
        /// Attempting initial connection to server.
        /// Transition: Disconnected → Connecting on Connect() call.
        /// Transition: Connecting → Connected on success; Connecting → Failed on timeout.
        /// </summary>
        Connecting = 1,

        /// <summary>
        /// Connected and ready for communication.
        /// Heartbeat active; send/receive operational.
        /// Transition: Connected → Reconnecting on heartbeat timeout.
        /// Transition: Connected → Disconnecting on Disconnect() call.
        /// </summary>
        Connected = 2,

        /// <summary>
        /// Connected but lost heartbeat; attempting to reconnect.
        /// Exponential backoff retry in progress (1s → 2s → 4s → 8s).
        /// Transition: Reconnecting → Connected on retry success.
        /// Transition: Reconnecting → Failed on max retries exceeded.
        /// </summary>
        Reconnecting = 3,

        /// <summary>
        /// Connection failed; unrecoverable error or max retries exceeded.
        /// Manual retry via Connect() required.
        /// Transition: Failed → Disconnected on cleanup.
        /// </summary>
        Failed = 4,

        /// <summary>
        /// Graceful shutdown in progress (flushing pending messages).
        /// Transition: Disconnecting → Disconnected when flush complete.
        /// </summary>
        Disconnecting = 5
    }
}
