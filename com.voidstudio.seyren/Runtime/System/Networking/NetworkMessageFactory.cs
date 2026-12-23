using System;
using System.Collections.Generic;
using System.Text;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Factory for creating network messages of various types.
    /// Provides convenient static methods for message construction.
    /// Game messages are formatted as JSON Logic structs: {"action":"...", "params":{...}}
    /// </summary>
    public static class NetworkMessageFactory
    {
        private static uint _nextMessageID = 1;

        /// <summary>
        /// Get the next unique message ID for request-response tracking.
        /// </summary>
        public static uint GetNextMessageID()
        {
            return _nextMessageID++;
        }

        /// <summary>
        /// Reset message ID counter (for testing or on reconnect).
        /// </summary>
        public static void ResetMessageIDCounter()
        {
            _nextMessageID = 1;
        }

        /// <summary>
        /// Convert a simple JSON object to a string (mini JSON encoder).
        /// </summary>
        private static string SimpleJsonEncode(Dictionary<string, object> dict)
        {
            var sb = new StringBuilder("{");
            bool first = true;
            foreach (var kvp in dict)
            {
                if (!first) sb.Append(",");
                sb.Append("\"").Append(kvp.Key).Append("\":");
                
                if (kvp.Value is string str)
                {
                    sb.Append("\"").Append(str).Append("\"");
                }
                else if (kvp.Value is int || kvp.Value is long || kvp.Value is float || kvp.Value is double)
                {
                    sb.Append(kvp.Value);
                }
                else if (kvp.Value == null)
                {
                    sb.Append("null");
                }
                else
                {
                    sb.Append("\"").Append(kvp.Value.ToString()).Append("\"");
                }
                first = false;
            }
            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// Create a Logic message with action and params.
        /// </summary>
        private static NetworkMessage CreateLogic(string action, Dictionary<string, object> @params)
        {
            var paramsJson = SimpleJsonEncode(@params);
            var json = $"{{\"action\":\"{action}\",\"params\":{paramsJson}}}";
            var payload = Encoding.UTF8.GetBytes(json);
            return NetworkMessage.CreateBroadcast(NetworkMessageType.SpawnUnit, payload);
        }

        /// <summary>
        /// Create a Login request message.
        /// </summary>
        public static NetworkMessage CreateLogin(string playerName)
        {
            var payload = Encoding.UTF8.GetBytes(playerName);
            return NetworkMessage.CreateRequest(NetworkMessageType.Login, payload, GetNextMessageID());
        }

        /// <summary>
        /// Create a LoginResponse message.
        /// </summary>
        public static NetworkMessage CreateLoginResponse(string sessionToken)
        {
            var payload = Encoding.UTF8.GetBytes(sessionToken);
            return NetworkMessage.CreateBroadcast(NetworkMessageType.LoginResponse, payload);
        }

        /// <summary>
        /// Create a CastAbility request message.
        /// </summary>
        public static NetworkMessage CreateCastAbility(string abilityID, int targetUnitID)
        {
            var payload = Encoding.UTF8.GetBytes(abilityID + "|" + targetUnitID);
            return NetworkMessage.CreateRequest(NetworkMessageType.CastAbility, payload, GetNextMessageID());
        }

        /// <summary>
        /// Create an UpdateUnit broadcast message.
        /// </summary>
        public static NetworkMessage CreateUpdateUnit(int unitID, float x, float y, float z)
        {
            var payload = Encoding.UTF8.GetBytes($"{unitID}|{x}|{y}|{z}");
            return NetworkMessage.CreateBroadcast(NetworkMessageType.UpdateUnit, payload);
        }

        /// <summary>
        /// Create a CreateUnit message using server's "create_unit" action.
        /// playerRefID should be the player's unique identifier (used for ownership tracking).
        /// The server auto-generates the unit ID.
        /// Format: {"action":"create_unit","params":{"player_id":"...","x":X,"y":Y}}
        /// </summary>
        public static NetworkMessage CreateSpawnUnit(string playerRefID, float x, float y)
        {
            var @params = new Dictionary<string, object>
            {
                { "player_id", playerRefID },
                { "x", x },
                { "y", y }
            };
            return CreateLogic("create_unit", @params);
        }

        /// <summary>
        /// Create a DespawnUnit broadcast message.
        /// </summary>
        public static NetworkMessage CreateDespawnUnit(int unitID)
        {
            var payload = Encoding.UTF8.GetBytes(unitID.ToString());
            return NetworkMessage.CreateBroadcast(NetworkMessageType.DespawnUnit, payload);
        }

        /// <summary>
        /// Create an ApplyBuff broadcast message.
        /// </summary>
        public static NetworkMessage CreateApplyBuff(int buffID, int unitID, string buffType, float duration)
        {
            var payload = Encoding.UTF8.GetBytes($"{buffID}|{unitID}|{buffType}|{duration}");
            return NetworkMessage.CreateBroadcast(NetworkMessageType.ApplyBuff, payload);
        }

        /// <summary>
        /// Create a RemoveBuff broadcast message.
        /// </summary>
        public static NetworkMessage CreateRemoveBuff(int buffID)
        {
            var payload = Encoding.UTF8.GetBytes(buffID.ToString());
            return NetworkMessage.CreateBroadcast(NetworkMessageType.RemoveBuff, payload);
        }

        /// <summary>
        /// Create a DealDamage broadcast message.
        /// </summary>
        /// <summary>
        /// Create a UnitOrderAttack message using server's "unit_order_attack" action.
        /// Orders the unit to attack the target unit.
        /// Format: {"action":"unit_order_attack","params":{"unit_id":N,"target_id":N}}
        /// </summary>
        public static NetworkMessage CreateUnitOrderAttack(long unitID, long targetID)
        {
            var @params = new Dictionary<string, object>
            {
                { "unit_id", unitID },
                { "target_id", targetID }
            };
            return CreateLogic("unit_order_attack", @params);
        }

        /// <summary>
        /// Create a CastAbility message using server's "cast_ability" action.
        /// Casts an ability on a target unit.
        /// Format: {"action":"cast_ability","params":{"unit_id":N,"ability_id":"...","target_id":N}}
        /// </summary>
        public static NetworkMessage CreateCastAbility(long unitID, string abilityID, long targetID)
        {
            var @params = new Dictionary<string, object>
            {
                { "unit_id", unitID },
                { "ability_id", abilityID },
                { "target_id", targetID }
            };
            return CreateLogic("cast_ability", @params);
        }

        /// <summary>
        /// Create a SetAOI message using server's "set_aoi" action.
        /// Sets the Area of Interest radius for a player (also serves as keep-alive).
        /// Format: {"action":"set_aoi","params":{"player_id":"...","radius":R}}
        /// </summary>
        public static NetworkMessage CreateSetAOI(string playerID, float radius)
        {
            var @params = new Dictionary<string, object>
            {
                { "player_id", playerID },
                { "radius", radius }
            };
            return CreateLogic("set_aoi", @params);
        }

        /// <summary>
        /// Create a Heartbeat ping message.
        /// </summary>
        public static NetworkMessage CreateHeartbeat()
        {
            return NetworkMessage.CreateBroadcast(NetworkMessageType.Heartbeat, new byte[0]);
        }

        /// <summary>
        /// Create a HeartbeatAck pong message.
        /// </summary>
        public static NetworkMessage CreateHeartbeatAck()
        {
            return NetworkMessage.CreateBroadcast(NetworkMessageType.HeartbeatAck, new byte[0]);
        }

        /// <summary>
        /// Create a Disconnect request message.
        /// </summary>
        public static NetworkMessage CreateDisconnect(string reason = "")
        {
            var payload = Encoding.UTF8.GetBytes(reason);
            return NetworkMessage.CreateRequest(NetworkMessageType.Disconnect, payload, GetNextMessageID());
        }

        /// <summary>
        /// Create a Reconnect request message with session token.
        /// </summary>
        public static NetworkMessage CreateReconnect(string sessionToken)
        {
            var payload = Encoding.UTF8.GetBytes(sessionToken);
            return NetworkMessage.CreateRequest(NetworkMessageType.Reconnect, payload, GetNextMessageID());
        }

        /// <summary>
        /// Create an UpdateResource broadcast message.
        /// </summary>
        public static NetworkMessage CreateUpdateResource(string resourceType, float current, float max)
        {
            var payload = Encoding.UTF8.GetBytes($"{resourceType}|{current}|{max}");
            return NetworkMessage.CreateBroadcast(NetworkMessageType.UpdateResource, payload);
        }

        /// <summary>
        /// Create an Error message.
        /// </summary>
        public static NetworkMessage CreateError(string errorMessage)
        {
            var payload = Encoding.UTF8.GetBytes(errorMessage);
            return NetworkMessage.CreateBroadcast(NetworkMessageType.Error, payload);
        }

        /// <summary>
        /// Create a message with custom type and payload.
        /// </summary>
        public static NetworkMessage CreateCustom(NetworkMessageType type, byte[] payload, bool isRequest = false)
        {
            if (isRequest)
            {
                return NetworkMessage.CreateRequest(type, payload, GetNextMessageID());
            }
            else
            {
                return NetworkMessage.CreateBroadcast(type, payload);
            }
        }
    }
}
