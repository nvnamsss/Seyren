namespace Seyren.System.Networking
{
    /// <summary>
    /// All network message types used in client-server communication.
    /// Each type corresponds to a specific game event or action.
    /// </summary>
    public enum NetworkMessageType : byte
    {
        /// <summary>
        /// Client requesting login/authentication.
        /// </summary>
        Login = 0,

        /// <summary>
        /// Server responding to login with session token.
        /// </summary>
        LoginResponse = 1,

        /// <summary>
        /// Client requesting to cast an ability.
        /// </summary>
        CastAbility = 2,

        /// <summary>
        /// Server broadcasting ability cast result to all clients.
        /// </summary>
        AbilityCastResult = 3,

        /// <summary>
        /// Server updating unit state (position, rotation, animation).
        /// </summary>
        UpdateUnit = 4,

        /// <summary>
        /// Server applying buff effect to a unit.
        /// </summary>
        ApplyBuff = 5,

        /// <summary>
        /// Server removing buff from unit.
        /// </summary>
        RemoveBuff = 6,

        /// <summary>
        /// Server broadcasting damage event.
        /// </summary>
        DealDamage = 7,

        /// <summary>
        /// Server spawning a new unit in the game world.
        /// </summary>
        SpawnUnit = 8,

        /// <summary>
        /// Server removing unit from the game world.
        /// </summary>
        DespawnUnit = 9,

        /// <summary>
        /// Client heartbeat ping (keep-alive).
        /// </summary>
        Heartbeat = 10,

        /// <summary>
        /// Server heartbeat pong (keep-alive acknowledgment).
        /// </summary>
        HeartbeatAck = 11,

        /// <summary>
        /// Client requesting disconnection.
        /// </summary>
        Disconnect = 12,

        /// <summary>
        /// Client attempting to reconnect with existing session token.
        /// </summary>
        Reconnect = 13,

        /// <summary>
        /// Client spending a resource (mana, energy, etc.).
        /// </summary>
        SpendResource = 14,

        /// <summary>
        /// Server updating player resource amounts.
        /// </summary>
        UpdateResource = 15,

        /// <summary>
        /// Server updating player inventory.
        /// </summary>
        InventoryUpdate = 16,

        /// <summary>
        /// Server broadcasting animation trigger to play on unit.
        /// </summary>
        SetAnimation = 17,

        /// <summary>
        /// Server broadcasting floating damage number to display.
        /// </summary>
        ShowDamageNumber = 18,

        /// <summary>
        /// Server broadcasting crowd control immunity event.
        /// </summary>
        CCImmunity = 19,

        /// <summary>
        /// Server broadcasting player statistics update.
        /// </summary>
        StatUpdate = 20,

        /// <summary>
        /// Server broadcasting player death.
        /// </summary>
        UnitDeath = 21,

        /// <summary>
        /// Server ending the match/game session.
        /// </summary>
        GameEnd = 22,

        /// <summary>
        /// Batch message containing multiple sub-messages.
        /// </summary>
        Batch = 23,

        /// <summary>
        /// Server requesting client state sync (for reconnect).
        /// </summary>
        SyncRequest = 24,

        /// <summary>
        /// Client sending full state snapshot in response to SyncRequest.
        /// </summary>
        SyncResponse = 25,

        /// <summary>
        /// Error message with diagnostic information.
        /// </summary>
        Error = 255,
    }
}
