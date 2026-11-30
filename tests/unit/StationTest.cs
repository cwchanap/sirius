using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
namespace Hoshikawa.Tests;

// Hoshikawa Station's inside, flooded as Mio walks it on the same cells the builder lays (World.StationCells), each a cell clear of the
// walls on its floor, up or down the stairs, off the edge of 2F's open well and down any step but up none taller than World.Climb, which
// is out of her jump: leg 1, leg 2 and the platform route are reached with every shortcut shut and nothing past the paid side, the
// underpass stair, the signal cabin, S3, S5 or S12 with them all open; the track bed is left by platform 1's west ramp alone and entered by
// platform 2's west end or that ramp; each shortcut is earned by a long walk and worked from the side the walk comes to last; each walk
// and walk back is the plan's within a tenth; and every place leads back to a Starwell or a door out.
[TestSuite]
public class StationTest
{
    static readonly Dictionary<string,(Vector2 At,int Floor)> Places=new()
    {
        ["Parcels room"]=(new(122,10),World.F1),["Freight office"]=(new(116,22),World.F1),["Freight lift hall"]=(new(108,26),World.B1),["Pump room"]=(new(97,15),World.B1),
        ["Machine room"]=(new(74,15),World.B1),["Baggage tunnel"]=(new(88,28),World.B1),["Gallery east"]=(new(76,5),World.B1),["Mall north alley east"]=(new(100,-6),World.B1),
        ["Mall middle alley east"]=(new(110,-19),World.B1),["Mall south alley"]=(new(80,-32),World.B1),["Mall east alley"]=(new(122,-26),World.B1),["Mall middle alley west"]=(new(20,-19),World.B1),
        ["Mall north alley west"]=(new(40,-6),World.B1),["Gallery west"]=(new(40,5),World.B1),["Boiler room"]=(new(13,15),World.B1),["Coal store"]=(new(13,30),World.B1),
        ["Archive"]=(new(32,28),World.B1),["Station arcade"]=(new(50,15),World.B1),["Waiting room"]=(new(44,10),World.F1),["Concourse"]=(new(70,14),World.F1),
        ["South hall"]=(new(66,-12),World.F1),["Kissaten"]=(new(40,-8),World.F1),["Left luggage"]=(new(92,-6),World.F1),["Post office"]=(new(115,-10),World.F1),
        ["Food hall"]=(new(100,-30),World.F1),["Entrance hall"]=(new(66,-30),World.F1),
        ["Lobby"]=(new(101,27),World.F2),["Lobby corridor"]=(new(116,30.5f),World.F2),["Dormitory"]=(new(116,20),World.F2),["Canteen"]=(new(116,7),World.F2),
        ["South balcony"]=(new(90,3.5f),World.F2),["Catwalk"]=(new(78,16),World.F2),["Departure board top"]=(new(82,15),World.F2),["North corridor"]=(new(78,30.5f),World.F2),
        ["Footbridge"]=(new(78.5f,45),World.F2),["Staff stair"]=(new(102,30),World.F1),["Platform 1 middle"]=(new(62,39),World.F1),["Old car 4"]=(new(70,44.5f),World.F1),
        ["Old car 5"]=(new(90,44.5f),World.F1),["Platform 1 east"]=(new(110,39),World.F1),["Staff crossing"]=(new(127,47),World.F1),["Platform 2"]=(new(40,57),World.F1),
        ["Track bed"]=(new(30,48),World.F1),["Platform 1 west"]=(new(20,39),World.F1),["Platform office"]=(new(25,28),World.F1),["Lockers"]=(new(9,28),World.F1),
        ["West corridor"]=(new(20,17),World.F1),["Crew room"]=(new(25,7.5f),World.F1),["Station master"]=(new(9,7),World.F1),["Station hotel"]=(new(12,-8),World.F1),
        ["Department store"]=(new(30,-25),World.F1),["Derailed car"]=(new(50,44.5f),World.F1),
    };
    // Leg 3's paid side and ticket office, the west stair's landing behind S12, the old line past S5 and the rail gate, track 3 and the track
    // bed east of the staff crossing.
    static readonly (Vector2 At,int Floor)[] Beyond={(new(70,30),World.F1),(new(90,30),World.F1),(new(34,24),World.F1),(new(-13,44.5f),World.F1),(new(-13,50),World.F1),
        (new(60,65),World.F1),(new(140,47),World.F1)};
    static readonly (Vector2 At,int Floor) Start=(World.StationExits.Single(e=>e.Name=="PARCELS DOOR").Landing,World.F1),Well=(World.MachineWell,World.B1),
        Lobby=(World.LobbyWell,World.F2),Platform=(World.PlatformWell,World.F1),Concourse=(new(66,2),World.F1),RampTop=(new(25,39),World.F1),
        FootbridgeTop=(new(76.2f,39),World.F2),CarEastDoor=(new(59.4f,42.3f),World.F1);
    const int Floors=World.StationFloors;
    static readonly float Apex=Player.JumpVelocity*Player.JumpVelocity/(2*Player.Gravity);
    static byte Kind(int f,int i,int j)=>World.StationCells[f][i,j];
    static float Level(int f,int i,int j)=>World.StationLevels[f][i,j];
    static bool In(int i,int j)=>i>=0&&j>=0&&i<World.StationW&&j<World.StationD;
    static bool Outside(int i,int j)=>!World.StationBuilding.HasPoint(World.StationCellMiddle(i,j));
    // The cells Mio can stand in, with the named doors open: floor, a stair's well and ramp, the open well's edge and the leaves of open
    // doors, each with its four neighbours so, a cell's margin standing for her own girth.
    static bool[,,] Clear(params string[] open)
    {
        var leaf=new bool[Floors,World.StationW,World.StationD];
        foreach(var d in World.StationDoors.Where(d=>open.Contains(d.Name)))foreach(var r in d.Leaves)
        {var (i0,j0,i1,j1)=World.Cells(r);for(int i=i0;i<i1;i++)for(int j=j0;j<j1;j++)leaf[d.Floor-World.B1,i,j]=true;}
        bool Raw(int f,int i,int j)=>In(i,j)&&(Kind(f,i,j) is World.Open or World.Hole or World.Ramp or World.Drop||Kind(f,i,j)==World.Leaf&&leaf[f,i,j]);
        var clear=new bool[Floors,World.StationW,World.StationD];
        for(int f=0;f<Floors;f++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)clear[f,i,j]=Raw(f,i,j)&&Raw(f,i-1,j)&&Raw(f,i+1,j)&&Raw(f,i,j-1)&&Raw(f,i,j+1);
        return clear;
    }
    // Each stair's climb over and above its well's length, counted once as she steps between its floors.
    static readonly float[,] Pitch=StairPitch();
    static float[,] StairPitch()
    {
        var p=new float[World.StationW,World.StationD];
        foreach(var s in World.StationStairs)
        {
            float run=s.Foot.DistanceTo(s.Top),extra=MathF.Sqrt(run*run+World.Storey*World.Storey)-run;var (i0,j0,i1,j1)=World.Cells(World.StairWell(s));
            for(int i=i0;i<i1;i++)for(int j=j0;j<j1;j++)p[i,j]=extra;
        }
        return p;
    }
    // Where she can go from a cell: falling from the open well's edge to the floor under it, else eight ways on her floor down any step and
    // up one no taller than Climb, and up or down a stair at its well.
    static IEnumerable<(int F,int I,int J,float Cost)> Moves(bool[,,] clear,int f,int i,int j)
    {
        if(Kind(f,i,j)==World.Drop){if(f>0&&clear[f-1,i,j])yield return (f-1,i,j,0);yield break;}
        float c=World.StationCell,diagonal=c*MathF.Sqrt(2);
        bool Ok(int a,int b)=>In(a,b)&&clear[f,a,b]&&Level(f,a,b)-Level(f,i,j)<=World.Climb;
        for(int di=-1;di<=1;di++)for(int dj=-1;dj<=1;dj++)
            if((di|dj)!=0&&Ok(i+di,j+dj)&&(di==0||dj==0||Ok(i+di,j)&&Ok(i,j+dj)))yield return (f,i+di,j+dj,di!=0&&dj!=0?diagonal:c);
        if(Kind(f,i,j)==World.Hole&&f>0&&clear[f-1,i,j])yield return (f-1,i,j,Pitch[i,j]);
        if(Kind(f,i,j)==World.Ramp&&f<Floors-1&&clear[f+1,i,j])yield return (f+1,i,j,Pitch[i,j]);
    }
    // Walk lengths in metres from a start over the clear cells.
    static float[,,] Walk((Vector2 At,int Floor) from,params string[] open)=>Walk(from,null,Clear(open));
    static float[,,] Walk((Vector2 At,int Floor) from,(Vector2 At,int Floor)? to,bool[,,] clear)
    {
        var d=new float[Floors,World.StationW,World.StationD];var end=to is {} t?(t.Floor-World.B1,World.StationCellAt(t.At)):default;
        for(int f=0;f<Floors;f++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)d[f,i,j]=float.PositiveInfinity;
        var s=World.StationCellAt(from.At);var queue=new PriorityQueue<(int F,int I,int J),float>();int f0=from.Floor-World.B1;d[f0,s.X,s.Y]=0;queue.Enqueue((f0,s.X,s.Y),0);
        while(queue.TryDequeue(out var p,out float at))
        {
            if(at>d[p.F,p.I,p.J])continue;
            if(to!=null&&p.F==end.Item1&&p.I==end.Item2.X&&p.J==end.Item2.Y)break;
            foreach(var (f,i,j,cost) in Moves(clear,p.F,p.I,p.J))if(at+cost<d[f,i,j]){d[f,i,j]=at+cost;queue.Enqueue((f,i,j),at+cost);}
        }
        return d;
    }
    static float At(float[,,] d,(Vector2 At,int Floor) p){var c=World.StationCellAt(p.At);return d[p.Floor-World.B1,c.X,c.Y];}
    static float At(float[,,] d,string place)=>At(d,Places[place]);
    static (Vector2,int) Side(string door,bool from){var d=World.StationDoors.Single(x=>x.Name==door);return (from?d.From:d.To,d.Floor);}
    // The plan's own way through its turning points, each hop the shortest walk between them.
    static float Route(string[] open,params (float X,float Z)[] points)
    {
        var clear=Clear(open);float sum=0;
        for(int k=1;k<points.Length;k++){(Vector2,int) a=(new(points[k-1].X,points[k-1].Z),World.F1),b=(new(points[k].X,points[k].Z),World.F1);sum+=At(Walk(a,b,clear),b);}
        return sum;
    }
    // Platform 2's west end down to the track bed and up the ramp, and the west branch round the west wing's rooms, the hotel and the
    // store's three aisles to S7, as the plan draws them.
    static readonly (float,float)[] Down={(18,56.5f),(12,52),(2,48),(-1,43.2f),(-6,42.8f),(-8,40),(-2,39),(25,39)};
    static readonly (float,float)[] West={(25,39),(25,35),(25,28),(17,28.5f),(9,28.5f),(9,21),(9,17),(25,17),(25,14),(25,7.5f),(17,7.5f),(9,7.5f),(8,0),(8,-8),(18,-10),(18,-19),
        (48,-19),(48,-25),(6,-25),(6,-32.5f),(50,-32.5f),(50.8f,-30)};
    static void Near(float walk,float plan,string what)=>AssertThat(walk).OverrideFailureMessage($"{what} is {walk:F0} m against the plan's {plan}").IsBetween(plan*.9f,plan*1.1f);
    static readonly string[] LegOne={"Steel plate","Parcels counter","Main doors"};
    [TestCase]
    public void TheWholeInsideIsWalkedWithEveryShortcutShut()
    {
        var d=Walk(Start);
        AssertThat(Places.Keys.Where(p=>float.IsInfinity(At(d,p)))).IsEmpty();
        AssertThat(Beyond.Where(p=>!float.IsInfinity(At(d,p)))).IsEmpty();
        // The first walk, in at the parcels door, round B1 and the mall, up through the waiting room and the south wing to the main doors:
        // the plan's 631 m route looks into every room on the way, so the shortest way, cutting its corners, is most of it.
        float leg=At(d,Side("Main doors",true));AssertThat(leg).OverrideFailureMessage($"leg 1's shortest walk is {leg:F0} m against the plan's 631").IsBetween(480,631);
    }
    [TestCase]
    public void NothingPastTheOldLineTheUnderpassOrTheDoorsShutFromThisSide()
    {
        var d=Walk(Start,World.StationDoors.Where(x=>x.Name is not ("Staff gate" or "Staff stair door")).Select(x=>x.Name).ToArray());
        AssertThat(Beyond.Where(p=>!float.IsInfinity(At(d,p)))).IsEmpty();
        foreach(var name in new[]{"Staff gate","Staff stair door"})
        {
            AssertThat(float.IsInfinity(At(d,Side(name,true)))).OverrideFailureMessage($"{name}'s far side, where it opens, is reached").IsTrue();
            AssertThat(float.IsInfinity(At(d,Side(name,false)))).OverrideFailureMessage($"{name} is not on legs 1 and 2").IsFalse();
        }
    }
    // Leg 2 up the grand stair from the concourse, round 2F's east half, over the footbridge and down to platform 1, through the old car
    // past the fallen canopy to S6 and over the staff crossing to Platform 2's Starwell; then the platform route, down off platform 2's
    // west end, along the track bed and up the ramp, round the west wing, the hotel and the store to S7, and the east branch through the
    // derailed car back to the footbridge stair. The plan counts six metres for each change of floor; the flood counts each stair's pitch.
    [TestCase]
    public void LegTwoAndThePlatformRouteAreThePlansLength()
    {
        var fromConcourse=Walk(Concourse,LegOne);
        Near(At(fromConcourse,Lobby),56,"the concourse to the Lobby's Starwell");
        Near(At(fromConcourse,Platform),369,"leg 2");
        var fromPlatform=Walk(Platform,LegOne);var fromRamp=Walk(RampTop,LegOne);
        float down=At(fromPlatform,RampTop),west=Route(LegOne,West),east=At(fromRamp,FootbridgeTop);
        Near(down,65,"down to platform 1's west end");Near(west,248,"the west branch to S7");Near(east,56,"the east branch to the footbridge");
        Near(down+west+east,369,"the platform route");
        // The west branch's rooms are small, so its shortest walk cuts the plan's corners by more than a tenth, but by no shortcut.
        float shortest=At(fromRamp,Side("Department store door",true));AssertThat(shortest).OverrideFailureMessage($"the west branch's shortest walk is {shortest:F0} m").IsGreater(west*.8f);
    }
    // After a defeat Mio walks back from the Starwell she rested at: from the Lobby's, the whole of leg 2 to S6 until it opens, and the
    // way over the crossing to Platform 2's after; from Platform 2's, down to platform 1, the west branch to S7 until it opens and the
    // east branch's first part to the derailed car, whose last stretch, past it, lies nearer the Lobby's once S6 is open.
    [TestCase]
    public void TheWalksBackAreThePlans()
    {
        Near(At(Walk(Lobby,LegOne),Side("Platform 1 shutter",true)),167,"the Lobby's Starwell to S6 with it shut");
        var lobby=Walk(Lobby,LegOne.Append("Platform 1 shutter").ToArray());
        Near(At(Walk((new(100,39.5f),World.F1),LegOne.Append("Platform 1 shutter").ToArray()),Lobby),24,"platform 1 by S6 back up to the Lobby's Starwell");
        Near(At(lobby,Platform),168,"the Lobby's Starwell to Platform 2's with S6 open");
        Near(At(lobby,CarEastDoor),69,"the Lobby's Starwell to the derailed car's east door with S6 open");
        var platform=Walk(Platform,LegOne);float s7=Route(LegOne,Down)+Route(LegOne,West);
        Near(s7,314,"Platform 2's Starwell to S7 with it shut");AssertThat(At(platform,Side("Department store door",true))).IsGreater(s7*.8f);
        Near(At(platform,CarEastDoor),103,"Platform 2's Starwell to the derailed car's east door");
        // Once S7 is open the store is a short walk in from the main doors, the Forecourt's Starwell a few steps outside them.
        var doors=World.StationExits.Single(e=>e.After=="Main doors");var forecourt=World.SavePoints.Single(s=>s.Place=="Forecourt").At;
        Near(forecourt.DistanceTo(doors.Out)+At(Walk((doors.Landing,doors.Floor),LegOne.Append("Department store door").ToArray()),Side("Department store door",true)),34,
            "the Forecourt's Starwell to the store with S7 open");
    }
    // Each shortcut joins two places a long walk apart, and the walk from the Machine room reaches its other side first.
    [TestCase("Steel plate",150)]
    [TestCase("Parcels counter",250)]
    [TestCase("Main doors",45)]
    [TestCase("Platform 1 shutter",140)]
    [TestCase("Department store door",400)]
    public void EachShortcutIsEarnedAndWorkedFromTheFarSide(string door,float saves)
    {
        var shut=Walk(Side(door,false));float around=At(shut,Side(door,true));
        AssertThat(around).OverrideFailureMessage($"{door}: {around:F0} m round with it shut").IsGreater(saves);
        var (to,_)=Side(door,false);var (from,_)=Side(door,true);AssertThat(At(Walk(Side(door,false),door),Side(door,true))).IsLess(to.DistanceTo(from)+3);
        var fromWell=Walk(Well);AssertThat(At(fromWell,Side(door,false))).IsLess(At(fromWell,Side(door,true)));
    }
    // The track bed's rules: down on to it only off platform 2's west end or platform 1's west ramp, and off it only up that ramp.
    [TestCase]
    public void TheTrackBedIsLeftByTheRampAlone()
    {
        AssertThat(Apex).IsLess(World.Climb);AssertThat(World.Climb).IsLess(World.BedDepth);
        var clear=Clear(World.StationDoors.Select(d=>d.Name).ToArray());int f=World.F1-World.B1;
        var ramp=new Rect2(-8,36,4,6);var down=new[]{ramp,new Rect2(8,52,8,10.4f)};var broken=new List<string>();
        for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)
        {
            if(!clear[f,i,j]||!Outside(i,j))continue;
            bool bed=Level(f,i,j)<-1;var a=World.StationCellMiddle(i,j);
            foreach(var (g,x,y,_) in Moves(clear,f,i,j))
            {
                if(g!=f||Level(f,x,y)<-1==bed)continue;var b=World.StationCellMiddle(x,y);
                if(bed&&!ramp.HasPoint(b)||!bed&&!down.Any(r=>r.HasPoint(a)))broken.Add($"{a} to {b}");
            }
        }
        AssertThat(broken.Count).OverrideFailureMessage(string.Join("; ",broken.Take(8))).IsEqual(0);
    }
    // Nothing outside is jumped on to: no block, car roof or fallen canopy is low enough over a floor she stands on, near enough, for a
    // running jump to land her on it, and 2F's railings over the well are out of her jump too.
    [TestCase]
    public void NothingOutsideIsJumpedOnto()
    {
        AssertThat(World.Railing).IsGreater(Apex);
        var clear=Clear(World.StationDoors.Select(d=>d.Name).ToArray());int f=World.F1-World.B1;
        var tops=World.StationBlocks.Where(b=>b.Floor==World.F1&&!World.StationBuilding.Encloses(b.Area)&&b.Name!="Old track trolley").Select(b=>(b.Name,b.Area,Top:World.StationTop(b.Floor,b.Area,b.Tall)))
            .Concat(World.StationCars.Select(c=>(c.Name,Area:new Rect2(c.X0,World.CarSouth,c.X1-c.X0,World.CarNorth-World.CarSouth),Top:Math.Min(c.West,c.East)+World.CarTop))).ToArray();
        var under=new List<string>();
        for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)
        {
            if(!clear[f,i,j]||!Outside(i,j))continue;var at=World.StationCellMiddle(i,j);
            foreach(var (name,area,top) in tops)
            {
                float h=top-Level(f,i,j);if(area.HasPoint(at)||h>Apex)continue;
                // She is above the top from her take-off until she falls back through it, carried at a run the whole while.
                float air=(Player.JumpVelocity+MathF.Sqrt(Player.JumpVelocity*Player.JumpVelocity-2*Player.Gravity*Math.Max(h,0)))/Player.Gravity;
                if(area.Grow(Player.RunSpeed*air+.3f).HasPoint(at))under.Add($"{name} from {at}");
            }
        }
        // The trolley is the one top she can jump on to, from the ramp's top: from it nothing else is in a running jump's reach, so it
        // takes her nowhere the ramp does not, and never over the old line's gates into the dead end past them.
        var trolley=World.StationBlocks.Single(b=>b.Name=="Old track trolley");float deck=World.StationTop(trolley.Floor,trolley.Area,trolley.Tall);
        foreach(var (name,area,top) in tops)
        {
            float h=top-deck;if(h>Apex)continue;
            float air=(Player.JumpVelocity+MathF.Sqrt(Player.JumpVelocity*Player.JumpVelocity-2*Player.Gravity*Math.Max(h,0)))/Player.Gravity;
            if(area.Grow(Player.RunSpeed*air+.3f).Intersects(trolley.Area))under.Add($"{name} from the trolley ({h:F2} m up)");
        }
        var jumped=under.Distinct().ToList();AssertThat(jumped.Count).OverrideFailureMessage(string.Join("; ",jumped.Take(8))).IsEqual(0);
    }
    [TestCase]
    public void EveryPlaceLeadsBackToAStarwellOrADoorOut()
    {
        var shortcuts=new[]{"Steel plate","Parcels counter","Main doors","Platform 1 shutter","Department store door"};
        for(int n=0;n<=shortcuts.Length;n++)
        {
            var open=shortcuts[..n];var clear=Clear(open);var reached=Walk(Start,open);
            var homes=new List<(Vector2,int)>{Well,Lobby,Platform,Start};if(open.Contains("Main doors"))homes.Add((World.StationExits.Single(e=>e.After=="Main doors").Landing,World.F1));
            // Back from the homes over every move turned round.
            var back=new bool[Floors,World.StationW,World.StationD];var queue=new Queue<(int,int,int)>();
            foreach(var h in homes){var c=World.StationCellAt(h.Item1);back[h.Item2-World.B1,c.X,c.Y]=true;queue.Enqueue((h.Item2-World.B1,c.X,c.Y));}
            var into=new Dictionary<(int,int,int),List<(int,int,int)>>();
            for(int f=0;f<Floors;f++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)
                if(!float.IsInfinity(reached[f,i,j]))foreach(var (g,x,y,_) in Moves(clear,f,i,j)){if(!into.TryGetValue((g,x,y),out var l))into[(g,x,y)]=l=new();l.Add((f,i,j));}
            while(queue.TryDequeue(out var p))if(into.TryGetValue(p,out var from))foreach(var q in from)if(!back[q.Item1,q.Item2,q.Item3]){back[q.Item1,q.Item2,q.Item3]=true;queue.Enqueue(q);}
            int stranded=0;for(int f=0;f<Floors;f++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)if(!float.IsInfinity(reached[f,i,j])&&!back[f,i,j]&&Kind(f,i,j)!=World.Drop)stranded++;
            AssertThat(stranded).OverrideFailureMessage($"{stranded} cells with {string.Join(", ",open)} open lead back to no Starwell").IsEqual(0);
        }
    }
    // Every robot, pickup, load, sign, shelf, door side and Starwell stands where Mio can.
    [TestCase]
    public void WhatStandsInsideStandsOnItsFloors()
    {
        var clear=Clear(World.StationDoors.Select(d=>d.Name).ToArray());
        bool On(Vector2 at,int floor){var c=World.StationCellAt(at);return clear[floor-World.B1,c.X,c.Y]&&World.StationCells[floor-World.B1][c.X,c.Y]!=World.Drop;}
        var things=World.InsideRobots.Select(r=>($"{r.Kind} at {r.At}",r.At,r.Floor)).Concat(World.StationPickups.Select(p=>($"{p.Item} at {p.At}",p.At,p.Floor)))
            .Concat(World.InsideLoads.SelectMany(l=>new[]{(l.Name,l.From,l.Floor),(l.Name,l.To,l.Floor)})).Concat(World.StationSigns.Select(s=>(s.Text,s.At,s.Floor)))
            .Concat(World.StationDoors.SelectMany(d=>new[]{(d.Name,d.From,d.Floor),(d.Name,d.To,d.Floor)})).Concat(World.StationExits.SelectMany(e=>new[]{(e.Name,e.At,e.Floor),(e.Name,e.Landing,e.Floor)}))
            .Concat(World.StoreShelves.SelectMany(s=>new[]{(s.Name,s.Foot,World.F1),(s.Name,s.Foot+s.Toward*World.ShelfTall,World.F1),(s.Name,s.Foot-s.Toward*World.ShelfDeep/2,World.F1)}))
            .Concat(new[]{("Machine room well",World.MachineWell,World.B1),("Lobby well",World.LobbyWell,World.F2),("Platform 2 well",World.PlatformWell,World.F1)}.Select(w=>(w.Item1,w.Item2+new Vector2(0,-2),w.Item3)))
            .Append(("Grand stair foot",World.GrandStairFoot,World.F1)).Append(("Underpass bars",World.UnderpassBars,World.F1));
        var off=things.Where(t=>!On(t.Item2,t.Item3)).Select(t=>$"{t.Item1} {t.Item2}").ToList();AssertThat(off.Count).OverrideFailureMessage(string.Join("; ",off)).IsEqual(0);
        var robots=World.InsideRobots;
        AssertThat(robots.Length).IsEqual(63);AssertThat(robots.Count(r=>r.Floor==World.B1)).IsEqual(23);AssertThat(robots.Count(r=>r.Floor==World.F2)).IsEqual(7);
        AssertThat(robots.Count(r=>r.Kind=="patrol")).IsEqual(11);AssertThat(robots.Count(r=>r.Kind=="scout")).IsEqual(36);AssertThat(robots.Count(r=>r.Sleeps!=null)).IsEqual(17);
        AssertThat(robots.Count(r=>r.Kind=="drone")).IsEqual(16);AssertThat(robots.Where(r=>r.Sleeps!=null).All(r=>r.Kind=="scout")).IsTrue();
        // Coming in at a door or back at a Starwell never wakes a sleeper: none lies within its waking reach of a landing or a well.
        var arrivals=World.StationExits.Select(e=>(e.Landing,e.Floor)).Concat(new[]{(World.MachineWell,World.B1),(World.LobbyWell,World.F2),(World.PlatformWell,World.F1)});
        var woken=robots.Where(r=>r.Sleeps!=null&&arrivals.Any(a=>a.Item2==r.Floor&&a.Item1.DistanceTo(r.At)<Enemy.WakeReach)).Select(r=>r.At.ToString()).ToList();
        AssertThat(woken.Count).OverrideFailureMessage(string.Join("; ",woken)).IsEqual(0);
        AssertThat(World.StationPickups.Count(p=>p.Item=="pouch")).IsEqual(3);AssertThat(World.StationPickups.Count(p=>p.Item=="cell")).IsEqual(10);
        foreach(var (place,at,floor) in new[]{("Machine room",World.MachineWell,World.B1),("Lobby",World.LobbyWell,World.F2),("Platform 2",World.PlatformWell,World.F1)})
        {var p=World.StationPoint(at,floor);AssertThat(World.SavePoints.Single(s=>s.Place==place)).IsEqual((place,new Vector2(p.X,p.Z),(float?)p.Y));}
    }
    [TestCase("ja")]
    [TestCase("zh_TW")]
    public void ItsWordsAreTranslated(string lang)
    {
        var ui=Localization.ParseStrings(File.ReadAllText(Repo.Path($"assets/dialogue/ui.{lang}.json")));
        var words=World.StationSigns.Select(s=>s.Text).Concat(World.StationExits.Select(e=>e.Name)).Concat(World.StationDoors.Select(d=>d.Kind.ToUpperInvariant())).Append(World.StationName.ToUpperInvariant());
        AssertThat(words.Where(w=>!ui.ContainsKey(w))).IsEmpty();
    }
}
