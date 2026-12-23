using System;
using UnityEngine;

namespace Seyren.System.Networking
{
    /// <summary>
    /// Request to cast an ability on the server.
    /// </summary>
    public class CastAbilityRequest : RequestMessage<CastAbilityRequest.Payload>
    {
        public struct Payload
        {
            /// <summary>ID of the player/unit casting the ability.</summary>
            public int CasterId { get; set; }

            /// <summary>Ability identifier (string ID).</summary>
            public string AbilityId { get; set; }

            /// <summary>Target unit ID (or -1 if no target).</summary>
            public int TargetId { get; set; }

            /// <summary>Target location for AOE abilities (or Vector3.zero if no location).</summary>
            public Vector3 TargetLocation { get; set; }

            /// <summary>Ability level/rank.</summary>
            public int Level { get; set; }

            public Payload(int casterId, string abilityId, int targetId = -1, Vector3 targetLocation = default, int level = 1)
            {
                CasterId = casterId;
                AbilityId = abilityId;
                TargetId = targetId;
                TargetLocation = targetLocation;
                Level = level;
            }
        }

        public CastAbilityRequest(uint requestId, Payload payload)
            : base(requestId, payload)
        {
        }

        public CastAbilityRequest(uint requestId, int casterId, string abilityId, int targetId = -1, Vector3 targetLocation = default, int level = 1)
            : base(requestId, new Payload(casterId, abilityId, targetId, targetLocation, level))
        {
        }
    }

    /// <summary>
    /// Server response to a CastAbilityRequest.
    /// </summary>
    public class CastAbilityResponse : ResponseMessage<CastAbilityResponse.Payload>
    {
        public struct Payload
        {
            /// <summary>Whether the cast was accepted (true) or rejected (false).</summary>
            public bool Accepted { get; set; }

            /// <summary>Remaining cooldown on ability (in seconds).</summary>
            public float RemainingCooldown { get; set; }

            /// <summary>ID of the damage instance created (if cast was accepted); 0 if rejected.</summary>
            public int DamageInstanceId { get; set; }

            /// <summary>Calculated damage amount (if applicable).</summary>
            public float DamageAmount { get; set; }

            public Payload(bool accepted, float remainingCooldown = 0f, int damageInstanceId = 0, float damageAmount = 0f)
            {
                Accepted = accepted;
                RemainingCooldown = remainingCooldown;
                DamageInstanceId = damageInstanceId;
                DamageAmount = damageAmount;
            }
        }

        public CastAbilityResponse(uint requestId, Payload payload, ResponseErrorCode errorCode = ResponseErrorCode.Success, string errorMessage = "")
            : base(requestId, payload, errorCode, errorMessage)
        {
        }

        public CastAbilityResponse(uint requestId, bool accepted, float remainingCooldown = 0f, int damageInstanceId = 0, float damageAmount = 0f)
            : base(requestId, new Payload(accepted, remainingCooldown, damageInstanceId, damageAmount), ResponseErrorCode.Success, "")
        {
        }
    }
}
