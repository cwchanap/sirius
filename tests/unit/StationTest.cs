using GdUnit4;
using Godot;
using static GdUnit4.Assertions;
namespace Hoshikawa.Tests;

// Hoshikawa Station's inside, flooded as Mio walks it on the same cells the builder lays (World.StationCells), each a cell clear of the
// walls on its floor, up or down the stairs and S4, off the edge of 2F's open well, its hole or a rotten floor, and down any step but up
// none taller than World.Climb, which is out of her jump: the whole first walk is reached with every shortcut shut, and nothing past track
// 3's fence or the staff crossing's rails with them all open; the track bed is left by platform 1's west ramp alone and entered by
// platform 2's west end or that ramp, coming in through S5 too; each shortcut is earned by a long walk and worked from the side the walk
// comes to last, S12's door reached from S11's plank alone; each walk and walk back is the plan's within a tenth, the Starwells' with
// every shortcut open too; and every place leads back to a Starwell or a door out.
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
        ["Underpass"]=(new(60.5f,45),World.B1),["Paid side"]=(new(76,30),World.F1),["Ticket office"]=(new(90,30),World.F1),["West landing"]=(new(67,27.5f),World.F2),
        ["Staff corridor"]=(new(50,30.5f),World.F2),["Back corridor"]=(new(38,15),World.F2),["West balcony"]=(new(60,3.5f),World.F2),["Holding hall"]=(new(18,6),World.F2),
        ["Lost and found"]=(new(8,24),World.F2),["Dispatcher's office"]=(new(28,19),World.F2),["Corridor west end"]=(new(10,30.5f),World.F2),["West gallery"]=(new(4,40),World.F2),
        ["Signal cabin"]=(new(3,55),World.F2),
    };
    // Behind S12 and the staff door, the staff stair's landing, its flight and its top; the old line past S5 and track 2 past its west rail
    // gate, which the lever alone opens; and track 3 and the track bed east of the staff crossing, which nothing opens.
    static readonly (Vector2 At,int Floor)[] Fenced={(new(60,65),World.F1),(new(140,47),World.F1)};
    static readonly (Vector2 At,int Floor)[] Beyond=new[]{(new Vector2(34,20.5f),World.F1),(new(34,24),World.F1),(new(34,27.6f),World.F2),(new(-13,44.5f),World.F1),(new(-13,50),World.F1)}
        .Concat(Fenced).ToArray();
    static readonly (Vector2 At,int Floor) Start=(World.StationExits.Single(e=>e.Name=="PARCELS DOOR").Landing,World.F1),Well=(World.MachineWell,World.B1),
        Lobby=(World.LobbyWell,World.F2),Platform=(World.PlatformWell,World.F1),Concourse=(new(66,2),World.F1),RampTop=(new(25,39),World.F1),
        FootbridgeTop=(new(76.2f,39),World.F2),CarEastDoor=(new(59.4f,42.3f),World.F1),WestEnd=(new(25,30.5f),World.F2),Cabin=(new(3,55),World.F2);
    // The shortcuts in the order the first walk opens them; the lever opens the rail gates, S5 among them, and brings the train in.
    static readonly string[] Lever=World.StationDoors.Where(d=>d.Kind=="rail").Select(d=>d.Name).Prepend(World.LeverName).ToArray();
    static readonly string[] First={"Steel plate","Parcels counter","Main doors","Platform 1 shutter","Department store door","Staff gate","Plank bridge","Staff door",
        "Staff stair door",World.LeverName,World.CabinStairName};
    static string[] Opened(IEnumerable<string> names)=>names.SelectMany(n=>n==World.LeverName?Lever:[n]).ToArray();
    static readonly string[] Every=Opened(First);
    // S4 runs from the last cell inside the cabin's east door down to its foot on platform 2.
    static readonly (Vector2 At,int Floor) CabinDoor=(World.CabinStairTop-new Vector2(.3f,0),World.F2),CabinFoot=(World.CabinStairFoot,World.F1);
    static readonly float CabinRun=World.StationPoint(CabinDoor.At,CabinDoor.Floor).DistanceTo(World.StationPoint(CabinFoot.At,CabinFoot.Floor));
    const int Floors=World.StationFloors;
    static readonly float Apex=Player.JumpVelocity*Player.JumpVelocity/(2*Player.Gravity);
    static byte Kind(int f,int i,int j)=>World.StationCells[f][i,j];
    static float Level(int f,int i,int j)=>World.StationLevels[f][i,j];
    static bool In(int i,int j)=>i>=0&&j>=0&&i<World.StationW&&j<World.StationD;
    static bool Outside(int i,int j)=>!World.StationBuilding.HasPoint(World.StationCellMiddle(i,j));
    // The cells Mio can stand in, with the named doors open: floor, a stair's well and ramp, the open well's edge, rotten floors and the
    // leaves of open doors, each with its four neighbours so, a cell's margin standing for her own girth; with the lever pulled the train
    // stands on track 2. And what is open, for S4.
    sealed record Map(bool[,,] Cells,string[] Open){public bool this[int f,int i,int j]=>Cells[f,i,j];}
    static Map Clear(params string[] open)
    {
        var leaf=new bool[Floors,World.StationW,World.StationD];
        foreach(var d in World.StationDoors.Where(d=>open.Contains(d.Name)))foreach(var r in d.Leaves)
        {var (i0,j0,i1,j1)=World.Cells(r);for(int i=i0;i<i1;i++)for(int j=j0;j<j1;j++)leaf[d.Floor-World.B1,i,j]=true;}
        var train=open.Contains(World.LeverName)?World.Cells(World.TrainFootprint):default;
        bool Raw(int f,int i,int j)=>In(i,j)&&(Kind(f,i,j) is World.Open or World.Hole or World.Ramp or World.Drop or World.Rotten||Kind(f,i,j)==World.Leaf&&leaf[f,i,j])
            &&!(f==World.F1-World.B1&&i>=train.I0&&i<train.I1&&j>=train.J0&&j<train.J1);
        var clear=new bool[Floors,World.StationW,World.StationD];
        for(int f=0;f<Floors;f++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)clear[f,i,j]=Raw(f,i,j)&&Raw(f,i-1,j)&&Raw(f,i+1,j)&&Raw(f,i,j-1)&&Raw(f,i,j+1);
        return new(clear,open);
    }
    // The same with a place shut, a cell at a time.
    static Map Without(Map map,Rect2 area,int floor)
    {
        var cells=(bool[,,])map.Cells.Clone();var (i0,j0,i1,j1)=World.Cells(area);
        for(int i=i0;i<i1;i++)for(int j=j0;j<j1;j++)cells[floor-World.B1,i,j]=false;
        return map with {Cells=cells};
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
    // up one no taller than Climb, up or down a stair at its well and S4 once it is down, and through a rotten floor, which she crosses only
    // at a run, to the floor under it.
    static IEnumerable<(int F,int I,int J,float Cost)> Moves(Map clear,int f,int i,int j)
    {
        if(Kind(f,i,j)==World.Drop){if(f>0&&clear[f-1,i,j])yield return (f-1,i,j,0);yield break;}
        if(Kind(f,i,j)==World.Rotten&&f>0&&clear[f-1,i,j])yield return (f-1,i,j,0);
        if(clear.Open.Contains(World.CabinStairName))foreach(var (one,other) in new[]{(CabinDoor,CabinFoot),(CabinFoot,CabinDoor)})
        {
            var here=World.StationCellAt(one.At);var there=World.StationCellAt(other.At);
            if(f==one.Floor-World.B1&&i==here.X&&j==here.Y&&clear[other.Floor-World.B1,there.X,there.Y])yield return (other.Floor-World.B1,there.X,there.Y,CabinRun);
        }
        float c=World.StationCell,diagonal=c*MathF.Sqrt(2);
        bool Ok(int a,int b)=>In(a,b)&&clear[f,a,b]&&Level(f,a,b)-Level(f,i,j)<=World.Climb;
        for(int di=-1;di<=1;di++)for(int dj=-1;dj<=1;dj++)
            if((di|dj)!=0&&Ok(i+di,j+dj)&&(di==0||dj==0||Ok(i+di,j)&&Ok(i,j+dj)))yield return (f,i+di,j+dj,di!=0&&dj!=0?diagonal:c);
        if(Kind(f,i,j)==World.Hole&&f>0&&clear[f-1,i,j])yield return (f-1,i,j,Pitch[i,j]);
        if(Kind(f,i,j)==World.Ramp&&f<Floors-1&&clear[f+1,i,j])yield return (f+1,i,j,Pitch[i,j]);
    }
    // Walk lengths in metres from a start over the clear cells.
    static float[,,] Walk((Vector2 At,int Floor) from,params string[] open)=>Walk(from,null,Clear(open));
    static float[,,] Walk((Vector2 At,int Floor) from,(Vector2 At,int Floor)? to,Map clear)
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
    // A door's sides, From where it is worked and To beyond it, and S4's, worked from inside the cabin.
    static (Vector2,int) Side(string door,bool from)
    {
        if(door==World.CabinStairName)return from?(World.CabinStairFrom,World.F2):CabinFoot;
        var d=World.StationDoors.Single(x=>x.Name==door);return (from?d.From:d.To,d.Floor);
    }
    // The plan's own way through its turning points, each hop the shortest walk between them, on 1F unless a floor is given.
    static float Route(string[] open,params (float X,float Z)[] points)=>Route(open,points.Select(p=>(p.X,p.Z,F1)).ToArray());
    static float Route(string[] open,params (float X,float Z,int Floor)[] points)
    {
        var clear=Clear(open);float sum=0;
        for(int k=1;k<points.Length;k++){(Vector2,int) a=(new(points[k-1].X,points[k-1].Z),points[k-1].Floor),b=(new(points[k].X,points[k].Z),points[k].Floor);sum+=At(Walk(a,b,clear),b);}
        return sum;
    }
    const int B1=World.B1,F1=World.F1,F2=World.F2;
    // The plan's turning points on the ways between the Starwells with every shortcut open, where the shortest walk leaves them by more
    // than a tenth: from the main doors round the pump room to the Machine room's Starwell and on up the freight stair, through the
    // parcels counter and up the grand stair to the Lobby's; from the main doors by S12, the plank, the gallery and S4 to Platform 2's; from
    // the Machine room's to Platform 2's by S3 and the underpass; and leg 3 from S3 round the hole to the corridor's west end. Where the
    // plan and the station differ, its points are the station's: its stairs, S12's door, S4 and the Starwells.
    static readonly (float,float,int)[] DoorsToTheMachineRoom={(66,-31.4f,F1),(62,-24,F1),(62,-6,F1),(66,2,F1),(103,7.5f,F1),(109,12,F1),(109,17,F1),(114,27,B1),(114,8,B1),(114,5,B1),
        (100.5f,5,B1),(100.5f,10.6f,B1),(85,10.6f,B1),(78.6f,13.2f,B1)};
    static readonly (float,float,int)[] DoorsToTheLobby={(66,-31.4f,F1),(62,-24,F1),(62,-6,F1),(66,2,F1),(100,9,F1),(102.5f,31.5f,F2)};
    static readonly (float,float,int)[] MachineRoomToTheLobby={(78.6f,13.2f,B1),(85,10.6f,B1),(100.5f,10.6f,B1),(100.5f,5,B1),(114,5,B1),(114,8,B1),(114,27,B1),(109,17,F1),(109,12,F1),
        (103,7.5f,F1),(100,9,F1),(102.5f,31.5f,F2)};
    static readonly (float,float,int)[] DoorsToPlatformTwo={(66,-31.4f,F1),(62,-24,F1),(62,-6,F1),(66,2,F1),(37.4f,23,F1),(37.4f,20.5f,F1),(34.6f,20.5f,F1),(34,27.6f,F2),(33.6f,29.6f,F2),
        (25,30.5f,F2),(4,30.5f,F2),(4,36,F2),(4,52,F2),(3,55,F2),(8.1f,59.5f,F2),(14.4f,59.5f,F1),(17,57,F1)};
    static readonly (float,float,int)[] MachineRoomToPlatformTwo=MachineRoomToTheLobby[..^2].Concat(new[]{(82f,24f,F1),(82,27.4f,F1),(60.5f,36,B1),(61,52.4f,B1),(61,59.6f,F1),(17,57,F1)}).ToArray();
    static readonly (float,float,int)[] RoundTheHole={(82,27.4f,F1),(74,29,F1),(64.2f,31,F2),(62,30.5f,F2),(38,30.5f,F2),(38,8.5f,F2),(34,8.5f,F2),(20,8,F2),(9.5f,11,F2),(9.5f,15,F2),
        (9.5f,21,F2),(17,21.5f,F2),(24,21.5f,F2),(25,27.5f,F2),(25,30.5f,F2)};
    // From S5's gate back in, up the ramp, along platform 1 through the derailed car and the fifth old car, and over the staff crossing.
    static readonly (float,float)[] GateToPlatformTwo={(-9.4f,44.5f),(-8,40),(-2,39),(25,39),(41,39),(43.2f,43.8f),(59,44.5f),(59.4f,42.3f),(73.5f,39),(81,39),(82,43.8f),(98,44.5f),
        (100,39.5f),(116,39.2f),(122,39),(127,44),(127,50),(122,54),(17,57)};
    // Platform 2's west end down to the track bed and up the ramp, and the west branch round the west wing's rooms, the hotel and the
    // store's three aisles to S7, as the plan draws them.
    static readonly (float,float)[] Down={(18,56.5f),(12,52),(2,48),(-1,43.2f),(-6,42.8f),(-8,40),(-2,39),(25,39)};
    static readonly (float,float)[] West={(25,39),(25,35),(25,28),(17,28.5f),(9,28.5f),(9,21),(9,17),(25,17),(25,14),(25,7.5f),(17,7.5f),(9,7.5f),(8,0),(8,-8),(18,-10),(18,-19),
        (48,-19),(48,-25),(6,-25),(6,-32.5f),(50,-32.5f),(50.8f,-30)};
    static void Near(float walk,float plan,string what)=>AssertThat(walk).OverrideFailureMessage($"{what} is {walk:F0} m against the plan's {plan}").IsBetween(plan*.9f,plan*1.1f);
    // A walk the plan counts along its turning points: along them it is the plan's within a tenth, and the shortest walk, which cuts their
    // corners, climbs each stair's slope where the plan counts six metres a floor and drops off 2F where the plan has no drops, is no longer.
    static void Planned(float shortest,float along,float plan,string what)
    {Near(along,plan,what);AssertThat(shortest).OverrideFailureMessage($"{what}'s shortest walk is {shortest:F0} m against the plan's {plan}").IsLessEqual(plan*1.1f);}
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
    // With every shortcut open, the lever pulled and S4 down, still nothing past track 3's fence or the staff crossing's rails; and the old
    // line and track 2's west end are the lever's: every other door open, nothing past its rail gates.
    [TestCase]
    public void NothingPastTrackThreeOrTheCrossingWithEverythingOpen()
    {
        var d=Walk(Start,Every);AssertThat(Fenced.Where(p=>!float.IsInfinity(At(d,p)))).IsEmpty();
        var gates=new[]{(new Vector2(-13,44.5f),World.F1),(new(-13,50),World.F1)};AssertThat(gates.Where(p=>float.IsInfinity(At(d,p)))).IsEmpty();
        var shut=Walk(Start,Every.Except(Lever).ToArray());AssertThat(gates.Where(p=>!float.IsInfinity(At(shut,p)))).IsEmpty();
    }
    // S11 and S12 are nested: the staff door off the hole's side is worked from S11's plank alone, so the stair behind it, and S12's door at
    // its foot, are reached only by someone standing on the plank, never from the hole's other side or from the platform office under it.
    // Once both are open the stair saves going round by S3 and the plank.
    [TestCase]
    public void TheStaffStairIsReachedFromThePlankAlone()
    {
        var others=Every.Except(new[]{"Plank bridge","Staff door","Staff stair door"}).ToArray();var plank=Side("Staff door",true);var landing=Side("Staff stair door",true);
        var d=Walk(Start,others.Append("Staff door").ToArray());
        AssertThat(float.IsInfinity(At(d,plank))).OverrideFailureMessage("the staff door is worked from off the plank").IsTrue();
        AssertThat(float.IsInfinity(At(d,landing))).OverrideFailureMessage("the staff stair is reached without the plank").IsTrue();
        d=Walk(Start,others.Append("Plank bridge").ToArray());
        AssertThat(float.IsInfinity(At(d,plank))).IsFalse();AssertThat(float.IsInfinity(At(d,landing))).OverrideFailureMessage("the staff stair is reached with its door shut").IsTrue();
        AssertThat(float.IsInfinity(At(Walk(Start,others.Append("Plank bridge").Append("Staff door").ToArray()),landing))).IsFalse();
        var first=First[..Array.IndexOf(First,"Staff stair door")];float around=At(Walk(Side("Staff stair door",false),first),landing);
        AssertThat(around).OverrideFailureMessage($"S12: {around:F0} m round by S3 and the plank").IsGreater(80);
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
    // Leg 3 from Platform 2's Starwell, with legs 1 and 2's shortcuts open as the first walk has them by then: down to the underpass and up
    // to the paid side, where S3 opens from; up to 2F's west half and round the hole by the back corridor, the holding hall, lost and found
    // and the dispatcher's office to the corridor's west end, where S11 is pushed across; and over the west gallery to the signal cabin.
    // Then the walks back from the Starwell nearest each stretch: the Lobby's once S3 is open, by S3 and then over S11, and Platform 2's
    // by S4 once it is let down.
    [TestCase]
    public void LegThreeIsThePlansLength()
    {
        var before=First[..Array.IndexOf(First,"Staff gate")];var s3=before.Append("Staff gate").ToArray();var s11=Opened(First[..Array.IndexOf(First,World.LeverName)]);
        float paid=At(Walk(Platform,before),Side("Staff gate",true)),round=Route(s3,RoundTheHole),gallery=At(Walk(WestEnd,s3),Cabin);
        Near(paid,103,"Platform 2's Starwell to S3");Planned(At(Walk(Side("Staff gate",true),s3),WestEnd),round,135,"S3 round the hole to the corridor's west end");
        Near(gallery,46,"the corridor's west end over the gallery to the cabin");Near(paid+round+gallery,284,"leg 3");
        // The holding hall's rooms are small, so the shortest way round cuts the plan's corners, but by no shortcut.
        AssertThat(At(Walk(Side("Staff gate",true),s3),WestEnd)).IsGreater(round*.8f);
        // S3 brings the paid side back to the Lobby's Starwell, the plan's 47 m off, against Platform 2's 102.
        var lobby=Walk(Lobby,s3);AssertThat(At(lobby,Side("Staff gate",true))).IsLess(At(Walk(Platform,s3),Side("Staff gate",true)));
        Near(At(lobby,WestEnd),182,"the Lobby's Starwell to the corridor's west end by S3");
        lobby=Walk(Lobby,s11);Near(At(lobby,WestEnd),109,"the Lobby's Starwell to the corridor's west end over S11");Near(At(lobby,Cabin),155,"the Lobby's Starwell to the cabin");
        Near(At(Walk(Platform,Every),Cabin),20,"Platform 2's Starwell to the cabin by S4");
    }
    // S5, which the lever opens, is the old line's way out to the Outside. Coming back in through it Mio lands on the track bed and reaches
    // nothing else until she climbs platform 1's west ramp, the train standing on track 2: from its gate the Lobby's Starwell is 148 m and
    // Platform 2's 271, the plan's.
    [TestCase]
    public void ComingInThroughS5ReachesOnlyTheTrackBed()
    {
        var exit=World.StationExits.Single(e=>e.After=="Old line gate");(Vector2 At,int Floor) gate=(exit.Landing,exit.Floor);int f=World.F1-World.B1;var clear=Clear(Every);
        var d=Walk(gate,null,Without(clear,new Rect2(-8,36,4,6),World.F1));var off=new List<string>();
        for(int g=0;g<Floors;g++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)
            if(!float.IsInfinity(d[g,i,j])&&(g!=f||Level(f,i,j)>-1))off.Add($"{World.StationCellMiddle(i,j)} on {g+World.B1}");
        AssertThat(off.Count).OverrideFailureMessage(string.Join("; ",off.Take(8))).IsEqual(0);
        var all=Walk(gate,null,clear);Near(At(all,Lobby),148,"S5's gate to the Lobby's Starwell");
        Planned(At(all,Platform),Route(Every,GateToPlatformTwo),271,"S5's gate to Platform 2's Starwell");
    }
    // The train in, its head short of the staff crossing and car 11 at x 15 to 24: platform 2's west end still drops on to the track bed and
    // leads up the ramp, and car 11's people step down either side of it and walk the bed west to the trolley without climbing a platform.
    [TestCase]
    public void TheTrainLeavesTheDropAndTheWayWestClear()
    {
        var car=World.TrainCars[^1];AssertThat(car.X0).IsGreaterEqual(15);AssertThat(car.X1).IsLessEqual(24);AssertThat(World.TrainCars[0].X1).IsLess(124);
        Near(At(Walk(Platform,Every),RampTop),65,"down off platform 2's west end to platform 1's with the train in");
        int f=World.F1-World.B1;var clear=Clear(Every);var bed=(bool[,,])clear.Cells.Clone();
        for(int g=0;g<Floors;g++)for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)if(g!=f||Level(f,i,j)>-1)bed[g,i,j]=false;
        var trolley=World.StationBlocks.Single(b=>b.Name=="Old track trolley").Area;(Vector2,int) by=(new(trolley.End.X+.6f,trolley.GetCenter().Y),World.F1);
        foreach(float z in new[]{World.TrainZ-World.TrainWide/2-.8f,World.TrainZ+World.TrainWide/2+.6f})
        {
            var d=Walk((new((car.X0+car.X1)/2,z),World.F1),null,clear with {Cells=bed});
            AssertThat(float.IsInfinity(At(d,by))).OverrideFailureMessage($"from beside car 11 at z {z} the bed does not lead to the trolley").IsFalse();
        }
    }
    // With every shortcut open, the lever pulled and S4 down, the Starwells stand the plan's 116 to 233 m apart, the Forecourt's 189 m from
    // Platform 2's, and the first walk's farthest turning points from the Machine room's and Platform 2's, in the mall's south alley and the
    // hotel, are the plan's worst walks back. The Forecourt's and the Lobby's worst lie out in the yard, beyond this flood.
    // Each rotten floor gives way to the floor below, from where the walk goes on back to a Starwell.
    [TestCase]
    public void EachRottenFloorDropsToTheFloorBelowWithAWayBack()
    {
        var clear=Clear(Every);
        foreach(var (name,f,r,_) in World.StationRotten)
        {
            (Vector2 At,int Floor) on=(r.GetCenter(),f),below=(r.GetCenter(),f-1);var back=Walk(below,null,clear);
            AssertThat(At(Walk(on,null,clear),below)).OverrideFailureMessage($"the {name} drops her nowhere").IsLess(1);
            AssertThat(new[]{Well,Lobby,Platform}.Min(h=>At(back,h))).OverrideFailureMessage($"nothing leads back from under the {name}").IsLess(400);
        }
    }
    [TestCase]
    public void TheStarwellsAreThePlansApartWithEveryShortcutOpen()
    {
        var doors=World.StationExits.Single(e=>e.After=="Main doors");float outside=World.SavePoints.Single(s=>s.Place=="Forecourt").At.DistanceTo(doors.Out);
        var forecourt=Walk((doors.Landing,doors.Floor),Every);var well=Walk(Well,Every);var lobby=Walk(Lobby,Every);var platform=Walk(Platform,Every);
        Planned(outside+At(forecourt,Well),outside+Route(Every,DoorsToTheMachineRoom),199,"the Forecourt's Starwell to the Machine room's");
        Planned(outside+At(forecourt,Lobby),outside+Route(Every,DoorsToTheLobby),116,"the Forecourt's Starwell to the Lobby's");
        Planned(outside+At(forecourt,Platform),outside+Route(Every,DoorsToPlatformTwo),189,"the Forecourt's Starwell to Platform 2's");
        Planned(At(well,Lobby),Route(Every,MachineRoomToTheLobby),124,"the Machine room's Starwell to the Lobby's");
        Planned(At(well,Platform),Route(Every,MachineRoomToPlatformTwo),233,"the Machine room's Starwell to Platform 2's");Near(At(lobby,Platform),149,"the Lobby's Starwell to Platform 2's");
        Near(At(well,(new(32,-32),B1)),140,"the Machine room's worst walk back");
        Planned(At(platform,(new(18,-10),F1)),Route(Every,Down)+Route(Every,West[..15]),171,"Platform 2's worst walk back");
    }
    // Each shortcut joins two places a long walk apart, and the walk from the Machine room reaches its other side first.
    [TestCase("Steel plate",150)]
    [TestCase("Parcels counter",250)]
    [TestCase("Main doors",45)]
    [TestCase("Platform 1 shutter",140)]
    [TestCase("Department store door",400)]
    [TestCase("Staff gate",300)]
    [TestCase("Plank bridge",60)]
    [TestCase("Staff stair door",400)]
    [TestCase(World.CabinStairName,200)]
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
    // Nothing outside is jumped on to: no block, car roof, fallen canopy or wagon of the freight train is low enough over a floor she stands
    // on, near enough, for a running jump to land her on it, and 2F's railings over the well are out of her jump too.
    [TestCase]
    public void NothingOutsideIsJumpedOnto()
    {
        AssertThat(World.Railing).IsGreater(Apex);
        var clear=Clear(World.StationDoors.Select(d=>d.Name).ToArray());int f=World.F1-World.B1;
        var tops=World.StationBlocks.Where(b=>b.Floor==World.F1&&!World.StationBuilding.Encloses(b.Area)&&b.Name!="Old track trolley").Select(b=>(b.Name,b.Area,Top:World.StationTop(b.Floor,b.Area,b.Tall)))
            .Concat(World.StationCars.Select(c=>(c.Name,Area:new Rect2(c.X0,World.CarSouth,c.X1-c.X0,World.CarNorth-World.CarSouth),Top:Math.Min(c.West,c.East)+World.CarTop)))
            .Concat(World.TrainCars.Select(c=>(c.Name,Area:new Rect2(c.X0,World.TrainZ-World.TrainWide/2,c.X1-c.X0,World.TrainWide),Top:World.TrainTop(c.Name)-World.BedDepth))).ToArray();
        var under=new List<string>();
        // Inside an old car its walls and roof hold her in.
        var cars=World.StationCars.Select(c=>new Rect2(c.X0,World.CarSouth,c.X1-c.X0,World.CarNorth-World.CarSouth)).ToArray();
        for(int i=0;i<World.StationW;i++)for(int j=0;j<World.StationD;j++)
        {
            if(!clear[f,i,j]||!Outside(i,j))continue;var at=World.StationCellMiddle(i,j);if(cars.Any(c=>c.HasPoint(at)))continue;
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
    // A block on a platform stands on it rather than reaching down past its edge, whose face it shared and flickered against; one on the
    // track bed, or on no ground, as the signal cabin's base, still runs down into the bed.
    [TestCase]
    public void BlocksOutsideStandOnTheirGround()
    {
        var onPlatforms=new[]{"Platform doors","Platform 2 fence","Crossing rail","Fallen canopy","Departure signal"};
        foreach(var b in World.StationBlocks.Where(b=>b.Floor==World.F1&&!World.StationBuilding.Encloses(b.Area)))
            AssertThat(World.StationFoot(b.Floor,b.Area)).OverrideFailureMessage($"{b.Name} at {b.Area}").IsEqual(onPlatforms.Contains(b.Name)?0:-World.BedDepth);
    }
    // The Concourse's north strip ends at x 95.6 under the Lobby's south wall: east of it, between the grand stair's well and the Lobby's
    // well, the cells are rock, where they were a dead end 1.2 m wide that led nowhere.
    [TestCase]
    public void TheDeadPocketBesideTheConcourseIsRockAndItsStripOpen()
    {
        int rock=0,open=0;
        for(float x=81.1f;x<103.6f;x+=World.StationCell)for(float z=24.5f;z<25.6f;z+=World.StationCell)
        {
            var c=World.StationCellAt(new(x,z));var kind=Kind(World.F1-World.B1,c.X,c.Y);
            if(x>=95.6f){AssertThat(kind).OverrideFailureMessage($"the cell at ({x:F1},{z:F1}) on 1F is {kind}, not rock").IsEqual(World.Rock);rock++;}
            else if(z<25.4f){AssertThat(kind).OverrideFailureMessage($"the cell at ({x:F1},{z:F1}) on 1F is {kind}, not open").IsEqual(World.Open);open++;}
        }
        AssertThat(rock).IsGreater(0);AssertThat(open).IsGreater(0);
    }
    // A rotten floor's edges lie on the 20 cm grid, so that the plank built over its cells neither leaves a gap at an edge nor stands over a
    // cell that is not rotten.
    [TestCase]
    public void EachRottenFloorLiesOnWholeCells()
    {
        foreach(var (name,f,r,_) in World.StationRotten)
        {
            foreach(float edge in new[]{r.Position.X-World.StationX0,r.End.X-World.StationX0,r.Position.Y-World.StationZ0,r.End.Y-World.StationZ0})
                AssertThat(MathF.Abs(edge/World.StationCell-MathF.Round(edge/World.StationCell))).OverrideFailureMessage($"{name} has an edge off the cell grid, {edge:F3} m from its corner").IsLess(.001f);
        }
    }
    // A stair's top meets the floor above where that floor's cells begin: its end is on the grid, not in the middle of a cell that rounds
    // away from it (a top 10 cm short of the floor left a groove across the stair's head).
    [TestCase]
    public void EachStairsTopLiesOnTheCellGridWhereItsFloorBegins()
    {
        foreach(var s in World.StationStairs)
        {
            float top=s.Foot.X==s.Top.X?s.Top.Y:s.Top.X,origin=s.Foot.X==s.Top.X?World.StationZ0:World.StationX0,cells=(top-origin)/World.StationCell;
            AssertThat(MathF.Abs(cells-MathF.Round(cells))).OverrideFailureMessage($"{s.Name}'s top {top} is {cells:F2} cells from the grid's origin").IsLess(.01f);
        }
    }
    // A stair's slab is no narrower than the well the cells cut for it: a side half a cell off the grid can round the well a cell
    // wider than the slab, which left a slit down each side of two flights.
    [TestCase]
    public void EachStairsSlabIsNoNarrowerThanItsWell()
    {
        foreach(var s in World.StationStairs)
        {
            bool north=s.Foot.X==s.Top.X;var (i0,j0,i1,j1)=World.Cells(World.StairWell(s));float middle=north?s.Foot.X:s.Foot.Y,origin=north?World.StationX0:World.StationZ0;
            float low=origin+(north?i0:j0)*World.StationCell,high=origin+(north?i1:j1)*World.StationCell;
            AssertThat(low>=middle-s.Half-.001f&&high<=middle+s.Half+.001f).OverrideFailureMessage($"{s.Name}'s well runs {low:F2} to {high:F2} across, its slab {middle-s.Half:F2} to {middle+s.Half:F2}").IsTrue();
        }
    }
    [TestCase]
    public void EveryPlaceLeadsBackToAStarwellOrADoorOut()
    {
        for(int n=0;n<=First.Length;n++)
        {
            var open=Opened(First[..n]);var clear=Clear(open);var reached=Walk(Start,null,clear);
            var homes=new List<(Vector2,int)>{Well,Lobby,Platform,Start};homes.AddRange(World.StationExits.Where(e=>e.After!=null&&open.Contains(e.After)).Select(e=>(e.Landing,e.Floor)));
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
            .Append(("Grand stair foot",World.GrandStairFoot,World.F1)).Append(("Underpass stair's mouth",World.UnderpassMouth,World.F1)).Append(("Signal lever",World.LeverAt,World.F2))
            .Append(("Cabin stair",World.CabinStairFrom,World.F2)).Append(("Cabin stair's foot",World.CabinStairFoot,World.F1)).Append(("Freight train's end",World.TrainEnd,World.F1))
            .Append(("Sota's brother's bag",World.BagAt,World.F2));
        var off=things.Where(t=>!On(t.Item2,t.Item3)).Select(t=>$"{t.Item1} {t.Item2}").ToList();AssertThat(off.Count).OverrideFailureMessage(string.Join("; ",off)).IsEqual(0);
        var robots=World.InsideRobots;
        AssertThat(robots.Length).IsEqual(75);AssertThat(robots.Count(r=>r.Floor==World.B1)).IsEqual(24);AssertThat(robots.Count(r=>r.Floor==World.F2)).IsEqual(17);
        AssertThat(robots.Count(r=>r.Kind=="patrol")).IsEqual(13);AssertThat(robots.Count(r=>r.Kind=="scout")).IsEqual(41);AssertThat(robots.Count(r=>r.Sleeps!=null)).IsEqual(18);
        AssertThat(robots.Count(r=>r.Kind=="drone")).IsEqual(21);AssertThat(robots.Where(r=>r.Sleeps!=null).All(r=>r.Kind=="scout")).IsTrue();
        // The holding hall's three guards, a patrol and two scouts, and platform 2's three, which the lever clears for the boss.
        var (_,hallFloor,hall,_)=World.StationLocks.Single(l=>l.Yard=="Holding hall");var guards=robots.Where(r=>r.Floor==hallFloor&&hall.HasPoint(r.At)).ToArray();
        AssertThat(guards.Length).IsEqual(3);AssertThat(guards.Count(r=>r.Kind=="patrol")).IsEqual(1);AssertThat(guards.Count(r=>r.Kind=="scout"&&r.Sleeps==null)).IsEqual(2);
        AssertThat(robots.Count(r=>r.Floor==World.F1&&World.BossRoom.HasPoint(r.At))).IsEqual(3);
        // Coming in at a door or back at a Starwell never wakes a sleeper: none lies within its waking reach of a landing or a well.
        var arrivals=World.StationExits.Select(e=>(e.Landing,e.Floor)).Concat(new[]{(World.MachineWell,World.B1),(World.LobbyWell,World.F2),(World.PlatformWell,World.F1)});
        var woken=robots.Where(r=>r.Sleeps!=null&&arrivals.Any(a=>a.Item2==r.Floor&&a.Item1.DistanceTo(r.At)<Enemy.WakeReach)).Select(r=>r.At.ToString()).ToList();
        AssertThat(woken.Count).OverrideFailureMessage(string.Join("; ",woken)).IsEqual(0);
        AssertThat(World.StationPickups.Count(p=>p.Item=="pouch")).IsEqual(3);AssertThat(World.StationPickups.Count(p=>p.Item=="cell")).IsEqual(12);
        foreach(var (place,at,floor) in new[]{("Machine room",World.MachineWell,World.B1),("Lobby",World.LobbyWell,World.F2),("Platform 2",World.PlatformWell,World.F1)})
        {var p=World.StationPoint(at,floor);AssertThat(World.SavePoints.Single(s=>s.Place==place)).IsEqual((place,new Vector2(p.X,p.Z),(float?)p.Y));}
    }
    [TestCase("ja")]
    [TestCase("zh_TW")]
    public void ItsWordsAreTranslated(string lang)
    {
        var ui=Localization.ParseStrings(File.ReadAllText(Repo.Path($"assets/dialogue/ui.{lang}.json")));
        // The rail gates give no prompt: the lever opens them.
        var words=World.StationSigns.Select(s=>s.Text).Concat(World.StationExits.Select(e=>e.Name)).Concat(World.StationDoors.Where(d=>d.Kind!="rail").Select(d=>d.Kind.ToUpperInvariant()))
            .Concat(["LEVER","STAIR"]).Append(World.StationName.ToUpperInvariant());
        AssertThat(words.Where(w=>!ui.ContainsKey(w))).IsEmpty();
    }
}
