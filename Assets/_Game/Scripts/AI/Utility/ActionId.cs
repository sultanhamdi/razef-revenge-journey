namespace Razef.AI
{
    public enum ActionId
    {
        Patrol,
        Search,
        Chase,
        Attack,
        Shoot,
        TakeCover,
        Flee,
        FlankPosition,
        Backstab,
        DragonClaw,
        FireBreath,
        WingGust,
        /// <summary>Go to the tactician's slot (Reserve ring, Support firing spot, Regroup rally point), design doc §7.6.</summary>
        Reposition,
    }
}
