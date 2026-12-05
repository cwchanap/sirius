using Godot;
namespace Hoshikawa;

// Into and out of Hoshikawa Station's inside (World.Station()), through the parcels door, the main doors once leg 1 opens them and S5 on
// the old line once the signal cabin's lever does: each a blackout, the valley hidden while Mio is inside. Its floors stack, so what found
// the ground with World.Height() asks Floor() instead, a ray down to whatever floor is under it.
public partial class Game
{
    public Node3D Station=null!;
    public bool InsideStation=>Hoshikawa.World.InsideStation(Player.GlobalPosition.X,Player.GlobalPosition.Z);
    private bool continued;
    public void EnterStation(string door)
    {
        var exit=Hoshikawa.World.StationExits.Single(e=>e.Name==door);ShowStation(true);
        Place(Hoshikawa.World.StationPoint(exit.Landing,exit.Floor)+Vector3.Up*(Hoshikawa.World.StationGround(exit.Landing,exit.Floor)+.1f),Mathf.Pi-Mathf.DegToRad(exit.Facing),-Mathf.DegToRad(exit.Facing));
        spring.SpringLength=5.5f;Blackout=1;
    }
    private void LeaveStation(Hoshikawa.World.StationExit exit)
    {
        ShowStation(false);Place(new(exit.Out.X,Hoshikawa.World.Height(exit.Out.X,exit.Out.Y)+.1f,exit.Out.Y),Mathf.Pi-Mathf.DegToRad(exit.OutFacing),-Mathf.DegToRad(exit.OutFacing));
        spring.SpringLength=7.5f;Blackout=1;
    }
    // Outside, the main doors' bar and S5's leaf show what the inside has opened.
    private void ShowStation(bool inside)
    {
        World.Visible=!inside;Station.Visible=inside;World.StationDoorBar.Visible=!Opened.Contains("Main doors");
        World.S5Shut.Visible=!Opened.Contains("Old line gate");World.S5Open.Visible=Opened.Contains("Old line gate");
    }
    private Hoshikawa.World.StationExit? StationExitHere()=>InsideStation?Hoshikawa.World.StationExits.FirstOrDefault(e=>(e.After==null||Opened.Contains(e.After))
        &&(Hoshikawa.World.StationPoint(e.At,e.Floor)+Vector3.Up*Hoshikawa.World.StationGround(e.At,e.Floor)).DistanceTo(Player.GlobalPosition)<2.2f):null;
    // Outside, a door out that the inside opens leads back in once it is open: the main doors and S5. The parcels door's way in is World.Doors'
    // key door.
    private Hoshikawa.World.StationExit? StationEntryHere()=>InsideStation?null:Hoshikawa.World.StationExits.FirstOrDefault(e=>e.After!=null&&Opened.Contains(e.After)
        &&new Vector2(Player.GlobalPosition.X,Player.GlobalPosition.Z).DistanceTo(e.Door)<2.2f);
    private Vector3 MainDoorsOutside{get{var door=Hoshikawa.World.StationExits.Single(e=>e.After=="Main doors").Door;return new(door.X,Hoshikawa.World.Height(door.X,door.Y),door.Y);}}
    // Inside, a robot on another floor is out of her reach however near it is through the ceiling, so lock-on and the target panel pass over it.
    private bool SameFloor(Enemy e)=>!InsideStation||Hoshikawa.World.StationFloor(e.GlobalPosition)==Hoshikawa.World.StationFloor(Player.GlobalPosition);
    // The places inside that Mio has reached, which move the objective on: the Starwells she has stood at and the underpass. Leg 1 opens the
    // main doors, leg 2 climbs the grand stair to the Lobby's and crosses to Platform 2's, leg 3 goes down to the underpass and on to the
    // signal cabin, and once its lever has brought the freight train in the station ends, for now, at the train.
    public readonly HashSet<string> Reached=new();
    // A later place counts before an earlier one, which she can pass without standing at it.
    private int StationStage=>!Opened.Contains("Main doors")?0:LeverPulled?5:Reached.Contains("Underpass")?4:Reached.Contains("Platform 2")?3:Reached.Contains("Lobby")?2:1;
    private string StationObjective=>StationStage switch{0=>"Open the station's main doors",1=>"Climb the grand stair",2=>"Cross to platform 2",3=>"Take the underpass stair",
        4=>"Pull the signal cabin's lever",_=>"Go to the freight train"};
    private Vector3 StationObjectivePosition=>StationStage switch{0=>World.Parts.Single(p=>p.Name=="Main doors").From,
        1=>Hoshikawa.World.StationPoint(Hoshikawa.World.GrandStairFoot,Hoshikawa.World.F1),2=>Hoshikawa.World.StationPoint(Hoshikawa.World.PlatformWell,Hoshikawa.World.F1),
        3=>Hoshikawa.World.StationPoint(Hoshikawa.World.UnderpassMouth,Hoshikawa.World.F1),4=>Hoshikawa.World.StationPoint(Hoshikawa.World.LeverAt,Hoshikawa.World.F2),
        _=>Hoshikawa.World.StationPoint(Hoshikawa.World.TrainEnd,Hoshikawa.World.F1)};
    private void StationProgress(float dt)
    {
        if(arriving){PlaceTrain(Math.Min(1,TrainShare+dt/Hoshikawa.World.TrainTime));arriving=TrainShare<1;}
        if(!InsideStation)return;
        var p=Player.GlobalPosition;if(SavePointHere is var here and >=0)Reached.Add(Hoshikawa.World.SavePoints[here].Place);
        if(Hoshikawa.World.StationRoomAt(Hoshikawa.World.StationFrame(p),Hoshikawa.World.StationFloor(p))?.Name=="Underpass")Reached.Add("Underpass");
        if(!continued&&StationStage==5&&TrainShare>=1&&p.DistanceTo(StationObjectivePosition)<4){continued=true;Toast("TO BE CONTINUED",seconds:6);}
    }
    // The signal cabin's lever: pulled, it opens the rail gates, turns the departure signal red, calls platform 2's robots away, lets S4 be let
    // down and, once the rail gates stand open, brings the freight train in on track 2 to stand at the signal. Opened keeps it pulled, and
    // Retry() and Rest() the train stopped, until a restart.
    public bool LeverPulled=>Opened.Contains(Hoshikawa.World.LeverName);
    public float TrainShare{get;private set;}
    private bool arriving;
    // The lever's and the rail gates' swing, kept off opening, which S4 would take over if let down within those 2.4 s: a restart stops both.
    private Tween? railing;
    private void PullLever(World.Part lever)
    {
        Opened.Add(lever.Name);railing=CreateTween().SetParallel();
        railing.TweenMethod(Callable.From<float>(lever.Swing),lever.Closed,lever.Open,.5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        foreach(var gate in World.Parts.Where(p=>p.Kind=="rail"))
        {Opened.Add(gate.Name);railing.TweenMethod(Callable.From<float>(gate.Swing),gate.Closed,gate.Open,2.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);}
        Signal(true);foreach(var e in Enemies.Where(e=>!e.Gone&&OnPlatform2(e.Home)))e.Leave();
        Sound("slam");CameraShake=.2f;Toast("THE DEPARTURE SIGNAL TURNS RED",seconds:4);
        railing.Finished+=()=>arriving=true;
    }
    private static bool OnPlatform2(Vector3 p)=>Hoshikawa.World.InsideStation(p.X,p.Z)&&Hoshikawa.World.StationFloor(p)==Hoshikawa.World.F1&&Hoshikawa.World.BossRoom.HasPoint(Hoshikawa.World.StationFrame(p));
    private void Signal(bool red){World.SignalGreen.Visible=!red;World.SignalRed.Visible=red;}
    // The train a share t of the way in, solid once it has stopped; should Mio stand where it stops, she steps out to its nearer side. Only
    // on 1F: the underpass runs under track 2 on B1, and the gallery over it on 2F.
    private void PlaceTrain(float t)
    {
        TrainShare=t;var train=World.Train;train.Visible=t>0;train.Position=Hoshikawa.World.TrainAt(t);train.CollisionLayer=t<1?0u:1;
        var p=Player.GlobalPosition;var at=Hoshikawa.World.StationFrame(p);
        if(t<1||!InsideStation||!Hoshikawa.World.TrainFootprint.HasPoint(at)||Hoshikawa.World.StationFloor(p)!=Hoshikawa.World.F1)return;
        float z=at.Y>Hoshikawa.World.TrainZ?Hoshikawa.World.TrainZ+Hoshikawa.World.TrainWide/2+.4f:Hoshikawa.World.TrainZ-Hoshikawa.World.TrainWide/2-.4f;
        Player.GlobalPosition=Hoshikawa.World.StationPoint(at.X,z,Hoshikawa.World.F1)+Vector3.Up*(.1f-Hoshikawa.World.BedDepth);
    }
    // Back as the lever left it after a defeat or a rest; as built after a restart.
    private void ResetStation(bool keep)
    {
        arriving=false;Signal(keep&&LeverPulled);PlaceTrain(keep&&LeverPulled?1:0);if(!keep){continued=false;railing?.Kill();}
    }
    // The floor under p: the valley's ground outside, and inside the station the first floor a ray meets below p.
    public float Floor(Vector3 p)
    {
        if(!Hoshikawa.World.InsideStation(p.X,p.Z))return Hoshikawa.World.Height(p.X,p.Z);
        var hit=GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(p+Vector3.Up*1.2f,p+Vector3.Down*6,1));
        return hit.Count>0?((Vector3)hit["position"]).Y:p.Y;
    }
}
