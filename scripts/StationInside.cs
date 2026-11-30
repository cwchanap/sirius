using Godot;
namespace Hoshikawa;

// Hoshikawa Station's inside, a scene of its own: built once, far from the valley at StationAt, and shown in the valley's place while Mio
// is in it (Game.ShowStation). Its layout is data in the station frame, x east and z north in metres from the building's south-west
// corner (the game's z is its -z), on three floors 5 m apart, B1, 1F and 2F, and the platforms and tracks north of the building on 1F:
// rooms, the openings between them, the doors that shut them, the stairs and what stands in the rooms. StationCells rasterizes it once on
// a 20 cm grid that the builder and StationTest both read: a room less its walls is floor, and whatever no room covers is wall, or earth
// under the ground. Outside the building the platforms, the track bed BedDepth below them and the old train's cars are laid as they stand,
// each cell with its own level (StationLevels). Legs 1 and 2 and the platform route: the parcels door down to B1, round the underground
// mall and up through the south wing to the main doors; up the grand stair through 2F's east half and over the footbridge to the
// platforms; and from platform 2's west end along the track bed to the west wing and the department store. Leg 3, the paid side, 2F's
// west half, the signal cabin and B2 come later.
public partial class World
{
    public const float Storey=5,StationCell=.2f,WallHalf=.4f,Ceiling=4.6f,BedDepth=1.6f,Railing=1.4f,Climb=1.3f;
    public const int StationW=830,StationD=530,StationFloors=3,B1=-1,F1=0,F2=1;
    // The grid's south-west corner in the station frame: it runs west, east and north of the building over the platforms and the tracks.
    public const float StationX0=-16,StationZ0=-36;
    public static readonly Rect2 StationBuilding=R(0,-36,128,36);
    // A property, not a field: SavePoints in another part of World reads it while the type is still initializing.
    public static Vector3 StationAt=>new(2000,300,-2000);
    public static Vector3 StationPoint(float x,float z,int floor)=>StationAt+new Vector3(x,floor*Storey,-z);
    public static Vector3 StationPoint(Vector2 at,int floor)=>StationPoint(at.X,at.Y,floor);
    public static bool InsideStation(float x,float z)=>x>StationAt.X-24&&x<StationAt.X+158&&z>StationAt.Z-78&&z<StationAt.Z+44;
    // The station frame's floor and (x, z) of a point in the game's.
    public static int StationFloor(Vector3 p)=>Mathf.FloorToInt((p.Y-StationAt.Y)/Storey+.5f);
    public static Vector2 StationFrame(Vector3 p)=>new(p.X-StationAt.X,StationAt.Z-p.Z);
    static Rect2 R(float x0,float z0,float x1,float z1)=>new(x0,z0,x1-x0,z1-z0);
    // Rooms abut, and each gives up WallHalf to the wall it shares; a room beyond leg 2 waits behind a door shut from this side or jammed.
    public static readonly (string Name,int Floor,Rect2 Area)[] StationRooms={
        ("Freight lift hall",B1,R(104,24,124,35)),("Lift corridor",B1,R(112,7,116,24)),("Cable gallery",B1,R(6,3,116,7)),("Pump room",B1,R(86,9,104,22)),
        ("Machine room",B1,R(66,9,84,22)),("Machine room passage",B1,R(73,22,77,26)),("Baggage tunnel",B1,R(66,26,104,30)),("Station arcade",B1,R(36,9,62,26)),
        ("Boiler room",B1,R(6,9,20,22)),("Archive stacks",B1,R(22,9,34,32)),("Coal store",B1,R(6,24,20,34)),
        // The underground mall under the south wing: its shops shuttered, only its alleys.
        ("Mall north alley",B1,R(4,-8,62,-4)),("Mall north alley",B1,R(66,-8,124,-4)),("Mall middle alley",B1,R(4,-21,34,-17)),("Mall middle alley",B1,R(82,-21,124,-17)),
        ("Mall south alley",B1,R(4,-34,124,-30)),("Mall cross alley",B1,R(4,-21,8,-4)),("Mall cross alley",B1,R(30,-34,34,-17)),("Mall cross alley",B1,R(82,-21,86,-4)),
        ("Mall cross alley",B1,R(108,-34,112,-17)),("Mall east alley",B1,R(120,-34,124,-4)),
        ("Waiting room",F1,R(36,2,50,26)),("Concourse",F1,R(50,2,104,26)),("Parcels room",F1,R(106,2,126,14)),("Freight office",F1,R(106,16,126,34)),
        ("South hall",F1,R(54,-22,80,-2)),("Entrance hall",F1,R(54,-34,80,-26)),("Kissaten",F1,R(26,-14,52,-2)),("Left luggage",F1,R(82,-18,102,-2)),
        ("Post office",F1,R(104,-18,126,-2)),("Food hall",F1,R(82,-34,126,-20)),
        ("Paid side",F1,R(56,26,84,35)),("Ticket office",F1,R(84,26,96,35)),("Staff stair landing",F1,R(32,20,36,28)),("Station master",F1,R(2,2,16,13)),
        ("Crew room",F1,R(18,2,32,13)),("West corridor",F1,R(2,15,36,19)),("Lockers",F1,R(2,21,16,34)),("Platform office",F1,R(18,21,32,34)),
        ("Station hotel",F1,R(2,-14,24,-2)),("Department store",F1,R(2,-34,52,-16)),("Staff stair",F1,R(96,26,106,35)),
        // 2F's east half, round the concourse's open well: the Lobby at the grand stair's top, the staff rooms east of it, the south
        // balcony and the catwalk over the well, and the footbridge north over the tracks.
        ("Lobby",F2,R(96,24,106,34)),("Lobby corridor",F2,R(106,28,126,33)),("Dormitory",F2,R(106,14,126,26)),("Canteen",F2,R(106,2,126,12)),
        ("South balcony",F2,R(76,2,104,5)),("Catwalk",F2,R(76,5,80,28)),("Departure board",F2,R(80,13.6f,84,16.4f)),("North corridor",F2,R(72,28,84,33)),
        ("Footbridge",F2,R(76,33,81,59))};
    public static readonly (int Floor,Rect2 Area)[] StationOpenings={
        (B1,R(112.6f,23.4f,115.4f,24.6f)),(B1,R(112.6f,6.4f,115.4f,7.6f)),(B1,R(99,6.4f,102,9.6f)),(B1,R(83.4f,9.6f,86.6f,12)),(B1,R(74.5f,6.4f,77.5f,9.6f)),
        (B1,R(73.6f,21.4f,76.4f,22.6f)),(B1,R(73.6f,25.4f,76.4f,26.6f)),(B1,R(103.4f,26.6f,104.6f,29.4f)),(B1,R(10,6.4f,14,9.6f)),(B1,R(19.4f,14,22.6f,18)),
        (B1,R(10,21.4f,14,24.6f)),(B1,R(33.4f,12,36.6f,16)),(B1,R(68,-4.6f,72,3.6f)),(B1,R(10,-4.6f,14,3.6f)),
        (F1,R(49.4f,2.6f,50.6f,25.4f)),(F1,R(107,13.4f,111,16.6f)),(F1,R(58,-2.6f,74,2.6f)),(F1,R(51.4f,-10,54.6f,-6)),(F1,R(79.4f,-8,82.6f,-4)),
        (F1,R(86,-20.6f,90,-17.4f)),(F1,R(118,-20.6f,122,-17.4f)),(F1,R(79.4f,-32,82.6f,-28)),(F1,R(101.4f,-12,104.6f,-8)),
        (F1,R(23,12.4f,27,15.6f)),(F1,R(15.4f,6,18.6f,9)),(F1,R(7.5f,18.4f,10.5f,21.6f)),(F1,R(15.4f,27,18.6f,30)),
        (F1,R(83.4f,29,84.6f,32)),(F1,R(6,-2.6f,10,2.6f)),(F1,R(16,-16.6f,20,-13.4f)),(F1,R(23,33.4f,27,36.6f)),
        (F2,R(105.4f,28.6f,106.6f,32.4f)),(F2,R(119,25.4f,123,28.6f)),(F2,R(110,11.4f,114,14.6f)),(F2,R(103.4f,2.6f,106.6f,4.4f)),
        (F2,R(76.6f,4.4f,79.4f,5.6f)),(F2,R(76.6f,27.4f,79.4f,28.6f)),(F2,R(76.6f,32.4f,80.4f,33.6f))};
    // 2F's open well over the concourse and the waiting room, where it has no floor: whoever steps off its edge drops to 1F. Its railings
    // stand Railing high, out of Mio's jump, but for the gaps in them: the drops off the south balcony and the catwalk, and the catwalk's
    // way out on to the departure board's top.
    public static readonly Rect2[] StationWell={R(40,5,76,26),R(80,5,96,13.6f),R(80,16.4f,96,26),R(84,13.6f,96,16.4f)};
    public static readonly (string Name,Rect2 Area)[] StationGaps={("Balcony drop",R(91,4.6f,93,5)),("Catwalk drop",R(76,20,76.4f,22)),("Board ledge",R(79.4f,14,80.6f,16))};
    // Outside the building, on 1F, laid as they stand with their level at their west and east ends: the track bed, BedDepth below the
    // platforms, which Mio cannot climb out of but by platform 1's west ramp, the platforms and the staff crossing's boards over the bed,
    // and the platform's edge under the old train's step.
    public static readonly (string Name,Rect2 Area,float West,float East)[] StationGrounds={
        ("Track bed",R(-14,42,148.6f,52),-BedDepth,-BedDepth),("Track 3",R(-14,62,148.6f,68),-BedDepth,-BedDepth),("Ramp foot",R(-10.4f,36,-8,42),-BedDepth,-BedDepth),
        ("Platform 1 ramp",R(-8,36,-4,42),-BedDepth,0),("Platform 1",R(-4,36,132,42),0,0),("Platform 1 edge",R(2,42,100,42.7f),0,0),("Platform 2",R(8,52,132,62),0,0),
        ("Staff crossing",R(124,42,130,52),0,0)};
    // The doors that open once, World.Parts rows: the openings each stands in, the leaves that shut them (the cells the flood counts shut
    // until it opens), the side it is worked from (From) and its other side (To). S10, the steel plate over the gallery's collapse, is pushed
    // down from the west; S8, the parcels counter, opens from the concourse; S2, the main doors, from the entrance hall, and the fire shutter
    // to the south hall rises with them; S6, the staff stair's shutter, from platform 1; S7, the department store's door, from the store.
    // S3 and S12 open from their far sides, which leg 3 reaches.
    public record StationDoor(string Name,string Kind,int Floor,Rect2[] Openings,Rect2[] Leaves,Vector2 From,Vector2 To);
    public static readonly StationDoor[] StationDoors={
        new("Steel plate","plate",B1,[R(60.8f,3.4f,66,6.6f)],[R(60.8f,3.4f,62,6.6f)],new(60,5),new(66.6f,5)),
        new("Parcels counter","gate",F1,[R(103.4f,5,106.6f,9)],[R(104.4f,5,105.6f,9)],new(102.6f,7),new(107.4f,7)),
        new("Main doors","shutter",F1,[R(58,-35.8f,74,-33.4f),R(58,-26.6f,76,-21.4f)],[R(58,-35.2f,74,-34.6f),R(58,-24.4f,76,-23.6f)],new(66,-32.8f),new(67,-20.6f)),
        new("Staff gate","gate",F1,[R(80.2f,25.4f,83.8f,26.6f)],[R(80.2f,25.4f,83.8f,26.6f)],new(82,27.4f),new(82,24.6f)),
        new("Department store door","gate",F1,[R(51.4f,-32,54.6f,-28)],[R(52.4f,-31.6f,53.6f,-28.4f)],new(50.8f,-30),new(55.2f,-30)),
        new("Staff stair door","gate",F1,[R(35.4f,22.4f,36.6f,25.4f)],[R(35.4f,22.4f,36.6f,25.4f)],new(34.6f,24),new(37.4f,24)),
        new("Platform 1 shutter","shutter",F1,[R(96.4f,34.4f,99.6f,36.2f)],[R(96.4f,35,99.6f,35.4f)],new(98,37.4f),new(98,33.8f))};
    // Stairs, each a ramp from its foot on its floor up to its top on the floor above, Half its half width: walled round but for its top on
    // the floor above, where its well is open, and its foot on its own floor.
    public static readonly (string Name,int Floor,Vector2 Foot,Vector2 Top,float Half)[] StationStairs={
        ("Freight stair",B1,new(110.5f,32),new(110.5f,24),1.5f),("Arcade stair",B1,new(40,13.5f),new(40,21.5f),1.5f),("Grand stair",F1,new(100,10),new(100,24),4),
        ("Lobby staff stair",F1,new(98,33),new(98,26.5f),1.5f),("Footbridge stair",F1,new(68,39),new(76,39),1.2f)};
    // What stands in the rooms, solid to its height: the collapses that cut the gallery, the north alley and 2F's north corridor, the
    // archive's zigzag of stacks, B2's sealed lift and escalator, the main doors' glass beyond their shutter; and outside, from the track bed
    // up, the fallen canopies across platform 1, the fences and rails that keep Mio off the track bed, platform 2's platform doors, the
    // barred stair down to the underpass and the signal cabin, the gates at the tracks' ends with S5 shut across the old line, and the trolley.
    public static readonly (string Name,int Floor,Rect2 Area,float Tall)[] StationBlocks={
        ("Gallery collapse",B1,R(84,3,90,7),Ceiling),("Mall collapse",B1,R(62,-8,66,-4),Ceiling),
        ("Archive stack",B1,R(25.6f,9,26.4f,28),2.8f),("Archive stack",B1,R(29.6f,13,30.4f,32),2.8f),
        ("B2 lift seal",B1,R(116,26,122,32),Ceiling),("B2 escalator seal",B1,R(86,13,94,20),Ceiling),("B2 escalator seal",F1,R(86,13,94,20),Ceiling),
        ("Kiosk",F1,R(80,2,88,6),2.6f),("Food stalls",F1,R(82,-26.4f,118,-23.6f),2.2f),("Luggage counter",F1,R(82,-11.6f,96,-10.4f),1.6f),
        ("Store shelving",F1,R(7,-28.6f,52,-27.4f),2.2f),("Store shelving",F1,R(2,-22.6f,47,-21.4f),2.2f),("Main door glass",F1,R(58,-36,74,-35.8f),Ceiling),
        ("Corridor collapse",F2,R(82,28.4f,84,32.6f),Ceiling),("Footbridge collapse",F2,R(76.4f,54.8f,80.6f,58.6f),Ceiling),
        ("Fallen canopy",F1,R(44,36,56,42.7f),CarTop),("Fallen canopy",F1,R(84,36,96,42.7f),CarTop),
        ("Platform 1 fence",F1,R(-4,42,2,42.7f),1.8f),("Platform 1 fence",F1,R(100,42,124,42.7f),1.8f),("Platform 1 fence",F1,R(130,42,132,42.7f),1.8f),
        ("Crossing rail",F1,R(124,42,124.4f,52),1.8f),("Crossing rail",F1,R(129.6f,42,130,52),1.8f),("Platform doors",F1,R(16,52,124,52.4f),1.8f),
        ("Platform 2 fence",F1,R(130,52,132,52.4f),1.8f),("Track 3 fence",F1,R(8,62,132,62.4f),1.8f),("Underpass stair",F1,R(59,52.4f,63,58.6f),2.4f),
        ("Signal cabin",F1,R(-2,52,8,62),3.8f),("Old line gate",F1,R(-10.8f,42,-10.4f,47.4f),2.2f),("Old line fence",F1,R(-12,47,-10.4f,47.4f),3.4f),
        ("Rail gate",F1,R(-12,47.4f,-11.6f,52),2.2f),("Rail gate",F1,R(148.2f,42,148.6f,52),2.2f),("Old track trolley",F1,R(-7.6f,43.7f,-3.6f,45.3f),TrolleyTop)};
    // The trolley's model stands .19 m up on its wheels and 1.82 m tall with its logs, every face of it a collider, so its top is a floor.
    public const float TrolleyTop=2.01f;
    // Doors seen but never used: the waiting room's into the west wing, the freight office's onto platform 1, the kissaten's into the hotel,
    // the arcade's shutter, the mall's stair up to the forecourt, the ticket gates to the paid side, 2F's fire shutter west of the north
    // corridor, which keeps 2F's halves apart, and the station master's door to the west corridor, so the way goes round by the crew room.
    public static readonly (string Name,int Floor,Rect2 Area)[] StationJammed={
        ("Waiting room side door",F1,R(35.4f,15.6f,36.6f,18.4f)),("Platform door",F1,R(113.6f,33.4f,118.4f,36)),("Hotel door",F1,R(23.4f,-10,26.6f,-6)),
        ("Arcade shutter",B1,R(43,6.4f,49,9.6f)),("Forecourt stair shutter",B1,R(92,-36,96,-33.4f)),("Ticket gates",F1,R(56.6f,25.4f,80.2f,26.6f)),
        ("Fire shutter",F2,R(71.6f,28.4f,72.4f,32.6f)),("Station master door",F1,R(7.5f,12.4f,10.5f,15.6f))};
    public static readonly (string Name,int Floor,Rect2 Area)[] StationWater={("Pump room water",B1,R(86.4f,9.4f,103.6f,21.6f)),("East alley water",B1,R(120.4f,-33.6f,123.6f,-4.4f))};
    // The old local train on track 1 along platform 1, its gangways jammed: the derailed third car, lifted at its east end, which Mio steps
    // down into at its west door and drops out of at its east, out of her jump, the fourth with one door by the footbridge's stair and the
    // fifth, walked through past the eastern fallen canopy. Its floor's level at its west and east ends, and the middles of its doors.
    // Its roofs and the fallen canopies stand CarTop over the platform, out of a jump from the derailed car's high door.
    public const float CarSouth=42.7f,CarNorth=46.3f,CarTall=3,CarTop=CarTall+.2f,CarDoor=2.6f;
    public static readonly (string Name,float X0,float X1,float West,float East,float[] Doors)[] StationCars={
        ("Old car 1",2,21.6f,0,0,[]),("Old car 2",21.6f,41.2f,0,0,[]),("Derailed car",41.2f,60.8f,-.63f,1.85f,[43.2f,59.4f]),("Old car 4",60.8f,80.4f,0,0,[73.5f]),
        ("Old car 5",80.4f,100,0,0,[82,98])};
    public static float CarLevel((string Name,float X0,float X1,float West,float East,float[] Doors) car,float x)=>car.West+(car.East-car.West)*(x-car.X0)/(car.X1-car.X0);
    // The hanging signboards that point the way, there being no minimap inside: each arrow points Toward, in degrees clockwise from north.
    public static readonly (string Text,int Floor,Vector2 At,float Toward)[] StationSigns={
        ("PLATFORMS",F1,new(66,23.6f),0),("WAITING ROOM",F1,new(60,8),270),("2F",F1,new(94.6f,22.5f),0),("CONCOURSE",F1,new(76,-10),0),
        ("DEPARTMENT STORE",F1,new(57,-27.6f),270),("FORECOURT",B1,new(88,-6),180),("PLATFORM 2",F1,new(112,39),90),("PLATFORM 1",F1,new(40,59),270)};
    // The robots: leg 1's 37, 23 on B1 and 14 on 1F, then leg 2's and the platform route's 26, 7 on 2F, 10 on the platforms and in the old
    // cars, 4 in the west wing, 1 in the hotel and 4 in the department store; a sleeping scout's facing in degrees.
    public static readonly (string Kind,int Floor,Vector2 At,float? Sleeps)[] InsideRobots={
        ("drone",B1,new(107,26),null),("drone",B1,new(98,12),null),("drone",B1,new(101,18.5f),null),("patrol",B1,new(90,28),null),("scout",B1,new(100,-6),null),
        ("scout",B1,new(52,5),null),("scout",B1,new(24,5),90),("patrol",B1,new(13,14),null),("scout",B1,new(28,20),0),("scout",B1,new(32,28),180),
        ("scout",B1,new(45,16),null),("drone",B1,new(56,22.5f),null),("scout",B1,new(78,-6),null),("patrol",B1,new(97,-19),null),("drone",B1,new(116,-32),null),
        ("scout",B1,new(90,-32),null),("patrol",B1,new(56,-32),null),("scout",B1,new(42,-32),270),("drone",B1,new(122,-16),null),("scout",B1,new(20,-19),null),
        ("scout",B1,new(14,-32),90),("scout",B1,new(36,-6),0),("drone",B1,new(48,-6),null),
        ("scout",F1,new(62,7),45),("drone",F1,new(82,16),null),("scout",F1,new(45,8),null),("scout",F1,new(112,7),null),("scout",F1,new(117,9),270),
        ("patrol",F1,new(116,27),null),("patrol",F1,new(72,-31),null),("drone",F1,new(60,-14),null),("scout",F1,new(33,-9),null),("scout",F1,new(100,-22),null),
        ("scout",F1,new(112,-31),90),("drone",F1,new(92,-30),null),("scout",F1,new(92,-14.5f),180),("scout",F1,new(113,-13),null),
        ("drone",F2,new(78,11),null),("drone",F2,new(92,3.5f),null),("scout",F2,new(116,30.5f),null),("scout",F2,new(110,17),225),("scout",F2,new(123,19.5f),180),
        ("patrol",F2,new(120,6),null),("scout",F2,new(78.5f,46),null),
        ("scout",F1,new(10,39),null),("patrol",F1,new(36,39),null),("scout",F1,new(48,44.5f),90),("scout",F1,new(68,44.5f),null),("scout",F1,new(92,44.5f),90),
        ("drone",F1,new(112,37.6f),null),("scout",F1,new(120,39),null),("patrol",F1,new(52,57),null),("patrol",F1,new(98,57),null),("drone",F1,new(76,60),null),
        ("scout",F1,new(4,10.5f),null),("drone",F1,new(29,17),null),("scout",F1,new(12,26),null),("scout",F1,new(29,24.5f),180),("scout",F1,new(6,-10),180),
        ("patrol",F1,new(28,-32.5f),null),("scout",F1,new(14,-25),null),("scout",F1,new(38,-19),90),("drone",F1,new(40,-25),null)};
    public static readonly (string Item,int Floor,Vector2 At)[] StationPickups={
        ("pouch",B1,new(102,11)),("pouch",B1,new(122,-26)),("pouch",F1,new(46,-11)),
        ("cell",B1,new(17,31)),("cell",B1,new(24,29.4f)),("cell",B1,new(56,-6)),("cell",B1,new(6,-32)),("cell",F1,new(123,-4.5f)),
        ("cell",F2,new(82.2f,15)),("cell",F2,new(124,16)),("cell",F1,new(4,4)),("cell",F1,new(74,44.5f)),("cell",F1,new(5,-19))};
    // The rolling loads, parked at the head of their runs, which come at Mio as she nears the foot: the luggage cart down the baggage
    // tunnel as she comes in from the lift hall, the shopping trolley along the mall's south alley as she turns into it.
    public static readonly (string Name,string Kind,int Floor,Vector2 From,Vector2 To)[] InsideLoads={
        ("Luggage cart","cart",B1,new(70,28),new(100,28)),("Shopping trolley","trolley",B1,new(66,-32),new(100,-32))};
    // The department store's falling shelves, one by each of its three aisles: each stands with its front on Foot and tips across the aisle
    // Toward as Mio nears where it lands, strikes her once as a rolling load does, and breaks, until a rest stands it up again.
    public const float ShelfLong=3,ShelfTall=2.4f,ShelfDeep=.6f;
    public static readonly (string Name,Vector2 Foot,Vector2 Toward)[] StoreShelves={("North aisle shelf",new(34,-17),new(0,-1)),("Middle aisle shelf",new(24,-23.2f),new(0,-1)),
        ("South aisle shelf",new(30,-33),new(0,1))};
    // The doors out to the Outside, where Mio stands to use each and faces on coming in, and the part that must be open first.
    // Door and Out are the door and the landing outside, in the game's (x, z) on the Outside map (StationOutside.cs: ParcelsDoor and the
    // main doors in the shell's south wall), and OutFacing the way she faces there, in the same degrees as Facing.
    public record StationExit(string Name,int Floor,Vector2 At,Vector2 Landing,float Facing,string? After,Vector2 Door,Vector2 Out,float OutFacing);
    public static readonly StationExit[] StationExits={new("PARCELS DOOR",F1,new(124.6f,10),new(122,10),270,null,new(558,-130),new(559.3f,-126.5f),180),
        new("MAIN DOORS",F1,new(66,-34),new(66,-31.4f),0,"Main doors",new(496,-84),new(496,-80.5f),180)};
    // The Starwells, properties for SavePoints as StationAt is: the Machine room's on B1, the Lobby's at the grand stair's top on 2F and
    // Platform 2's at its west end; the grand stair's foot, which the objective marks after leg 1, and the bars across the stair down to the
    // underpass, where leg 2 ends for now.
    public static Vector2 MachineWell=>new(78.6f,13.2f);
    public static Vector2 LobbyWell=>new(102.5f,31.5f);
    public static Vector2 PlatformWell=>new(17,57);
    public static readonly Vector2 GrandStairFoot=new(100,9),UnderpassBars=new(61,59.4f);
    public const byte Rock=0,Open=1,Hole=2,Ramp=3,Blocked=4,Leaf=5,Drop=6;
    // The grid, [floor - B1][(x - StationX0) / StationCell, (z - StationZ0) / StationCell], over the building, its platforms and tracks, and
    // each cell's level above its floor.
    public static byte[][,] StationCells=>grid.Value.Kinds;
    public static float[][,] StationLevels=>grid.Value.Levels;
    private static readonly Lazy<(byte[][,] Kinds,float[][,] Levels)> grid=new(Rasterize);
    public static (int I0,int J0,int I1,int J1) Cells(Rect2 r)=>(Math.Clamp((int)MathF.Round((r.Position.X-StationX0)/StationCell),0,StationW),Math.Clamp((int)MathF.Round((r.Position.Y-StationZ0)/StationCell),0,StationD),
        Math.Clamp((int)MathF.Round((r.End.X-StationX0)/StationCell),0,StationW),Math.Clamp((int)MathF.Round((r.End.Y-StationZ0)/StationCell),0,StationD));
    public static Vector2I StationCellAt(Vector2 p)=>new(Math.Clamp((int)((p.X-StationX0)/StationCell),0,StationW-1),Math.Clamp((int)((p.Y-StationZ0)/StationCell),0,StationD-1));
    public static Vector2 StationCellMiddle(int i,int j)=>new(StationX0+(i+.5f)*StationCell,StationZ0+(j+.5f)*StationCell);
    // The level of the floor at a place: the track bed's, a ramp's or an old car's where it is not the floor's own.
    public static float StationGround(Vector2 at,int floor){var c=StationCellAt(at);return StationLevels[floor-B1][c.X,c.Y];}
    // How high a block stands: inside the building, its own height; outside, from under the track bed to its height over the highest
    // ground under it or a step from it, so a fence on the bed's edge stands as tall over the platform.
    public static float StationTop(int floor,Rect2 r,float tall)
    {
        if(StationBuilding.Encloses(r))return tall;
        var (i0,j0,i1,j1)=Cells(r.Grow(3*StationCell));float top=-BedDepth;
        for(int i=i0;i<i1;i++)for(int j=j0;j<j1;j++)top=Math.Max(top,StationLevels[floor-B1][i,j]);
        return Math.Min(top+tall,Storey+Ceiling);
    }
    // A stair's footprint, and the strips across its top and its foot.
    public static Rect2 StairWell((string Name,int Floor,Vector2 Foot,Vector2 Top,float Half) s)
    {
        var a=new Vector2(Math.Min(s.Foot.X,s.Top.X),Math.Min(s.Foot.Y,s.Top.Y));var b=new Vector2(Math.Max(s.Foot.X,s.Top.X),Math.Max(s.Foot.Y,s.Top.Y));
        var across=s.Foot.X==s.Top.X?new Vector2(s.Half,0):new Vector2(0,s.Half);return new Rect2(a-across,b-a+2*across);
    }
    static Rect2 End(Rect2 well,Vector2 end,Vector2 other)
    {
        var d=(end-other).Normalized()*WallHalf;var r=new Rect2(well.Position,well.Size);
        if(d.X>0)return R(r.End.X,r.Position.Y,r.End.X+d.X,r.End.Y);if(d.X<0)return R(r.Position.X+d.X,r.Position.Y,r.Position.X,r.End.Y);
        return d.Y>0?R(r.Position.X,r.End.Y,r.End.X,r.End.Y+d.Y):R(r.Position.X,r.Position.Y+d.Y,r.End.X,r.Position.Y);
    }
    private static (byte[][,],float[][,]) Rasterize()
    {
        var c=Enumerable.Range(0,StationFloors).Select(_=>new byte[StationW,StationD]).ToArray();var lv=Enumerable.Range(0,StationFloors).Select(_=>new float[StationW,StationD]).ToArray();
        void Fill(int f,Rect2 r,byte k,Func<float,float>? level=null)
        {
            var (i0,j0,i1,j1)=Cells(r);
            for(int i=i0;i<i1;i++)for(int j=j0;j<j1;j++){c[f-B1][i,j]=k;if(level!=null)lv[f-B1][i,j]=level(StationCellMiddle(i,j).X);}
        }
        foreach(var (_,f,r) in StationRooms)Fill(f,r.Grow(-WallHalf),Open);
        foreach(var r in StationWell)Fill(F2,r,Drop);
        foreach(var (_,r) in StationGaps)Fill(F2,r,Open);
        foreach(var (f,r) in StationOpenings)Fill(f,r,Open);
        foreach(var d in StationDoors){foreach(var r in d.Openings)Fill(d.Floor,r,Open);foreach(var r in d.Leaves)Fill(d.Floor,r,Leaf);}
        foreach(var (_,r,west,east) in StationGrounds)Fill(F1,r,Open,x=>west+(east-west)*(x-r.Position.X)/r.Size.X);
        foreach(var (_,f,r,_) in StationBlocks)Fill(f,r,Blocked);
        foreach(var (_,f,r) in StationJammed)Fill(f,r,Blocked);
        foreach(var car in StationCars)
        {
            Fill(F1,R(car.X0,CarSouth,car.X1,CarNorth),Blocked);if(car.Doors.Length==0)continue;
            Fill(F1,R(car.X0+WallHalf,CarSouth+WallHalf,car.X1-WallHalf,CarNorth-WallHalf),Open,x=>CarLevel(car,x));
            foreach(float d in car.Doors)Fill(F1,R(d-1,CarSouth,d+1,CarSouth+WallHalf),Open,x=>CarLevel(car,x));
        }
        foreach(var s in StationStairs)
        {
            var well=StairWell(s);
            Fill(s.Floor+1,well.Grow(WallHalf),Rock);Fill(s.Floor+1,End(well,s.Top,s.Foot),Open);Fill(s.Floor+1,well,Hole);
            Fill(s.Floor,well.Grow(WallHalf),Rock);Fill(s.Floor,End(well,s.Foot,s.Top),Open);Fill(s.Floor,well,Ramp);
        }
        return (c,lv);
    }
    // The cells that pass a test as few rectangles, in metres.
    public static List<Rect2> StationRects(Func<int,int,bool> kind)
    {
        var used=new bool[StationW,StationD];var rects=new List<Rect2>();
        for(int j=0;j<StationD;j++)for(int i=0;i<StationW;i++)
        {
            if(used[i,j]||!kind(i,j))continue;
            int w=1;while(i+w<StationW&&!used[i+w,j]&&kind(i+w,j))w++;
            int h=1;while(j+h<StationD&&Enumerable.Range(i,w).All(x=>!used[x,j+h]&&kind(x,j+h)))h++;
            for(int x=i;x<i+w;x++)for(int y=j;y<j+h;y++)used[x,y]=true;
            rects.Add(new Rect2(StationX0+i*StationCell,StationZ0+j*StationCell,w*StationCell,h*StationCell));
        }
        return rects;
    }
    // Which room a place is in, and a robot's patrol loop scaled to it, as Room() scales Tunnel Mountain's to its trail: outside, a platform,
    // the track bed or an old car stands for its room.
    public static (string Name,int Floor,Rect2 Area)? StationRoomAt(Vector2 at,int floor)=>StationRooms.Where(r=>r.Floor==floor&&r.Area.HasPoint(at)).Cast<(string,int,Rect2)?>().FirstOrDefault();
    public static float StationReach(Vector2 at,int floor)
    {
        Rect2? area=StationRoomAt(at,floor)?.Area;
        if(area==null&&floor==F1)area=StationCars.Where(c=>c.Doors.Length>0&&at.X>c.X0&&at.X<c.X1&&at.Y>CarSouth&&at.Y<CarNorth).Select(c=>(Rect2?)R(c.X0,CarSouth,c.X1,CarNorth)).FirstOrDefault()
            ??StationGrounds.Where(g=>g.Area.HasPoint(at)).Select(g=>(Rect2?)g.Area).FirstOrDefault();
        return area is {} r?Mathf.Clamp(Math.Min(r.Size.X,r.Size.Y)/2/3.5f,.35f,1):.35f;
    }
    // The whole inside, under one plain Node3D at the origin so that its parts' From and To are the game's own coordinates; Game adds it and
    // then Merge() bakes it as it does the valley.
    public Node3D Station()
    {
        var root=new Node3D{Name="Hoshikawa Station",Visible=false};
        Material plaster=Mat(new("c9bfa9")),concrete=Mat(new("8e877b")),tiles=Mat(new("a69c88")),screed=Mat(new("6d685f")),ceiling=Mat(new("57534c")),
            steel=Mat(new("5d6468")),rust=Mat(new("7b5a44")),timber=Mat(new("6a5038")),shutter=Mat(new("77746b")),rubble=Mat(new("807a70")),
            city=Mat(new("2a8fb8"),.45f),glass=Mat(new("8fa39d"),.15f),sign=Mat(new("1d4f91"),.25f),white=Mat(new("f3eee4"),.4f),
            ballast=Mat(new("5f5a52")),sleeper=Mat(new("4a3c30")),rail=Mat(new("8a8d8e")),paint=Mat(new("3f6b5a")),amber=Mat(new("e0a040"),.9f),dark=Mat(new("1e1d1b"));
        Vector3 At(Rect2 r,float y,int floor)=>StationPoint(r.GetCenter(),floor)+Vector3.Up*y;
        MeshInstance3D Slab(string name,Rect2 r,int floor,float y0,float y1,Material look,bool solid=true)=>Box(root,name,At(r,(y0+y1)/2,floor),new(r.Size.X,y1-y0,r.Size.Y),look,solid);
        bool Building(int i,int j)=>StationBuilding.HasPoint(StationCellMiddle(i,j));
        float Under=-BedDepth-.4f;
        var b1=StationCells[B1-B1];
        foreach(var r in StationRects((i,j)=>Building(i,j)&&b1[i,j]==Rock))Slab("Station wall",r,B1,0,Ceiling,concrete);
        foreach(var r in StationRects((i,j)=>Building(i,j)&&b1[i,j]!=Hole))Slab("Station floor",r,B1,-.4f,0,screed);
        // 1F: the building's walls and floor; outside, earth and retaining walls from under the track bed up to the train shed's roof, and
        // the platforms and the bed laid as they stand.
        var f1=StationCells[F1-B1];
        foreach(var r in StationRects((i,j)=>Building(i,j)&&f1[i,j]==Rock))Slab("Station wall",r,F1,0,Ceiling,plaster);
        // Under 2F's own openings outside, the stair up to the footbridge's top, a wall stops at 1F's ceiling.
        foreach(var r in StationRects((i,j)=>!Building(i,j)&&f1[i,j]==Rock&&StationCells[F2-B1][i,j]==Rock))Slab("Shed wall",r,F1,Under,Storey+Ceiling,concrete);
        foreach(var r in StationRects((i,j)=>!Building(i,j)&&f1[i,j]==Rock&&StationCells[F2-B1][i,j]!=Rock))Slab("Shed wall",r,F1,Under,Ceiling,concrete);
        foreach(var r in StationRects((i,j)=>Building(i,j)&&f1[i,j]!=Hole))Slab("Station floor",r,F1,-.4f,0,tiles);
        foreach(var (name,r,west,east) in StationGrounds)
        {
            if(west==east){Slab(name,r,F1,Under,west,west<0?ballast:concrete);continue;}
            // A ramp, its slab pitched from its west end up to its east, on fillers stepped under it so nothing walks beneath.
            float rise=east-west,run=r.Size.X;Box(root,name,At(r,(west+east)/2-.2f,F1),new(Mathf.Sqrt(run*run+rise*rise),.4f,r.Size.Y),concrete,true).Rotation=new(0,0,Mathf.Atan2(rise,run));
            for(int k=0;k<4;k++)Slab(name+" fill",R(r.Position.X+k*run/4,r.Position.Y,r.Position.X+(k+1)*run/4,r.End.Y),F1,Under,west+rise*k/4,concrete);
        }
        // The old tracks' rails and sleepers on the bed, under track 1's old train and along tracks 2 and 3.
        foreach(float z in new[]{44.5f,49.5f,64.5f})
        {
            for(float x=-13.6f;x<148.4f;x+=1.2f)Box(root,"Sleeper",StationPoint(x,z,F1)+Vector3.Up*(-BedDepth+.06f),new(.25f,.12f,2.4f),sleeper);
            foreach(float s in new[]{-.53f,.53f})Box(root,"Rail",StationPoint(67.5f,z+s,F1)+Vector3.Up*(-BedDepth+.17f),new(162,.1f,.08f),rail);
        }
        // 2F: its walls, but for the railings round the open well, and its floor, but over the well and the stair wells; outside, only the
        // footbridge and the stair up to it, under one roof over the whole shed.
        var f2=StationCells[F2-B1];var near=new bool[StationW,StationD];var well=new bool[StationW,StationD];
        for(int i=0;i<StationW;i++)for(int j=0;j<StationD;j++)
        {
            if(f2[i,j]==Rock)continue;
            for(int a=Math.Max(0,i-2);a<=Math.Min(StationW-1,i+2);a++)for(int b=Math.Max(0,j-2);b<=Math.Min(StationD-1,j+2);b++){near[a,b]=true;if(f2[i,j]==Drop)well[a,b]=true;}
        }
        foreach(var r in StationRects((i,j)=>f2[i,j]==Rock&&(Building(i,j)||near[i,j])&&!well[i,j]))Slab("Station wall",r,F2,0,Ceiling,plaster);
        foreach(var r in StationRects((i,j)=>f2[i,j]==Rock&&well[i,j]))Slab("Railing",r,F2,0,Railing,plaster);
        foreach(var r in StationRects((i,j)=>f2[i,j]!=Hole&&f2[i,j]!=Drop&&(Building(i,j)||near[i,j])))Slab("Station floor",r,F2,-.4f,0,tiles);
        Slab("Station roof",R(StationX0,StationZ0,StationX0+StationW*StationCell,StationZ0+StationD*StationCell),F2,Ceiling,Storey,ceiling);
        foreach(var s in StationStairs)
        {
            // A slab pitched from the floor above at its top down to its foot, its upper face the walk.
            Vector3 top=StationPoint(s.Top,s.Floor+1),foot=StationPoint(s.Foot,s.Floor);var d=top-foot;
            var ramp=Box(root,s.Name,(top+foot)/2+Vector3.Down*.2f,new(2*s.Half,.4f,d.Length()+.3f),concrete,true);ramp.Basis=Basis.LookingAt(d,Vector3.Up);
            for(int i=0;i<16;i++){float t=(i+.5f)/16;Box(root,"Stair tread",foot+d*t+Vector3.Up*.01f,new(2*s.Half-.1f,.03f,.12f),steel).Basis=ramp.Basis;}
        }
        foreach(var (name,f,r,tall) in StationBlocks)
        {
            bool outside=!StationBuilding.Encloses(r);float y0=outside?Under:0,y1=StationTop(f,r,tall);
            if(name.StartsWith("B2"))
            {
                // City power, sealed: the lit shutter the occupied city keeps on its own doors.
                Slab(name,r,f,0,tall,steel);Slab(name+" glow",r.Grow(.03f),f,.4f,tall-.6f,city,false);
            }
            else if(name.EndsWith("collapse"))
            {
                Slab(name,r,f,0,tall,rubble);
                for(int i=0;i<5;i++){var p=At(r,.4f,f)+new Vector3((i%3-1)*r.Size.X*.3f,0,(i%2-.5f)*r.Size.Y*.6f);Box(root,"Rubble",p,new(1.2f,.8f+.2f*i,1),concrete).Rotation=new(0,i*.7f,.2f);}
            }
            else if(name=="Underpass stair")
            {
                // The stair down to the underpass, its well dark under parapets, barred across its mouth at the north until a later leg.
                var body=new StaticBody3D{Name=name,Position=At(r,(y0+y1)/2,f),CollisionMask=0};root.AddChild(body);body.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(r.Size.X,y1-y0,r.Size.Y)}});
                Slab(name+" well",r.Grow(-.2f),f,Under,.02f,dark,false);
                foreach(var side in new[]{R(r.Position.X,r.Position.Y,r.Position.X+.2f,r.End.Y),R(r.End.X-.2f,r.Position.Y,r.End.X,r.End.Y),R(r.Position.X,r.Position.Y,r.End.X,r.Position.Y+.2f)})Slab("Underpass parapet",side,f,0,1.1f,concrete,false);
                for(float x=r.Position.X+.15f;x<r.End.X;x+=.3f)Box(root,"Underpass bar",StationPoint(x,r.End.Y-.1f,f)+Vector3.Up*tall/2,new(.06f,tall,.06f),rust);
                Slab("Underpass rail",R(r.Position.X,r.End.Y-.2f,r.End.X,r.End.Y),f,tall-.1f,tall,rust,false);
            }
            else if(name=="Old track trolley")
            {
                // Tunnel Mountain's trolley again, run off the end of track 1 and left against the old line's gate.
                Piece(name,"trolley",StationPoint(r.GetCenter(),f)+Vector3.Up*(-BedDepth+TrolleyTop-1.82f),90,float.MaxValue,root);
            }
            else if(name=="Signal cabin")
            {
                Slab(name,r,f,y0,y1-.4f,timber);Slab(name+" roof",r.Grow(.3f),f,y1-.4f,y1,rust);
                Slab(name+" window",R(r.Position.X+1,r.End.Y-.02f,r.End.X-1,r.End.Y+.02f),f,1.4f,2.6f,glass,false);
            }
            else Slab(name,r,f,y0,y1,name=="Main door glass"?glass:name.StartsWith("Archive")||name.StartsWith("Store")||name=="Fallen canopy"?timber
                :name.StartsWith("Platform doors")?paint:name.Contains("gate")?rust:steel);
        }
        foreach(var (name,f,r) in StationJammed)
        {
            Slab(name,r,f,0,3,name=="Ticket gates"?steel:rust);Slab(name+" lintel",r,f,3,Ceiling,f==B1?concrete:plaster);
            if(name=="Ticket gates")for(float x=r.Position.X+.6f;x<r.End.X;x+=1.2f)Box(root,"Ticket gate lamp",StationPoint(x,r.GetCenter().Y,f)+Vector3.Up*1.05f,new(.3f,.06f,r.Size.Y+.04f),Mat(new("c25b4e"),.8f));
        }
        foreach(var (name,f,r) in StationWater)
            Box(root,name,At(r,.12f,f),new(r.Size.X,.04f,r.Size.Y),new StandardMaterial3D{AlbedoColor=new(.25f,.38f,.42f,.6f),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,Roughness=.08f,Metallic=.3f});
        foreach(var car in StationCars)OldCar(root,car,paint,rust,dark,glass);
        // The departure board hung over the concourse from the catwalk, its top the ledge a cell lies on.
        Slab("Departure board",R(72,14.6f,84,15.4f),F1,2.6f,Ceiling,dark);
        foreach(float s in new[]{14.55f,15.4f})Slab("Departure board lights",R(72.4f,s,83.6f,s+.05f),F1,3,4.2f,amber,false);
        foreach(var d in StationDoors)StationDoorPart(root,d,steel,shutter,timber);
        // Lintels over the doorways, and over the gates, whose leaves stand 3 m tall.
        foreach(var (f,r) in StationOpenings.Where(o=>Math.Max(o.Area.Size.X,o.Area.Size.Y)<6).Concat(StationDoors.Where(d=>d.Kind=="gate").SelectMany(d=>d.Openings.Select(o=>(d.Floor,o)))))
            Slab("Lintel",r,f,3,Ceiling,f==B1?concrete:plaster);
        foreach(var (text,f,at,toward) in StationSigns)Signboard(root,text,StationPoint(at,f),toward,sign,white);
        foreach(var (item,f,at) in StationPickups){var p=StationPoint(at,f)+Vector3.Up*StationGround(at,f);if(item=="pouch")Pouch(root,p,"Station pouch","Station pouch barrel");else Cell(root,p);}
        foreach(var (name,kind,f,a,b) in InsideLoads)Load(root,name,kind,StationPoint(a,f),StationPoint(b,f));
        foreach(var (name,foot,toward) in StoreShelves)Shelf(root,name,foot,toward,timber,steel);
        // The Starwells, Tunnel Mountain's well model again, and the doors out, a parcels door in the east wall and the main doors' glass
        // beyond their shutter.
        Piece("Machine room well","court_starwell",StationPoint(MachineWell,B1),0,2.2f,root);
        Piece("Lobby well","court_starwell",StationPoint(LobbyWell,F2),0,2.2f,root);
        Piece("Platform 2 well","court_starwell",StationPoint(PlatformWell,F1),0,2.2f,root);
        Slab("Parcels door",R(125.5f,8.4f,126.4f,11.6f),F1,0,2.8f,timber);
        // A plain light, unshadowed, so the boxes read; the valley's sun is hidden with the valley.
        root.AddChild(new DirectionalLight3D{Name="Station light",RotationDegrees=new(-58,-30,0),LightColor=new("e8e2d6"),LightEnergy=.7f,ShadowEnabled=false});
        return root;
    }
    // An old car of the local train on track 1: a doorless one solid, one with doors a shell on its floor, both built in a frame pitched
    // along the car, so the derailed car's floor runs from its west level to its east as StationCells has it.
    private static void OldCar(Node3D root,(string Name,float X0,float X1,float West,float East,float[] Doors) car,Material paint,Material rust,Material dark,Material glass)
    {
        float run=car.X1-car.X0,rise=car.East-car.West,pitch=Mathf.Atan2(rise,run),length=Mathf.Sqrt(run*run+rise*rise),deep=CarNorth-CarSouth;
        var frame=new Node3D{Name=car.Name,Position=StationPoint((car.X0+car.X1)/2,(CarSouth+CarNorth)/2,F1)+Vector3.Up*(car.West+car.East)/2,Rotation=new(0,0,pitch)};root.AddChild(frame);
        void Part(string name,Vector3 at,Vector3 size,Material look,bool solid=true)=>Box(frame,name,at,size,look,solid);
        Part("Car underframe",new(0,-1.9f,0),new(length,3,deep-.4f),dark);
        if(car.Doors.Length==0){Part("Car body",new(0,CarTall/2,0),new(length,CarTall,deep),paint);Part("Car roof",new(0,CarTall+.1f,0),new(length,.2f,deep+.1f),rust,false);return;}
        // The station's south is the frame's +z: the doors are in the south side, on the platform.
        Part("Car floor",new(0,-.2f,0),new(length,.4f,deep),dark);Part("Car roof",new(0,CarTall+.1f,0),new(length,.2f,deep+.1f),rust);
        Part("Car side",new(0,CarTall/2,-deep/2+WallHalf/2),new(length,CarTall,WallHalf),paint);
        foreach(float s in new[]{-1f,1f})Part("Car end",new(s*(length/2-WallHalf/2),CarTall/2,0),new(WallHalf,CarTall,deep),paint);
        var edges=new List<float>{car.X0};foreach(float d in car.Doors){edges.Add(d-1);edges.Add(d+1);}edges.Add(car.X1);
        float Local(float x)=>(x-(car.X0+car.X1)/2)/run*length;
        for(int k=0;k<edges.Count;k+=2)
        {
            float a=Local(edges[k]),b=Local(edges[k+1]);
            Part("Car side",new((a+b)/2,CarTall/2,deep/2-WallHalf/2),new(b-a,CarTall,WallHalf),paint);
            if(b-a>1.2f)Part("Car window",new((a+b)/2,1.7f,deep/2+.01f),new(b-a-.8f,.8f,.02f),glass,false);
        }
        foreach(float d in car.Doors)Part("Car door lintel",new(Local(d),(CarDoor+CarTall)/2,deep/2-WallHalf/2),new(2,CarTall-CarDoor,WallHalf),paint);
    }
    // A shelf standing with its front on its foot, its back to the wall: a body hinged along its front's foot that tips it across the aisle.
    private void Shelf(Node3D root,string name,Vector2 foot,Vector2 toward,Material timber,Material steel)
    {
        var along=new Vector3(toward.X,0,-toward.Y);var hinge=StationPoint(foot,F1);float yaw=Mathf.Atan2(along.X,along.Z);
        var body=new AnimatableBody3D{Name=name,Position=hinge,CollisionMask=0};root.AddChild(body);
        var at=new Vector3(0,ShelfTall/2,-ShelfDeep/2);var size=new Vector3(ShelfLong,ShelfTall,ShelfDeep);
        body.AddChild(new CollisionShape3D{Position=at,Shape=new BoxShape3D{Size=size}});
        body.AddChild(Combined("Shelf",timber,(at,size)));for(int k=1;k<5;k++)body.AddChild(Combined("Shelf board",steel,(new(0,k*ShelfTall/5,.02f),new(ShelfLong-.1f,.05f,.04f))));
        var row=new Part(name,"shelf",body,hinge+along*ShelfTall/2,hinge,0,Mathf.Pi/2,yaw,ShelfTall,ShelfLong);row.Swing(0);Parts.Add(row);
    }
    // A door's leaves under one moving body: a plate hinged at its foot that falls flat, a gate hinged at one end that swings about the
    // vertical, or shutters that rise into the ceiling.
    private void StationDoorPart(Node3D root,StationDoor d,Material steel,Material shutter,Material timber)
    {
        var from=StationPoint(d.From,d.Floor);var to=StationPoint(d.To,d.Floor);var leaf=d.Leaves[0];
        if(d.Kind=="shutter")
        {
            var body=new AnimatableBody3D{Name=d.Name,Position=StationPoint(0,0,d.Floor),CollisionMask=0};root.AddChild(body);
            foreach(var r in d.Leaves)
            {
                var size=new Vector3(r.Size.X,Ceiling,r.Size.Y);var at=StationPoint(r.GetCenter(),d.Floor)-body.Position+Vector3.Up*Ceiling/2;
                body.AddChild(new CollisionShape3D{Position=at,Shape=new BoxShape3D{Size=size}});body.AddChild(Combined("Shutter",shutter,(at,size)));
                for(float y=.3f;y<Ceiling;y+=.3f)body.AddChild(Combined("Shutter slat",steel,(new(at.X,y,at.Z),new(size.X+.02f,.04f,size.Z+.02f))));
            }
            var part=new Part(d.Name,d.Kind,body,from,to,0,Ceiling-.2f);part.Swing(0);Parts.Add(part);return;
        }
        bool alongZ=leaf.Size.Y>leaf.Size.X;float length=alongZ?leaf.Size.Y:leaf.Size.X;
        if(d.Kind=="plate")
        {
            // Hinged at its east foot, sunk so that it falls east to lie flush with the floor, a step Mio walks over without a stair.
            var hinge=StationPoint(leaf.End.X,leaf.GetCenter().Y,d.Floor)+Vector3.Down*.17f;var body=new AnimatableBody3D{Name=d.Name,Position=hinge,CollisionMask=0};root.AddChild(body);
            var size=new Vector3(length,Ceiling-.2f,.2f);var at=new Vector3(0,size.Y/2,-.1f);
            body.AddChild(new CollisionShape3D{Position=at,Shape=new BoxShape3D{Size=size}});body.AddChild(Combined("Plate",steel,(at,size),(at+new Vector3(0,0,-.12f),new(length-.4f,.12f,.06f))));
            var part=new Part(d.Name,d.Kind,body,from,to,0,Mathf.Pi/2,Mathf.Pi/2);part.Swing(0);Parts.Add(part);return;
        }
        // A gate hinged at its leaf's south or west end, swinging away from the side it is worked from.
        var hingeAt=alongZ?new Vector2(leaf.GetCenter().X,leaf.Position.Y):new Vector2(leaf.Position.X,leaf.GetCenter().Y);
        var gate=new AnimatableBody3D{Name=d.Name,Position=StationPoint(hingeAt,d.Floor),CollisionMask=0};root.AddChild(gate);
        var leafSize=new Vector3(.2f,3,length);var mid=new Vector3(0,1.5f,length/2);
        gate.AddChild(new CollisionShape3D{Position=mid,Shape=new BoxShape3D{Size=leafSize}});gate.AddChild(Combined("Gate leaf",d.Kind=="gate"&&d.Name=="Parcels counter"?timber:steel,(mid,leafSize)));
        float closed=alongZ?Mathf.Pi:Mathf.Pi/2,away=Mathf.Atan2(to.X-from.X,to.Z-from.Z);
        var row=new Part(d.Name,d.Kind,gate,from,to,0,Mathf.Wrap(away-closed,-Mathf.Pi,Mathf.Pi),closed);row.Swing(0);Parts.Add(row);
    }
    // A board hung from the ceiling on two rods, its local Z along the way it points: its words on both faces and its arrow through it.
    private static void Signboard(Node3D root,string text,Vector3 at,float toward,Material board,Material white)
    {
        var n=new Node3D{Name="Signboard "+text,Position=at+Vector3.Up*3.2f,Rotation=new(0,Mathf.Pi-Mathf.DegToRad(toward),0)};root.AddChild(n);
        Box(n,"Signboard",Vector3.Zero,new(.08f,.62f,2.6f),board);
        foreach(float s in new[]{-.9f,.9f})Box(n,"Signboard rod",new(0,.86f,s),new(.03f,1.1f,.03f),board);
        Box(n,"Arrow",new(0,-.15f,0),new(.1f,.07f,1),white);
        foreach(float s in new[]{-1f,1f})Box(n,"Arrow head",new(0,-.15f+s*.12f,.37f),new(.1f,.07f,.36f),white).Rotation=new(s*.75f,0,0);
        foreach(float s in new[]{-1f,1f})n.AddChild(new Label3D{Text=text,Position=new(s*.05f,.13f,0),Rotation=new(0,s*Mathf.Pi/2,0),FontSize=36,PixelSize=.0055f,Modulate=new("f3eee4"),OutlineSize=0,DoubleSided=false});
    }
}
