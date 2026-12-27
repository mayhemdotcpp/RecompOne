namespace RecompOne.Runtime.Pgxp;

//The position of every block of scenery is rounded to whole units on its own, so blocks that share an edge
//drift apart and shimmer against each other. Vertices of different transforms that land on the same spot of
//the same frame are moved onto the first one of them.
public static class PgxpWeld
{
    private const double Tolerance = 3.0;
    private const double CellSize = 8.0;
    private const int Buckets = 1 << 14;

    private struct Entry
    {
        public double X, Y, Z;
        public int Transform;
        public int Next;
    }

    private static readonly int[] _heads = new int[Buckets];
    private static readonly uint[] _stamps = new uint[Buckets];
    private static Entry[] _entries = new Entry[4096];
    private static int _count;
    private static uint _frame = 1;
    private static bool _drawn;

    //the game projects a whole frame before it draws it
    public static void MarkDrawn()
    {
        _drawn = true;
    }

    public static void Apply(ref double x, ref double y, ref double z, int transform)
    {
        if (_drawn)
        {
            _drawn = false;
            _count = 0;
            _frame++;
        }

        int x0 = Cell(x - Tolerance), x1 = Cell(x + Tolerance);
        int y0 = Cell(y - Tolerance), y1 = Cell(y + Tolerance);
        int z0 = Cell(z - Tolerance), z1 = Cell(z + Tolerance);

        var best = -1;
        var bestDistance = Tolerance;
        for (var cx = x0; cx <= x1; cx++)
        for (var cy = y0; cy <= y1; cy++)
        for (var cz = z0; cz <= z1; cz++)
        {
            var bucket = Bucket(cx, cy, cz);
            if (_stamps[bucket] != _frame) continue;
            for (var i = _heads[bucket]; i >= 0; i = _entries[i].Next)
            {
                ref readonly var entry = ref _entries[i];
                var distance = Math.Max(Math.Abs(entry.X - x), Math.Max(Math.Abs(entry.Y - y), Math.Abs(entry.Z - z)));
                if (distance == 0.0) return;
                if (entry.Transform == transform || distance > bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
        }

        if (best >= 0)
        {
            x = _entries[best].X;
            y = _entries[best].Y;
            z = _entries[best].Z;
            return;
        }

        Add(x, y, z, transform);
    }

    private static void Add(double x, double y, double z, int transform)
    {
        if (_count == _entries.Length) Array.Resize(ref _entries, _count * 2);
        var bucket = Bucket(Cell(x), Cell(y), Cell(z));
        _entries[_count] = new Entry
        {
            X = x, Y = y, Z = z, Transform = transform,
            Next = _stamps[bucket] == _frame ? _heads[bucket] : -1
        };
        _heads[bucket] = _count++;
        _stamps[bucket] = _frame;
    }

    private static int Cell(double value)
    {
        return (int)Math.Floor(value / CellSize);
    }

    private static int Bucket(int x, int y, int z)
    {
        return (int)((uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791) & (Buckets - 1));
    }
}
