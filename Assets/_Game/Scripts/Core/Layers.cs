namespace Razef.Core
{
    /// <summary>Project physics layers (ProjectSettings/TagManager.asset).</summary>
    public static class Layers
    {
        public const int Player = 6;
        public const int Enemy = 7;
        public const int Obstacle = 8;
        public const int Projectile = 9;
        public const int Default = 0;

        public static int Mask(params int[] layers)
        {
            int mask = 0;
            foreach (int layer in layers) mask |= 1 << layer;
            return mask;
        }
    }
}
