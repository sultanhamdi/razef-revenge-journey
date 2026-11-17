namespace Razef.PCG
{
    /// <summary>Binary Space Partitioning tree node representing a rectangular region of the dungeon grid.</summary>
    public class BSPNode
    {
        public int x;
        public int y;
        public int width;
        public int height;

        public BSPNode left;
        public BSPNode right;
        public DungeonRoom room;

        public bool IsLeaf => left == null && right == null;

        public BSPNode(int x, int y, int width, int height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }
}

