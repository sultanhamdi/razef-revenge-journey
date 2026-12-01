using UnityEngine;

namespace Razef.AI
{
    /// <summary>Moves to the squad tactician's slot and faces the player (design doc §7.6): a Reserve waits on the
    /// outer ring, a Support Shooter walks to a firing spot beside the Anchor, a Regrouping member falls back to the
    /// rally point. The slot follows the player, so it is re-read every 0.4 s.</summary>
    public sealed class RepositionState : EnemyState
    {
        const float RepathInterval = 0.4f;

        float repathLeft;

        public RepositionState(EnemyBrain brain) : base(brain) { }

        public override string Label => Brain.LastContext.Role switch
        {
            SquadRole.Reserve => "RESERVE",
            SquadRole.Regroup => "REGROUP",
            _ => "REPOSITION",
        };

        public override string Target => "Squad Slot";

        public override void Enter() => repathLeft = 0f;

        public override void Tick(float dt)
        {
            var c = Brain.LastContext;
            repathLeft -= dt;
            if (repathLeft <= 0f)
            {
                repathLeft = RepathInterval;
                if (c.HasSlot) Motor.MoveTo(c.Slot);
            }
            // Keep eyes on the player while waiting (Regroup runs with its back turned until it arrives).
            if (c.Role != SquadRole.Regroup || Motor.HasArrived(0.6f)) Motor.Face(PlayerPosition);
        }
    }
}
