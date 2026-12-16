namespace NightmareRooms.Core;

// Fixed integer algorithm: identical seeds do not depend on process hashes or load order.
public sealed class SeedRandom
{
    private uint state;
    public SeedRandom(uint seed) => state = seed == 0 ? 0xA341316Cu : seed;
    public uint Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
    public int Int(int count) => count > 0 ? (int)(Next() % (uint)count) : throw new ArgumentOutOfRangeException(nameof(count));
    public float Unit() => (Next() >> 8) / 16777216f;
    public static uint Derive(int seed, int id, uint stream) { unchecked { uint x=(uint)seed ^ ((uint)id*0x9E3779B9u) ^ stream; x^=x>>16; x*=0x85EBCA6Bu; x^=x>>13; x*=0xC2B2AE35u; return x^(x>>16); } }
}
public readonly record struct Cell(int X, int Z)
{
    public static readonly Cell[] Directions = [new(0,-1),new(1,0),new(0,1),new(-1,0)];
    public static Cell operator +(Cell a, Cell b) => new(a.X+b.X,a.Z+b.Z);
    public static Cell operator -(Cell a, Cell b) => new(a.X-b.X,a.Z-b.Z);
    public int Manhattan(Cell b) => Math.Abs(X-b.X)+Math.Abs(Z-b.Z);
}
public enum RoomKind { Entrance, Corridor, Bedroom, Storage, Dining, Study, Cellar, Escape }
public sealed record Room(int Id, Cell Cell, int Number, RoomKind Kind, float Width, float Depth, uint DecorSeed)
{
    public bool IsMain => Number > 0;
    public bool Safe => Number is >0 and <=3 || Kind == RoomKind.Escape;
}
public sealed record Passage(int Id, int A, int B)
{
    public int Other(int room) => room == A ? B : room == B ? A : throw new ArgumentException("Room is not an endpoint");
}
public sealed class Mansion
{
    public const int Version = 2;
    public const float Pitch = 16;
    public const float DoorWidth = 3.2f;
    public required int Seed { get; init; }
    public required List<Room> Rooms { get; init; }
    public required List<Passage> Passages { get; init; }
    public bool UsedFallback { get; init; }
    public IEnumerable<Passage> Exits(int id) => Passages.Where(p => p.A==id || p.B==id);
    public int ExitId => Rooms.Single(r => r.Kind==RoomKind.Escape).Id;
    public List<int> Route(int from, int to)
    {
        if (from<0 || to<0 || from>=Rooms.Count || to>=Rooms.Count) return [];
        Queue<int> q=new(); Dictionary<int,int> parent=new() { [from]=-1 }; q.Enqueue(from);
        while (q.TryDequeue(out int at))
        {
            if(at==to) { List<int> result=[]; for(int n=to;n!=-1;n=parent[n]) result.Add(n); result.Reverse(); return result; }
            foreach(var edge in Exits(at).OrderBy(p=>p.Id)) { int n=edge.Other(at); if(parent.TryAdd(n,at)) q.Enqueue(n); }
        }
        return [];
    }
    public HashSet<int> Nearby(int room, int radius)
    {
        HashSet<int> result=[room]; List<int> frontier=[room];
        for(int depth=0;depth<radius;depth++) { List<int> next=[]; foreach(int at in frontier) foreach(var e in Exits(at)) if(result.Add(e.Other(at))) next.Add(e.Other(at)); frontier=next; }
        return result;
    }
    public HashSet<int> ResidentSet(int player, int? monster)
    {
        var result=Nearby(player,1);
        if(monster.HasValue) result.UnionWith(Nearby(monster.Value,1));
        return result;
    }
    public string Fingerprint() => string.Join(";",Rooms.Select(r=>$"{r.Id}:{r.Cell.X},{r.Cell.Z}:{r.Number}:{r.Kind}:{r.Width},{r.Depth}:{r.DecorSeed}"))+"|"+string.Join(";",Passages.Select(p=>$"{p.A}>{p.B}"));
    public List<string> Validate()
    {
        List<string> errors=[];
        if(Rooms.Count==0) return ["No rooms"];
        if(Rooms.Select(r=>r.Cell).Distinct().Count()!=Rooms.Count) errors.Add("Overlapping cells");
        if(Rooms.Where((r,i)=>r.Id!=i).Any()) errors.Add("Noncontiguous IDs");
        if(Rooms.Count(r=>r.Kind==RoomKind.Escape)!=1) errors.Add("Need one exit");
        foreach(var r in Rooms) { if(r.Width<8 || r.Depth<8 || r.Width>14 || r.Depth>14) errors.Add("Unsafe footprint"); if(Route(0,r.Id).Count==0) errors.Add("Unreachable room"); }
        if(Passages.Select(p=>(Math.Min(p.A,p.B),Math.Max(p.A,p.B))).Distinct().Count()!=Passages.Count) errors.Add("Duplicate passage");
        foreach(var p in Passages) if(p.A<0 || p.B<0 || p.A>=Rooms.Count || p.B>=Rooms.Count || Rooms[p.A].Cell.Manhattan(Rooms[p.B].Cell)!=1) errors.Add("Invalid passage");
        return errors;
    }
}
public static class MansionGenerator
{
    public static Mansion Generate(int seed, int mainRooms=10, int branches=2, int attempts=64)
    {
        if(mainRooms<5 || mainRooms>100 || branches<0 || branches>6 || attempts<0 || attempts>256) throw new ArgumentOutOfRangeException("Invalid generation bounds");
        var rng=new SeedRandom(SeedRandom.Derive(seed,0,1)); List<Cell> path=[]; bool fallback=true;
        for(int attempt=0;attempt<attempts;attempt++)
        {
            path=[new(0,0)]; HashSet<Cell> used=[path[0]];
            while(path.Count<mainRooms)
            {
                var options=Cell.Directions.Select(d=>path[^1]+d).Where(c=>!used.Contains(c)).ToList();
                if(options.Count==0) break;
                var chosen=options[rng.Int(options.Count)]; path.Add(chosen); used.Add(chosen);
            }
            if(path.Count==mainRooms) { fallback=false; break; }
        }
        if(fallback) path=Enumerable.Range(0,mainRooms).Select(i=>new Cell(0,-i)).ToList();
        List<Room> rooms=[]; List<Passage> edges=[]; HashSet<Cell> occupied=[..path];
        Room Make(int id,Cell cell,int number)
        {
            var d=new SeedRandom(SeedRandom.Derive(seed,id,2));
            RoomKind kind=number==1?RoomKind.Entrance:number==mainRooms?RoomKind.Escape:(RoomKind)(1+d.Int(6));
            // Cycle the first six interiors to guarantee every archetype on a full run.
            if(number>=2 && number<=7 && mainRooms>=8) kind=(RoomKind)(number-1);
            return new(id,cell,number,kind,10+2*d.Int(3),10+2*d.Int(3),SeedRandom.Derive(seed,id,3));
        }
        for(int i=0;i<path.Count;i++) { rooms.Add(Make(i,path[i],i+1)); if(i>0) edges.Add(new(edges.Count,i-1,i)); }
        for(int k=0;k<branches;k++)
        {
            var options=new List<(int Parent,Cell Cell)>();
            for(int i=2;i<mainRooms-1;i++) if(edges.Count(e=>e.A==i || e.B==i)<3)
                foreach(var dir in Cell.Directions) if(!occupied.Contains(path[i]+dir)) options.Add((i,path[i]+dir));
            if(options.Count==0) break;
            var pick=options[rng.Int(options.Count)]; int id=rooms.Count; occupied.Add(pick.Cell); rooms.Add(Make(id,pick.Cell,0)); edges.Add(new(edges.Count,pick.Parent,id));
        }
        var mansion=new Mansion { Seed=seed, Rooms=rooms, Passages=edges, UsedFallback=fallback };
        var problems=mansion.Validate(); if(problems.Count>0) throw new InvalidOperationException(string.Join(",",problems));
        return mansion;
    }
}
