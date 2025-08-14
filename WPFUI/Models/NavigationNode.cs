namespace WPFUI.Models
{
    public class NavigationNode
    {
        public int X { get; set; }
        public int Y { get; set; }
        public float GCost { get; set; } = float.MaxValue;
        public float HCost { get; set; } = 0f;
        public float FCost => GCost + HCost;
        public NavigationNode? Parent { get; set; }
        public bool IsWalkable { get; set; } = true;
        public bool IsOccupied { get; set; } = false;

        public NavigationNode(int x, int y, bool walkable = true)
        {
            X = x;
            Y = y;
            IsWalkable = walkable;
        }

        public void Reset()
        {
            GCost = float.MaxValue;
            HCost = 0f;
            Parent = null;
        }

        public override bool Equals(object? obj)
        {
            return obj is NavigationNode node && X == node.X && Y == node.Y;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }
    }
}
