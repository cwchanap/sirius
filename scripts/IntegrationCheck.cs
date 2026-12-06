using Godot;
namespace Hoshikawa;

// A single runnable, in-engine check exercises the real controller, physics and mission flow.
public static class IntegrationCheck
{
    public static async Task Run(Game g)
    {
        void Check(bool ok,string message){if(!ok)throw new Exception(message);GD.Print("CHECK "+message);}
        var held=new HashSet<string>();
        // Stamina is checked on its own below; elsewhere it stays full, or the runs across the valley would crawl through their frame budgets.
        bool tireless=true;
        void Hold(string action){held.Add(action);Input.ActionPress(action);}
        void Release(string action){held.Remove(action);Input.ActionRelease(action);}
        async Task Frames(int count)
        {
            for(int i=0;i<count;i++)
            {
                // OS focus changes release injected actions too; keep the test's intended holds alive.
                foreach(string action in held)if(!Input.IsActionPressed(action))
                {GD.Print("TEST_INPUT_RESTORE "+action);Input.ActionPress(action);}
                if(tireless)g.Player.Stamina=g.Player.MaxStamina;
                await g.ToSignal(g.GetTree(),SceneTree.SignalName.PhysicsFrame);
            }
        }
        async Task Press(string action,int frames=1)
        {Hold(action);await Frames(frames);Release(action);await Frames(2);}
        void Place(Player p,Vector3 pos){p.GlobalPosition=pos;p.Velocity=Vector3.Zero;}
        var regions=g.World.Buildings.GroupBy(b=>Hoshikawa.World.RegionAt(b.Position)).ToDictionary(r=>r.Key,r=>r.Count());
        Check(regions.Count==3&&regions["Hoshikawa"]==7&&regions["Old Relay Road"]==1&&regions["Komorebi"]==5,
            "seven Hoshikawa buildings, Mio's house among them, the old teahouse on the relay road and five Komorebi buildings");
        var gravel=g.World.GetNodeOrNull<MeshInstance3D>("Freight yard gravel");
        var gravelArrays=gravel?.Mesh is ArrayMesh gravelMesh?gravelMesh.SurfaceGetArrays(0):null;
        var gravelVertices=gravelArrays==null?Array.Empty<Vector3>():gravelArrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
        var gravelIndices=gravelArrays==null?Array.Empty<int>():gravelArrays[(int)Godot.Mesh.ArrayType.Index].AsInt32Array();
        bool gravelFollows=gravelIndices.Length>0&&Enumerable.Range(0,gravelIndices.Length/3).All(i=>
        {
            var p=(gravelVertices[gravelIndices[3*i]]+gravelVertices[gravelIndices[3*i+1]]+gravelVertices[gravelIndices[3*i+2]])/3;
            return Math.Abs(p.Y-Hoshikawa.World.MeshHeight(p.X,p.Z)-.03f)<.003f;
        });
        bool GravelCovers(Vector2 point)
        {
            for(int i=0;i<gravelIndices.Length;i+=3)
            {
                var av=gravelVertices[gravelIndices[i]];var bv=gravelVertices[gravelIndices[i+1]];var cv=gravelVertices[gravelIndices[i+2]];
                var a=new Vector2(av.X,av.Z);var b=new Vector2(bv.X,bv.Z);var c=new Vector2(cv.X,cv.Z);
                float ab=(b-a).Cross(point-a),bc=(c-b).Cross(point-b),ca=(a-c).Cross(point-c);
                if(ab>=0&&bc>=0&&ca>=0||ab<=0&&bc<=0&&ca<=0)return true;
            }
            return false;
        }
        Check(gravel!=null&&gravelVertices.Length>0&&gravelFollows&&gravelVertices.Min(v=>v.X)<=558&&gravelVertices.Max(v=>v.X)>=628
            &&gravelVertices.Min(v=>v.Z)<=-160&&gravelVertices.Max(v=>v.Z)>=-108&&!gravel.GetChildren().OfType<CollisionObject3D>().Any()
            &&new[]{new Vector2(561.5f,-124.1f),new Vector2(561.5f,-128.1f),new Vector2(611.5f,-116.5f)}.All(GravelCovers),
            $"the yard gravel covers the dock and Warehouse 2 floor on the rendered terrain without a collider ({gravelVertices.Length} vertices, aligned={gravelFollows})");
        var dock=g.World.GetNodeOrNull<MeshInstance3D>("Loading dock paving");
        var dockFaces=dock?.Mesh?.GetFaces().Select(p=>dock.ToGlobal(p)).ToArray()??Array.Empty<Vector3>();
        bool dockFollows=dockFaces.Length>0&&Enumerable.Range(0,dockFaces.Length/3).All(i=>
        {
            var p=(dockFaces[3*i]+dockFaces[3*i+1]+dockFaces[3*i+2])/3;
            return Math.Abs(p.Y-Hoshikawa.World.MeshHeight(p.X,p.Z)-.06f)<.003f;
        });
        Check(dock!=null&&dock.Visible&&dockFollows&&!dock.GetChildren().OfType<CollisionObject3D>().Any()
            &&dockFaces.Min(v=>v.X)<=558&&dockFaces.Max(v=>v.X)>=564&&dockFaces.Min(v=>v.Z)<=-154&&dockFaces.Max(v=>v.Z)>=-124,
            $"the dock paving follows terrain above the gravel and below the parcels paving (aligned={dockFollows})");
        var collapsedPortals=ActorVisual.Descendants(g.World).OfType<MeshInstance3D>().Where(m=>m.Mesh.ResourcePath.StartsWith("res://assets/models/tunnel_portal.glb")).ToArray();
        bool OpenMouth(string name,Vector2 at)
        {
            var portal=g.World.GetNodeOrNull<Node3D>(name);var dark=portal?.GetNodeOrNull<MeshInstance3D>("Tunnel darkness");
            if(portal==null||dark?.Mesh is not BoxMesh box)return false;
            var frame=new[]{"Tunnel portal left","Tunnel portal right","Tunnel portal lintel"}.Select(n=>portal.GetNodeOrNull<MeshInstance3D>(n)).ToArray();
            return new Vector2(dark.GlobalPosition.X,dark.GlobalPosition.Z).DistanceTo(at)<.5f&&box.Size.X>=3.3f&&box.Size.Y>=4f&&box.Size.Z<=.2f
                &&dark.MaterialOverride is StandardMaterial3D{AlbedoColor.R:<.1f,AlbedoColor.G:<.1f,AlbedoColor.B:<.15f}
                &&ActorVisual.Descendants(dark).OfType<CollisionShape3D>().Any(s=>s.Shape is BoxShape3D solid&&solid.Size.X>=3.3f&&solid.Size.Y>=4f)
                &&frame.All(n=>n?.Mesh is BoxMesh);
        }
        Check(collapsedPortals.Length==4&&OpenMouth("Station tunnel west mouth",new(137.1f,-176))&&OpenMouth("Station tunnel east mouth",new(377,-149.5f)),
            "the two working Station tunnel mouths are stone-framed dark openings, while only the four collapsed portals keep the rubble-filled arch");
        var houses=Hoshikawa.World.Hamlet.Concat(Hoshikawa.World.KomorebiHouses).Append(Hoshikawa.World.OldTeahouse).ToArray();
        foreach(var (name,at,size,yaw,_) in houses)
        {
            var b=g.World.Buildings.Single(n=>n.Name==name);
            Check(new[]{-1f,1f}.SelectMany(sx=>new[]{-1f,1f}.Select(sz=>b.ToGlobal(new Vector3(sx*size.X/2,0,sz*size.Z/2))))
                .All(c=>Math.Abs(Hoshikawa.World.Height(c.X,c.Z)-b.GlobalPosition.Y)<.05f),name+" sits on a level pad");
        }
        foreach(var (name,_,_,_,style) in houses)
        {
            var b=g.World.Buildings.Single(n=>n.Name==name);
            var mesh=ActorVisual.Descendants(b.GetNode("Tripo "+style)).OfType<MeshInstance3D>().Single();var box=b.GlobalTransform.AffineInverse()*mesh.GlobalTransform*mesh.GetAabb();int tris=mesh.Mesh.GetFaces().Length/3;
            var foot=mesh.Mesh.GetFaces().Select(v=>mesh.GlobalTransform*v).Where(v=>v.Y<b.GlobalPosition.Y+.1f).ToArray();
            Check(tris<20000&&mesh.MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,NormalEnabled:true,AlbedoColor.R:>1}&&Math.Abs(box.Position.Y)<.05f&&box.Size.Y>6
                &&foot.Length>0&&foot.All(v=>Math.Abs(Hoshikawa.World.Height(v.X,v.Z)-b.GlobalPosition.Y)<.05f),$"{name} is Tripo's textured {style}, brightened, and its footprint stands on its level pad, {tris} triangles");
        }
        foreach(var (name,_,_,_,_) in houses)
        {
            // Casting up from the sign's top edge, the first roof face met must be an underside (normal down), not the slab's top.
            // No roof overhead fails too: these signs hang from the eaves, and a corner poked right through the roof also meets nothing.
            var b=g.World.Buildings.Single(n=>n.Name==name);var sign=b.GetNode<MeshInstance3D>("Hanging shop sign");var size=((BoxMesh)sign.Mesh).Size;
            var faces=ActorVisual.Descendants(b).OfType<MeshInstance3D>().Where(m=>m.Mesh is ArrayMesh).SelectMany(m=>m.Mesh.GetFaces().Select(v=>m.GlobalTransform*v)).ToArray();
            Check(new[]{-1f,0,1f}.All(s=>{var p=sign.GlobalTransform*new Vector3(s*size.X/2,size.Y/2,0);float best=float.MaxValue;bool under=false;
                for(int i=0;i<faces.Length;i+=3)if(Geometry3D.RayIntersectsTriangle(p,Vector3.Up,faces[i],faces[i+1],faces[i+2]) is {VariantType:Variant.Type.Vector3} hit&&hit.AsVector3().Y-p.Y<best)
                {best=hit.AsVector3().Y-p.Y;under=(faces[i+2]-faces[i]).Cross(faces[i+1]-faces[i]).Y<0;}
                return under;}),name+" sign hangs under its eaves, clear of the roof");
        }
        Check(Hoshikawa.World.Height(Hoshikawa.World.BrookX(30),30)<-.8f,"brook channel is carved");
        Vector3 MeshVertex(int x,int z)=>new(x,Hoshikawa.World.Height(x,z),z);
        float steepest=0;
        for(int z=2;z<54;z++)for(int x=(int)Hoshikawa.World.BrookX(z)-3;x<=(int)Hoshikawa.World.BrookX(z)+3;x++)
            foreach(var (a,b,c) in new[]{(MeshVertex(x,z),MeshVertex(x+1,z),MeshVertex(x,z+1)),(MeshVertex(x+1,z),MeshVertex(x+1,z+1),MeshVertex(x,z+1))})
                steepest=Math.Max(steepest,Mathf.RadToDeg((c-a).Cross(b-a).AngleTo(Vector3.Up)));
        Check(steepest<=40,$"brook banks stay climbable (steepest mesh face {steepest:F1} degrees)");
        Check(Math.Abs(Hoshikawa.World.Height(-1,63)-Hoshikawa.World.ShrineLevel)<.05f,"shrine plateau is level");
        float mound=0;
        for(int z=46;z<80;z++)for(int x=-18;x<17;x++)if(new Vector2(x,z).DistanceTo(Hoshikawa.World.ShrineCenter)<16)
            foreach(var (a,b,c) in new[]{(MeshVertex(x,z),MeshVertex(x+1,z),MeshVertex(x,z+1)),(MeshVertex(x+1,z),MeshVertex(x+1,z+1),MeshVertex(x,z+1))})
                mound=Math.Max(mound,Mathf.RadToDeg((c-a).Cross(b-a).AngleTo(Vector3.Up)));
        Check(mound<=25,$"shrine mound ramps stay under 25 degrees (steepest mesh face {mound:F1})");
        // The rendered terrain is 1 m triangles, so the water's edge is compared against the chords, not Height() itself.
        float MeshHeight(float x,float z)=>Hoshikawa.World.MeshHeight(x,z);
        var brookFaces=g.World.GetNode<MeshInstance3D>("Hoshikawa brook").Mesh.GetFaces();float hover=-9;Vector3 hoverAt=default;
        // The strip's sides are the lengthwise edges only one triangle uses; the rest lie over open water.
        var sides=Enumerable.Range(0,brookFaces.Length).Select(i=>(brookFaces[i],brookFaces[i/3*3+(i+1)%3])).Where(e=>Math.Abs(e.Item1.Z-e.Item2.Z)>=.5f)
            .Select(e=>e.Item1.Z<e.Item2.Z?e:(e.Item2,e.Item1)).GroupBy(e=>e).Where(e=>e.Count()==1).Select(e=>e.Key);
        foreach(var (a,b) in sides)for(float t=0;t<=1;t+=.05f){var p=a.Lerp(b,t);if(p.Y-MeshHeight(p.X,p.Z)>hover){hover=p.Y-MeshHeight(p.X,p.Z);hoverAt=p;}}
        // Both edge margins must beat the water shader's .035 m vertex wave, or a crest still lifts an edge through the bank.
        Check(hover<-.04f,$"brook water edges stay buried in the banks (highest edge {hover:F3} m at {hoverAt})");
        var river=g.World.GetNode<MeshInstance3D>("Hoshikawa river");var riverSize=((PlaneMesh)river.Mesh).Size;float riverHover=-9;Vector3 riverAt=default;
        // Where the brook's channel meets the river the brook strip carries on from the sheet's edge, so that stretch is open by design.
        for(float x=-riverSize.X/2;x<=riverSize.X/2;x+=.25f)foreach(float z in new[]{river.Position.Z-riverSize.Y/2,river.Position.Z+riverSize.Y/2})
            if((z<river.Position.Z||Math.Abs(x-Hoshikawa.World.BrookX(z))>2.1f)&&river.Position.Y-MeshHeight(x,z)>riverHover){riverHover=river.Position.Y-MeshHeight(x,z);riverAt=new(x,river.Position.Y,z);}
        Check(riverHover<-.04f,$"river water edges stay buried in the banks (highest edge {riverHover:F3} m at {riverAt})");
        float cell=riverSize.X/(((PlaneMesh)river.Mesh).SubdivideWidth+1);var mouth=brookFaces.Where(v=>v.Z==-4).ToArray();
        Check(mouth.Min(v=>v.X)<=Hoshikawa.World.BrookX(-4)-2.1f&&mouth.Max(v=>v.X)>=Hoshikawa.World.BrookX(-4)+2.1f&&mouth.All(v=>v.Y==river.Position.Y&&Math.Abs(Mathf.PosMod(v.X+riverSize.X/2+cell/2,cell)-cell/2)<.001f),"brook mouth sits on the river sheet's edge vertices at its level");
        // Every water sheet runs the depth-aware water shader, the brook's ripples drifting down to its mouth.
        var sheets=new[]{"Hoshikawa river","Hoshikawa brook","Cedar River"}.Select(n=>g.World.GetNode<MeshInstance3D>(n).MaterialOverride as ShaderMaterial).ToArray();
        Check(sheets.All(m=>m?.Shader.ResourcePath=="res://assets/shaders/water.gdshader")&&sheets[1]!.GetShaderParameter("flow").AsVector2().Y<0
            &&sheets[0]!.GetShaderParameter("flow").AsVector2().X<0&&sheets[2]!.GetShaderParameter("flow").AsVector2().X<0,
            "river, brook and Cedar River share the flowing water shader; the brook drifts toward its mouth, both rivers west toward the sea");
        // Beyond the play area the sea lies still at the river's level, both rivers fall into the valley from gorges in the eastern range,
        // and the Cedar River leaves it through the western canyon to the sea.
        var sea=g.World.GetNode<MeshInstance3D>("Sea");var seaFaces=sea.Mesh.GetFaces();
        var falls=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().EndsWith(" falls")).ToArray();
        var reaches=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>Hoshikawa.World.Rivers.Any(r=>n.Name.ToString().StartsWith(r.Name+" "))&&!falls.Contains(n)).ToArray();
        Check(seaFaces.Length>0&&seaFaces.All(v=>v.Y==Hoshikawa.World.WaterLevel&&(!Hoshikawa.World.InPlay(v.X,v.Z)||Math.Abs(v.X)==Hoshikawa.World.HalfWidth||v.Z==Hoshikawa.World.SouthEdge))
            &&((ShaderMaterial)sea.MaterialOverride).GetShaderParameter("flow").AsVector2()==Vector2.Zero
            &&falls.Length==4&&falls.All(f=>((ShaderMaterial)f.MaterialOverride).Shader.ResourcePath=="res://assets/shaders/waterfall.gdshader")
            &&Hoshikawa.World.Rivers.All(r=>reaches.Any(n=>n.Name.ToString().StartsWith(r.Name+" "))),
            $"the still sea lies beyond the shore at the river's level; {falls.Length} falls and {reaches.Length} gorge reaches carry the rivers in and out of the valley");
        // Height() levels each paddy under its own still water; the aze never dip more than their 2 cm under the terrain mesh, and crest well over the water.
        var aze=g.World.GetNode<MeshInstance3D>("Aze levees").Mesh.GetFaces();
        for(int i=0;i<Hoshikawa.World.Paddies.Length;i++)
        {
            var p=Hoshikawa.World.Paddies[i];var water=g.World.GetNode<MeshInstance3D>($"Rice paddy water {i}");float floor=Hoshikawa.World.Height(p.GetCenter().X,p.GetCenter().Y);
            bool level=Enumerable.Range(0,49).All(k=>Math.Abs(Hoshikawa.World.Height(p.Position.X+.3f+(p.Size.X-.6f)*(k%7)/6,p.Position.Y+.3f+(p.Size.Y-.6f)*(k/7)/6)-floor)<.001f);
            float lowestCrest=new[]{new Vector2(p.Position.X-.4f,p.GetCenter().Y),new(p.End.X+.4f,p.GetCenter().Y),new(p.GetCenter().X,p.Position.Y-.4f),new(p.GetCenter().X,p.End.Y+.4f)}
                .Min(c=>aze.Where(v=>new Vector2(v.X,v.Z).DistanceTo(c)<.2f).Max(v=>v.Y))-water.Position.Y;
            Check(level&&water.Position.Y-floor is >.05f and <.12f&&((ShaderMaterial)water.MaterialOverride).Shader.ResourcePath.EndsWith("paddy.gdshader")&&lowestCrest>.15f,
                $"rice paddy {i} floor is level under still water, its aze cresting {lowestCrest:F2} m or more above it");
        }
        Check(aze.All(v=>v.Y>=MeshHeight(v.X,v.Z)-.021f),"the aze stand on the terrain mesh, sinking at most 2 cm where they end");
        using(var crest=PhysicsRayQueryParameters3D.Create(new(31,3,25),new(31,-3,25),1))Check(g.GetWorld3D().DirectSpaceState.IntersectRay(crest) is {Count:>0} hit&&hit["collider"].As<Node>().Name=="Aze collision","the middle aze carries a walker");
        // The water wheel is Tripo's, turning with the brook: its rim dips under the water but clears the bed, crossed legs on the ground cradle its axle.
        var wheel=g.World.GetNode<Node3D>("Water wheel");var wheelMesh=ActorVisual.Descendants(wheel).OfType<MeshInstance3D>().Single();int wheelTris=wheelMesh.Mesh.GetFaces().Length/3;
        var axle=Hoshikawa.World.WheelAxle;var lowest=wheel.ToLocal(axle-new Vector3(0,Hoshikawa.World.WheelRadius,0));await Frames(10);var moved=wheel.ToGlobal(lowest);
        Check(moved.Z<axle.Z-.01f&&Math.Abs(moved.X-axle.X)<.01f&&Math.Abs(moved.DistanceTo(axle)-Hoshikawa.World.WheelRadius)<.01f,$"the water wheel turns on its axle, its bottom moving downstream with the brook ({axle.Z-moved.Z:F3} m in 10 frames)");
        var wheelFaces=wheelMesh.Mesh.GetFaces().Select(v=>wheelMesh.GlobalTransform*v).ToArray();float rimLow=wheelFaces.Min(v=>v.Y);
        Check(wheelTris<10000&&wheelMesh.MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,NormalEnabled:true,AlbedoColor.R:>1}&&rimLow<Hoshikawa.World.WaterLevel-.2f&&wheelFaces.All(v=>v.Y>MeshHeight(v.X,v.Z)+.05f),
            $"the water wheel is Tripo's textured model, brightened, its rim {Hoshikawa.World.WaterLevel-rimLow:F2} m under the water and clear of the bed, {wheelTris} triangles");
        var legs=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Water wheel leg")||n.Name.ToString().StartsWith("Water wheel trough post")).ToArray();
        Check(legs.Length==6&&legs.All(l=>{var foot=l.GlobalTransform*new Vector3(0,0,-1);return foot.Y-Hoshikawa.World.Height(foot.X,foot.Z) is >-.15f and <0;}),"the water wheel's four legs and two trough posts stand on the brook bed and its bank");
        using(var block=PhysicsRayQueryParameters3D.Create(axle-new Vector3(0,0,3),axle,1))Check(g.GetWorld3D().DirectSpaceState.IntersectRay(block) is {Count:>0} hit&&hit["collider"].As<Node>().Name=="Water wheel collision"
            &&Math.Abs(((Vector3)hit["position"]).Z-(axle.Z-Hoshikawa.World.WheelRadius))<.05f,"the water wheel is solid to its rim");
        var nearWheel=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().Contains("River pebbles")||n.Name.ToString().Contains("Bank stone")).Select(n=>n.GlobalPosition)
            .Concat(ActorVisual.Descendants(g.World.GetNode("River reeds")).OfType<MeshInstance3D>().SelectMany(m=>m.Mesh.GetFaces().Select(v=>m.GlobalTransform*v)))
            .Where(v=>Math.Abs(v.X-axle.X)<.8f&&Math.Abs(v.Z-axle.Z)<1.4f).ToArray();
        Check(nearWheel.Length==0,$"reeds, pebbles and bank stones keep clear of the water wheel ({nearWheel.Length} inside it)");
        // The scarecrow stands in a paddy, the rice left unplanted round its pole.
        var rice=new[]{"Rice","Rice, paler hills"}.SelectMany(n=>ActorVisual.Descendants(g.World.GetNode(n)).OfType<MeshInstance3D>()).SelectMany(m=>m.Mesh.GetFaces().Select(v=>m.GlobalTransform*v)).ToArray();
        Check(Hoshikawa.World.Paddies.Any(p=>p.HasPoint(Hoshikawa.World.Scarecrow))&&rice.Length>0&&rice.All(v=>new Vector2(v.X,v.Z).DistanceTo(Hoshikawa.World.Scarecrow)>.35f),"the scarecrow stands in a paddy, the rice cleared round its pole");
        // Both bridges are Tripo's timber bridge, stretched to their spans, its piers footed in the river beds and banks; under the stone bridge the river runs open.
        foreach(var (name,deck) in new[]{("Stone Bridge",.82f),("Cedar Bridge",4.1f)})
        {
            var bridgeMesh=ActorVisual.Descendants(g.World.GetNode(name+"/Timber bridge")).OfType<MeshInstance3D>().Single();
            var faces=bridgeMesh.Mesh.GetFaces().Select(v=>bridgeMesh.GlobalTransform*v).ToArray();float low=faces.Min(v=>v.Y),crown=faces.Max(v=>v.Y);
            var feet=faces.Where(v=>v.Y<low+.2f).ToArray();float proud=feet.Max(v=>v.Y-Hoshikawa.World.Height(v.X,v.Z));
            int pierFaces=g.World.GetNode(name).GetChildren().OfType<StaticBody3D>().SelectMany(b=>b.GetChildren().OfType<CollisionShape3D>()).Select(c=>c.Shape).OfType<ConcavePolygonShape3D>().Sum(c=>c.Data.Length/3);
            Check(proud<.05f&&crown>deck+.5f&&pierFaces>0,$"{name} is Tripo's timber bridge, its pier feet {-proud:F2} m into the ground and its rails {crown-deck:F2} m over the deck, {faces.Length/3} triangles, {pierFaces} of them solid piers");
        }
        var pouchBarrel=ActorVisual.Descendants(g.World.GetNode("Pouch barrel")).OfType<MeshInstance3D>().Single();float lid=(pouchBarrel.GlobalTransform*pouchBarrel.GetAabb()).End.Y-g.World.GetNode<Node3D>("Remedy pouch").GlobalPosition.Y;
        Check(lid<.84f,$"the remedy pouch rests on its barrel's lid, {lid:F2} m up");
        using(var deck=PhysicsRayQueryParameters3D.Create(new(0,3,-8),new(0,-3,-8),1))Check(g.GetWorld3D().DirectSpaceState.IntersectRay(deck) is {Count:>0} hit&&Math.Abs(hit["position"].AsVector3().Y-.82f)<.01f
            &&Hoshikawa.World.Height(0,-8)<Hoshikawa.World.WaterLevel-1,"the stone bridge's deck carries walkers at .82 m over open river");
        // The Cedar River's banks carry reeds, pebbles and half-sunk rocks where it holds water, clear of the Cedar Bridge and its embankments;
        // the stone bridge keeps its span clear too.
        var cedarReeds=ActorVisual.Descendants(g.World.GetNode("Cedar River reeds")).OfType<MeshInstance3D>().SelectMany(m=>m.Mesh.GetFaces().Select(v=>m.GlobalTransform*v)).ToArray();
        var stones=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().Contains("River pebbles")||n.Name.ToString().Contains("Half-sunk rock")).Select(n=>n.GlobalPosition).ToArray();
        const float cedarZ=Hoshikawa.World.CedarZ;
        bool Cedar(Vector3 v)=>Math.Abs(v.Z-cedarZ)<6;bool River(Vector3 v)=>Math.Abs(v.Z+8)<6;float bridgeX=Hoshikawa.World.RoadX(cedarZ);
        Check(cedarReeds.Length>0&&cedarReeds.All(v=>Cedar(v)&&Math.Abs(v.X-bridgeX)>5.5f&&Hoshikawa.World.Height(v.X,cedarZ)<1)&&stones.Count(Cedar)>10&&stones.Count(River)>10
            &&stones.All(v=>!(Cedar(v)&&Math.Abs(v.X-bridgeX)<5.5f)&&!(River(v)&&Math.Abs(v.X)<5.5f)),
            $"reeds ({cedarReeds.Length/9} blades) and {stones.Count(Cedar)} stones line the Cedar River, {stones.Count(River)} stones the river, clear of both bridges");
        // The moored boat is Tripo's, floating in the river clear of the bridge and its bed, bobbing on the swell and tied by its bow to a post on the bank.
        var boat=g.World.GetNode<Node3D>("Moored boat");var boatMesh=ActorVisual.Descendants(boat).OfType<MeshInstance3D>().Single();int boatTris=boatMesh.Mesh.GetFaces().Length/3;
        var hullFaces=boatMesh.Mesh.GetFaces().Select(v=>boatMesh.GlobalTransform*v).ToArray();float keel=hullFaces.Min(v=>v.Y),gunwale=hullFaces.Max(v=>v.Y),hullBed=hullFaces.Min(v=>v.Y-MeshHeight(v.X,v.Z));
        Check(boatTris<10000&&boatMesh.MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,NormalEnabled:true,AlbedoColor.R:>1}&&keel<Hoshikawa.World.WaterLevel-.1f&&gunwale>Hoshikawa.World.WaterLevel+.4f&&hullBed>.05f
            &&hullFaces.All(v=>v.Z is >-12 and <-4&&Math.Abs(v.X)>5.5f),$"the boat is Tripo's textured model, brightened, its keel {Hoshikawa.World.WaterLevel-keel:F2} m under the river and {hullBed:F2} m over its bed, clear of the bridge, {boatTris} triangles");
        var rest=boat.Position;await Frames(20);
        Check(boat.Position!=rest&&Math.Abs(boat.Position.Y-Hoshikawa.World.BoatRest.Y)<=.026f&&new Vector2(boat.Position.X-rest.X,boat.Position.Z-rest.Z).Length()<.001f,"the boat bobs in place on the swell");
        using(var hull=PhysicsRayQueryParameters3D.Create(new(Hoshikawa.World.Mooring.X,3,Hoshikawa.World.Mooring.Y),new(Hoshikawa.World.Mooring.X,-3,Hoshikawa.World.Mooring.Y),1))
            Check(g.GetWorld3D().DirectSpaceState.IntersectRay(hull) is {Count:>0} hit&&hit["collider"].As<Node>().Name=="Boat collision","the boat is solid");
        var mooring=g.World.GetNode<Node3D>("Mooring post").GlobalPosition;var rope=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Mooring rope")).ToArray();
        var ropeEnds=rope.SelectMany(r=>new[]{r.GlobalTransform*new Vector3(0,0,-1),r.GlobalTransform*new Vector3(0,0,1)}).ToArray();
        Check(Math.Abs(mooring.Y-Hoshikawa.World.Height(mooring.X,mooring.Z))<.001f&&rope.Length==2&&ropeEnds.Any(e=>e.DistanceTo(mooring+Vector3.Up*.7f)<.05f)&&ropeEnds.Any(e=>hullFaces.Min(v=>v.DistanceTo(e))<.25f),
            "the mooring post stands on the ground at the water's edge and its rope reaches the boat's bow");
        // The washing steps are Tripo's, their walls buried in the bank and their slab just over the river.
        var steps=g.World.GetNode<Node3D>("Washing steps");var stepsMesh=ActorVisual.Descendants(steps).OfType<MeshInstance3D>().Single();int stepsTris=stepsMesh.Mesh.GetFaces().Length/3;
        var base_=stepsMesh.Mesh.GetFaces().Select(v=>stepsMesh.GlobalTransform*v).Where(v=>v.Y<steps.Position.Y+.02f).ToArray();
        Check(stepsTris<10000&&stepsMesh.MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,NormalEnabled:true,AlbedoColor.R:>1}&&base_.Length>0
            &&base_.All(v=>v.Y<Math.Max(MeshHeight(v.X,v.Z),Hoshikawa.World.WaterLevel)),$"the washing steps are Tripo's textured model, brightened, their base under the bank or the river, {stepsTris} triangles");
        float step=0;Vector2 stepAt=default;
        for(float x=-20;x<20;x+=.05f)for(float z=-8.9f;z<50;z+=.05f)
        {
            if(z<-3&&Math.Abs(x)<4.5f)continue;// the stone bridge's approaches drop into the river under its abutments
            float h=Hoshikawa.World.Height(x,z),d=Math.Max(Math.Abs(Hoshikawa.World.Height(x+.05f,z)-h),Math.Abs(Hoshikawa.World.Height(x,z+.05f)-h));
            if(d>step){step=d;stepAt=new(x,z);}
        }
        Check(step<.1f,$"hamlet terrain is continuous (largest 5 cm step {step:F3} at {stepAt})");
        Check(g.World.Residents.Count==10&&g.World.Residents.Select(r=>r.Name).Distinct().Count()==10,"ten named residents across two villages");
        var relayRobots=g.Enemies.Where(e=>!e.Maze).ToArray();
        // The station's own rows carry Enemy.Maze too, so the old flag alone no longer partitions the maps: by each robot's home region,
        // the station's outside and its inside sharing one.
        var mazeRobots=g.Enemies.Where(e=>e.Maze&&Hoshikawa.World.RegionAt(e.Home)==Hoshikawa.World.MazeName).ToArray();
        var stationRobots=g.Enemies.Where(e=>e.Maze&&Hoshikawa.World.RegionAt(e.Home)==Hoshikawa.World.StationName&&!Hoshikawa.World.InsideStation(e.Home.X,e.Home.Z)).ToArray();
        var insideRobots=g.Enemies.Where(e=>Hoshikawa.World.InsideStation(e.Home.X,e.Home.Z)).ToArray();
        Check(g.Patrols.Count()==3&&relayRobots.Count(e=>e.Kind==Enemy.Scout)==4&&relayRobots.Count(e=>e.Kind==Enemy.Drone)==5&&relayRobots.All(e=>Hoshikawa.World.RegionAt(e.Home)=="Old Relay Road"),
            "three patrol robots, four scouts and five drones on the relay road");
        Check(mazeRobots.Length==81&&mazeRobots.Count(e=>e.Kind==Enemy.Patrol)==11&&mazeRobots.Count(e=>e.Kind==Enemy.Drone)==30&&mazeRobots.Count(e=>e.Asleep&&e.State=="ASLEEP")==16
            &&mazeRobots.All(e=>Hoshikawa.World.RegionAt(e.Home)==Hoshikawa.World.MazeName),"Tunnel Mountain holds 81 robots of its own, eleven patrols, forty scouts (sixteen of them dormant) and thirty drones");
        Check(stationRobots.Length==17&&stationRobots.Count(e=>e.Kind==Enemy.Patrol)==3&&stationRobots.Count(e=>e.Kind==Enemy.Scout)==8&&stationRobots.Count(e=>e.Kind==Enemy.Drone)==6
            &&stationRobots.Count(e=>e.Asleep&&e.State=="ASLEEP")==4&&stationRobots.All(e=>e.Yard==null&&!g.Patrols.Contains(e)),
            "Hoshikawa Station holds 17 robots of its own, three patrols, eight scouts (four dormant) and six drones, none of them the day-one mission's and none shutting a lock-in gate");
        Check(insideRobots.Length==75&&insideRobots.All(e=>e.Maze&&Hoshikawa.World.RegionAt(e.Home)==Hoshikawa.World.StationName)&&insideRobots.Count(e=>e.Kind==Enemy.Patrol)==13&&insideRobots.Count(e=>e.Kind==Enemy.Drone)==21&&insideRobots.Count(e=>e.Asleep&&e.State=="ASLEEP")==18
            &&insideRobots.Count(e=>Hoshikawa.World.StationFloor(e.Home)==Hoshikawa.World.B1)==24&&insideRobots.Count(e=>Hoshikawa.World.StationFloor(e.Home)==Hoshikawa.World.F2)==17
            &&insideRobots.Count(e=>e.Yard=="Holding hall")==3&&insideRobots.Where(e=>e.Yard!=null).All(e=>e.Yard=="Holding hall"),
            "Hoshikawa Station's inside holds 75 robots, thirteen patrols, 41 scouts (18 of them dormant) and 21 drones, 24 of them on B1 and 17 on 2F, three of them the holding hall's guards");
        // Far from Mio and culled, a dormant scout must already lie at its death clip's end, its hips well down, not stand in the clip's first frame.
        float Hips(Enemy e,bool rest){var skeleton=ActorVisual.Descendants(e.Model).OfType<Skeleton3D>().Single();int hip=skeleton.FindBone("Hips");
            return skeleton.ToGlobal((rest?skeleton.GetBoneGlobalRest(hip):skeleton.GetBoneGlobalPose(hip)).Origin).Y-e.GlobalPosition.Y;}
        var sleepers=mazeRobots.Concat(stationRobots).Where(e=>e.Asleep).ToArray();
        Check(sleepers.All(e=>!e.Visible&&Hips(e,false)<.8f*Hips(e,true)),"the dormant scouts lie down even while too far off to be simulated: "+string.Join(", ",sleepers.Select(e=>$"{Hips(e,false)/Hips(e,true):F2}")));
        var merged=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Merged statics")).ToArray();
        var baked=g.World.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>().Where(n=>!n.Visible&&(n.Mesh is PrimitiveMesh||n.Mesh.ResourceName.StartsWith("prop "))).ToArray();
        Vector3[] Corners(IEnumerable<MeshInstance3D> meshes)=>meshes.SelectMany(n=>n.Mesh.GetFaces().Select(v=>n.GlobalTransform*v)).ToArray();
        var (mergedCorners,bakedCorners)=(Corners(merged),Corners(baked));
        Aabb Extent(Vector3[] points)=>points.Aggregate(new Aabb(points[0],Vector3.Zero),(box,p)=>box.Expand(p));
        Aabb mergedExtent=Extent(mergedCorners),bakedExtent=Extent(bakedCorners);
        Check(merged.Length>0&&mergedCorners.Length==bakedCorners.Length&&mergedExtent.Position.DistanceTo(bakedExtent.Position)<.01f&&mergedExtent.End.DistanceTo(bakedExtent.End)<.01f,
            $"{baked.Length} static primitives bake into {merged.Length} merged meshes, keeping all {bakedCorners.Length/3} triangles where they stood");
        var props=baked.Where(n=>n.Mesh.ResourceName.StartsWith("prop ")).GroupBy(n=>n.Mesh.ResourceName.ToString()[5..]).ToDictionary(x=>x.Key,x=>x.Count());
        Check("fence_post fence_panel pebbles river_rock sluice trough hasa field_post field_rail cabbage daikon".Split(' ').All(props.ContainsKey)&&!props.Keys.Intersect(new[]{"lamp","bench","barrel","plank"}).Any(),
            "the bamboo and field fences, brook stones, paddy sluice, wheel trough and rack and the Komorebi crops are baked Blender props, the lamps, benches, barrels and bridge planks Tripo's: "+string.Join(", ",props.Select(x=>$"{x.Key} {x.Value}")));
        foreach(var model in g.World.Residents.Select(r=>r.Body))
        {
            var skeleton=ActorVisual.Descendants(model).OfType<Skeleton3D>().Single();
            bool tripo=Hoshikawa.World.TripoResidents.TryGetValue(model.Name,out var own),chiyo=model.Name=="Chiyo",koma=model.Name=="KOMA-7",mixamo=tripo&&!chiyo;
            string[] bones=mixamo?new[]{"Hips","Spine2","Head","LeftHand","RightHand","LeftFoot","RightFoot"}:chiyo?new[]{"Hip","Spine02","Head","L_Hand","R_Hand","L_Foot","R_Foot"}:new[]{"Chest","Neck","Jaw","LClavicle","RHand","LToe","RIndex3","LThumb3"};
            Check(skeleton.GetBoneCount()==(mixamo?65:chiyo?41:58)&&bones.All(b=>skeleton.FindBone(b)>=0),
                "character rig imported: "+model.Name);
            if(tripo)
            {
                Check(model.GetChild<Node3D>(0).SceneFilePath==$"res://assets/models/{own.Asset}.glb",model.Name+" uses its own Tripo model");
                var visual=model.GetChildren().OfType<ActorVisual>().Single();visual.Play("idle",1,true,0);
                Check(visual.HasClip("idle")&&visual.Animator!.IsPlaying()&&visual.Animator.GetAnimation("idle").LoopMode==Animation.LoopModeEnum.Linear,model.Name+" idle plays and loops");
                int joint=skeleton.FindBone(koma?"Head":chiyo?"Spine02":"Spine1"),foot=skeleton.FindBone(mixamo?"LeftFoot":"L_Foot");
                visual.Animator!.Seek(0,true);
                var pose=skeleton.GetBonePoseRotation(joint);var planted=skeleton.GetBoneGlobalPose(foot).Origin;
                visual.Animator.Advance(1);
                Check(pose.AngleTo(skeleton.GetBonePoseRotation(joint))>.005f,model.Name+" idle animates the rig");
                Check(planted.DistanceTo(skeleton.GetBoneGlobalPose(foot).Origin)<.001f,model.Name+" idle keeps its foot planted");
                var meshes=ActorVisual.Descendants(model).OfType<MeshInstance3D>().ToArray();
                Check(meshes.Length==1&&meshes[0].MaterialOverride==null&&meshes[0].Mesh.SurfaceGetMaterial(0) is BaseMaterial3D {AlbedoTexture:not null,NormalEnabled:true},model.Name+" retains its textured material");
                Check(Math.Abs(model.Position.Y-Hoshikawa.World.Height(model.Position.X,model.Position.Z))<.001f,model.Name+" is placed on village terrain");
                var collider=ActorVisual.Descendants(model).OfType<CollisionShape3D>().Single();
                Check(collider.Shape is CapsuleShape3D capsule&&Math.Abs(capsule.Height-own.Height)<.001f&&Math.Abs(collider.Position.Y-own.Height/2)<.001f,model.Name+" collision fits its height");
                double length=visual.Animator.GetAnimation("idle").Length;
                Check(Math.Abs(length-(koma?6:4))<.01,$"{model.Name} has a {(koma?"six":"four")}-second idle");
                int hip=skeleton.FindBone(chiyo?"Hip":"Hips"),right=skeleton.FindBone(chiyo?"R_Foot":"RightFoot");
                var fixedHip=skeleton.GetBoneGlobalPose(hip);var fixedFoot=skeleton.GetBoneGlobalPose(right);
                float ankle=(skeleton.GlobalTransform*fixedFoot.Origin).Y-model.Position.Y;
                Check(ankle>0&&ankle<.2f,$"{model.Name} stands on the ground (ankle {ankle:F3} m above it)");
                foreach(double f in new[]{0,.25,.5,.75,1})
                {
                    visual.Animator.Seek(f*length,true);
                    Check(skeleton.GetBoneGlobalPose(hip).IsEqualApprox(fixedHip)&&skeleton.GetBoneGlobalPose(right).IsEqualApprox(fixedFoot)&&skeleton.GetBoneGlobalPose(foot).Origin.DistanceTo(planted)<.001f,$"{model.Name} hips and feet stay fixed: {f*length:0.##}");
                }
                visual.Play(Game.RestClip(model.Name),1,true);
            }
        }
        var firstBoulder=g.World.GetNode<Node3D>("Weathered boulder").Position;
        Check(firstBoulder.IsEqualApprox(new Vector3(-54.729736f,1.7227528f,35.275383f)),$"countryside scatter is unchanged, its first boulder at {firstBoulder.X:R}, {firstBoulder.Y:R}, {firstBoulder.Z:R}");
        Check(!g.World.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Mesh is SphereMesh&&n.Position.Z is >-9 and <0&&Math.Abs(n.Position.X-Hoshikawa.World.BrookX(n.Position.Z))<2.3f+n.Scale.X),"no countryside boulder sits in the brook mouth");
        foreach(var species in new[]{"keyaki","sugi","sakura","bamboo","shrub"})
        {
            var tree=g.World.GetChildren().OfType<Node3D>().FirstOrDefault(n=>n.Name.ToString().StartsWith(species));
            Check(tree!=null,species+" tree is placed");
            var meshes=ActorVisual.Descendants(tree!).OfType<MeshInstance3D>().ToArray();
            Check(meshes.Length>0&&meshes.All(m=>Enumerable.Range(0,m.Mesh.GetSurfaceCount()).All(i=>m.GetSurfaceOverrideMaterial(i)!=null)),species+" tree model loads with game materials");
            Check(Math.Abs(tree!.Position.Y-Hoshikawa.World.Height(tree.Position.X,tree.Position.Z))<.01f,species+" tree is grounded");
        }
        var playerRig=ActorVisual.Descendants(g.Player.Model).OfType<Skeleton3D>().Single();
        Check(playerRig.GetBoneCount()==65&&new[]{"Hips","Spine2","Head","RightHand","LeftFoot"}.All(b=>playerRig.FindBone(b)>=0),
            "Tripo player rig imported with 65 bones");
        foreach(var clip in new[]{"idle","walk","run","jump","dodge","attack1","attack2","attack3","guard","skill","stagger","death"})
            Check(g.Player.Visual.HasClip(clip),"Blender animation imported: "+clip);
        var acts=Prologue.Stage.Values.SelectMany(c=>c.Acts.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)).Distinct().ToArray();
        Check(acts.All(a=>a.Split(' ') is [var who,var clip]&&g.Actor(who).Visual.HasClip(clip))&&g.Player.Visual.HasClip("stand"),$"every staged act names a clip its actor has ({acts.Length} acts)");
        var animator=g.Player.Visual.Animator!;
        foreach(string clip in new[]{"idle","walk","run","jump"})
        {
            g.Player.Visual.Play(clip,1,true);animator.Advance(0);
            var pose=Enumerable.Range(0,playerRig.GetBoneCount()).Select(playerRig.GetBonePoseRotation).ToArray();
            animator.Advance(animator.GetAnimation(clip).Length*.3);
            Check(Enumerable.Range(0,pose.Length).Any(i=>pose[i].AngleTo(playerRig.GetBonePoseRotation(i))>.01f),
                "Tripo clip deforms the skeleton: "+clip);
            int hip=playerRig.FindBone("Hips");
            for(int i=0;i<=4;i++)
            {
                animator.Seek(animator.GetAnimation(clip).Length*i/4,true);
                var origin=playerRig.GetBoneGlobalPose(hip).Origin;
                Check(new Vector2(origin.X,origin.Z).Length()<.01f,"Tripo clip stays over collision body: "+clip+" sample "+i);
            }
        }
        g.Player.Visual.Play("idle",1,true);
        await Frames(30);Check(g.Player.IsOnFloor(),"player starts on physical terrain");
        // A defeat away from home returns her to Hoshikawa's street, the run's first checkpoint: Retry follows her from its first
        // visible frame, with the toast intact, the player's aim kept and no arrival reveal. The mountain's and station's own checkpoint
        // contexts are read later, where she rests.
        Place(g.Player,new(0,Hoshikawa.World.Height(0,60)+.1f,60));await Frames(10);
        float villagePitch=g.CameraPitch;
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);await Frames(2);
        bool villageFelled=g.Mode==GameMode.Defeated;g.Retry();await Frames(1);
        Check(villageFelled&&g.RestedAt==null&&g.Player.GlobalPosition.DistanceTo(new Vector3(0,Hoshikawa.World.Height(0,31)+.1f,31))<.5f
            &&g.ToastTitle=="BACK AT THE VILLAGE",$"a defeat away from home brings Mio back to Hoshikawa's own checkpoint with its toast ({g.ToastTitle})");
        Check(g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo(g.Player.GlobalPosition+Vector3.Up*1.35f)<12f
            &&Math.Abs(g.CameraPitch-villagePitch)<.001f&&g.CameraYaw==0&&g.ArrivalLift==0&&g.RevealShare==0,
            $"Retry puts the camera at the respawn's follow position on its first frame, keeping the player's aim and no reveal ({g.GetViewport().GetCamera3D().GlobalPosition})");
        Check(g.Music.Current=="valley"&&g.Music.Players.All(p=>p.Value.Playing==(p.Key=="valley")),"the valley's music plays in Hoshikawa, and no other track");
        Check(g.Music.Players.Where(p=>p.Key!="valley").All(p=>p.Value.Stream is AudioStreamOggVorbis {Loop:true,LoopOffset:0}),"the relay road and battle tracks are each one loop that repeats whole");
        foreach(var enemy in g.Enemies)enemy.SetPhysicsProcess(false);
        var before=g.Player.GlobalPosition;await Press("forward",60);
        float walk=before.DistanceTo(g.Player.GlobalPosition);Check(walk>1.5f&&walk<2.5f,"camera-relative walking");
        before=g.Player.GlobalPosition;Hold("run");await Press("forward",60);Release("run");
        Check(before.DistanceTo(g.Player.GlobalPosition)>walk*1.5f,"running is faster than walking");
        // Running spends SP; run dry, Mio walks until it is back to Stats.Winded's share, a moment after she stops.
        tireless=false;g.Player.Respawn();await Frames(5);
        Hold("run");await Press("forward",30);Release("run");float drained=g.Player.MaxStamina-g.Player.Stamina;
        Check(drained>Stats.RunCost*.4f&&drained<Stats.RunCost*.6f,$"running spends stamina ({drained:F1} SP in half a second)");
        float Pace()=>new Vector2(g.Player.Velocity.X,g.Player.Velocity.Z).Length();
        g.Player.Stamina=1;Hold("run");Hold("forward");await Frames(40);float tired=Pace();
        Check(g.Player.Winded&&g.Player.Stamina<g.Player.MaxStamina*Stats.Winded&&tired is >1.5f and <2.2f,$"run dry, Mio can only walk ({tired:F2} m/s)");
        Release("forward");Release("run");await Frames((int)((Stats.RegenDelay+g.Player.MaxStamina*Stats.Winded/Stats.Regen)*60)+10);
        Hold("run");Hold("forward");await Frames(20);float rested=Pace();Release("forward");Release("run");
        Check(!g.Player.Winded&&rested>7,$"a breath later her stamina is back and she runs again ({rested:F2} m/s)");
        // The roll's own speed replaces her running, so holding Run through it costs nothing.
        g.Player.Stamina=g.Player.MaxStamina;Hold("run");Hold("forward");g.Player.Dodge(Vector3.Forward);await Frames(20);
        bool rolling=g.Player.Dodging;float afterRoll=g.Player.Stamina;Release("forward");Release("run");
        Check(rolling&&afterRoll==g.Player.MaxStamina,$"a dodge roll spends no stamina, even with Run held ({g.Player.MaxStamina-afterRoll:F1} SP spent)");
        tireless=true;
        Check(Math.Abs(animator.GetAnimation("jump").Length-13/24.0)<.01,"jump contains one Tripo hop, not the repeated source sequence");
        foreach(string scenario in new[]{"standing","running","long fall"})
        {
            g.Player.Respawn();await Frames(12);
            float ground=g.Player.Position.Y,maxRise=0,lo=float.MaxValue,hi=float.MinValue;
            bool airborne=false,landed=false;double previousTime=0;
            if(scenario=="long fall")g.Player.Position+=Vector3.Up*8;
            else
            {
                if(scenario=="running"){Hold("run");Hold("right");}
                Hold("jump");
            }
            for(int i=0;i<90;i++)
            {
                await Frames(1);if(i==1)Release("jump");
                maxRise=Math.Max(maxRise,g.Player.Position.Y-ground);
                if(!g.Player.IsOnFloor())
                {
                    airborne=true;
                    double time=animator.CurrentAnimationPosition;
                    if(animator.CurrentAnimation!="jump"||time>9/24.0+.002||time+.002<previousTime)
                        throw new Exception($"Jump restarts or lands while airborne: {scenario}, time={time}, previous={previousTime}");
                    previousTime=time;
                    float hip=(playerRig.GlobalTransform*playerRig.GetBoneGlobalPose(playerRig.FindBone("Hips")).Origin-g.Player.GlobalPosition).Y;
                    lo=Math.Min(lo,hip);hi=Math.Max(hi,hip);
                }
                else if(airborne)
                {
                    Check(animator.CurrentAnimation=="jump"&&animator.CurrentAnimationPosition>=10/24.0-.002,
                        "landing animation starts on terrain contact: "+scenario);
                    landed=true;break;
                }
            }
            Release("right");Release("run");Release("jump");
            Check(airborne&&landed&&maxRise>.35f,"jump/fall leaves ground and lands: "+scenario);
            Check(hi-lo<.18f,"jump animation adds no repeated vertical hops: "+scenario);
            if(scenario=="standing")
            {
                await Press("jump",2);
                Check(!g.Player.IsOnFloor()&&Math.Abs(animator.GetPlayingSpeed())<.001,
                    "jump during landing recovery returns to physics-driven pose playback");
                await Frames(50);
                Check(g.Player.IsOnFloor(),"consecutive jump lands normally");
            }
            await Frames(15);
            Check(animator.CurrentAnimation=="idle","landing recovers to locomotion: "+scenario);
        }
        before=g.Player.GlobalPosition;await Press("dodge",4);Check(g.Player.Invulnerable>0,"dodge has invulnerability window");
        await Frames(35);Check(g.Player.GlobalPosition.DistanceTo(before)>2,"dodge moves the character");
        // Traverse the entire footpath, including the bridge, using the normal movement input.
        g.Player.Respawn();await Frames(10);Hold("run");await Press("forward",395);Release("run");
        Check(g.Player.GlobalPosition.Z<-16&&g.Player.IsOnFloor(),$"village to countryside crossing is walkable {g.Player.GlobalPosition}, floor={g.Player.IsOnFloor()}");
        async Task<bool> Head(Vector2 target,bool run=true,int frames=360)
        {
            if(run)Hold("run");Hold("forward");
            try
            {
                for(int frame=0;frame<frames;frame++)
                {
                    var p=g.Player.GlobalPosition;var delta=target-new Vector2(p.X,p.Z);
                    if(delta.Length()<.55f)return true;
                    g.CameraYaw=Mathf.Atan2(-delta.X,-delta.Y);await Frames(1);
                    if(Math.Abs(p.Z-cedarZ)<8)CheckBridgeFloor(p.Y);
                }
                return false;
            }
            finally {Release("forward");Release("run");}
        }
        async Task WalkTo(Vector2 target,bool run=true){if(!await Head(target,run))throw new Exception($"Country path blocked before {target}; player={g.Player.GlobalPosition}");}
        // Down a trail's middle, a waypoint every 10 m or less.
        async Task Follow(string trail,bool reverse=false)
        {
            var points=Hoshikawa.World.Trails.Single(t=>t.Name==trail).Points.Select(p=>new Vector2(p.X,p.Z)).ToArray();if(reverse)Array.Reverse(points);
            for(int i=1;i<points.Length;i++){int n=(int)Math.Ceiling(points[i-1].DistanceTo(points[i])/10);for(int k=1;k<=n;k++)await WalkTo(points[i-1].Lerp(points[i],(float)k/n));}
        }
        void CheckBridgeFloor(float y){if(y<3.8f)throw new Exception("Player fell through the Cedar Bridge");}
        // The relay road: up the switchback from the junction to the teahouse terrace, along the high road and down into the relay plaza
        // under the viaduct, then on over Cedar Pass and the Cedar Bridge into Komorebi.
        Place(g.Player,new(0,Hoshikawa.World.Height(0,-16)+.1f,-16));await Frames(10);
        await Follow("Switchback");
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-7.5f)<.3f,$"the switchback climbs from the junction to the teahouse terrace {g.Player.GlobalPosition}");
        await Follow("High road");await Follow("Relay plaza");
        Check(g.Player.IsOnFloor()&&g.Region=="Old Relay Road"&&Math.Abs(g.Player.GlobalPosition.Y-3)<.3f,$"the high road comes down into the relay plaza under the viaduct {g.Player.GlobalPosition}");
        Check(g.Music.Current=="relay"&&g.Music.Players["relay"].Playing&&Math.Abs(g.Music.Players["relay"].VolumeDb-Music.Tracks["relay"].Db)<.01f&&g.Music.Players["valley"].StreamPaused,
            "the relay road has its own music, crossfaded in while the valley's waits paused");
        foreach(float z in new[]{-180f,-186f,-192f,-200f,-206f,-213f,-221f,-228f,-235f,-243f,-254f})
            await WalkTo(new(Hoshikawa.World.RoadX(z),z));
        await Frames(5);
        Check(g.Region=="Komorebi"&&g.Player.IsOnFloor(),"walk from the relay under the viaduct and over Cedar Bridge into Komorebi");
        Check(g.Music.Current=="valley"&&g.Music.Players["valley"].Playing&&g.Music.Players["relay"].StreamPaused,"past the relay road the valley's music comes back");
        foreach(var (name,road,approach) in new[]{("Naomi",new Vector2(0,-238),new Vector2(-3.8f,-238)),
            ("Emiko",new Vector2(0,-246),new Vector2(4.5f,-245)),("Toma",new Vector2(0,-254),new Vector2(16.2f,-254.5f))})
        {
            await WalkTo(road);await WalkTo(approach);await Frames(5);
            if(name=="Emiko"){g.Player.Health=20;while(g.Player.Inventory.Take("remedy")){}g.Player.SkillCharges=0;}
            g.Interact();Check(g.Mode==GameMode.Dialogue&&g.Speaker==name,"walk from village street to service: "+name);
            if(name=="Emiko")Check(g.Player.Health==100&&g.Player.Inventory.Count("remedy")==g.Player.Inventory.Capacity("remedy")&&g.Player.SkillCharges==Player.MaxSkillCharges,"Komorebi medic restores health, remedies and Resonance Cut's charges");
            g.Mode=GameMode.Playing;await WalkTo(road);
        }
        await WalkTo(new(22,-254));await WalkTo(new(24,-251));await WalkTo(new(28,-251));await WalkTo(new(28,-245));
        Check(g.Player.IsOnFloor(),"orchard entrance and aisle are walkable through the fence opening");
        await WalkTo(new(28,-251));await WalkTo(new(24,-251));await WalkTo(new(22,-254));await WalkTo(new(0,-254));
        await WalkTo(new(0,-253));await WalkTo(new(-12,-251.5f));await WalkTo(new(-33,-251.5f));await WalkTo(new(-36,-256));
        Check(g.Player.IsOnFloor(),"garden entrance, cross path and western bed are reachable");
        await WalkTo(new(-33,-251.5f));await WalkTo(new(-12,-251.5f));await WalkTo(new(0,-253));await WalkTo(new(0,-254));
        foreach(var (x,z) in new[]{(22f,-248f),(-24f,-246f)})
        {
            float h=Hoshikawa.World.Height(x,z)+1;
            Check(g.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(new(x-1,h,z),new(x+1,h,z),1)).Count>0,
                "closed field fence has collision: "+x);
        }
        // Compare the rendered soil to the actual terrain collider, including its slopes.
        var terrain=g.World.GetNode<StaticBody3D>("Terrain collision");terrain.CollisionLayer=128;await Frames(1);
        try
        {
            float largestGap=0;
            foreach(var bed in g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Komorebi garden bed")))
                foreach(var v in bed.Mesh.GetFaces())
                {
                    var p=bed.GlobalTransform*v;
                    using var query=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*2,p-Vector3.Up*2,128);
                    using var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(query);
                    if(hit.Count==0)throw new Exception("Missing terrain below garden soil");
                    float gap=p.Y-hit["position"].AsVector3().Y;
                    if(gap<0)throw new Exception("Garden soil buried below terrain");
                    largestGap=Math.Max(largestGap,gap);
                }
            Check(largestGap>0&&largestGap<.08f,$"garden soil follows terrain collider; maximum gap {largestGap:0.000} m");
        }
        finally {terrain.CollisionLayer=1;}
        await Frames(5);
        await WalkTo(new(0,-235));
        await WalkTo(new(Hoshikawa.World.RoadX(-226),-226));await WalkTo(new(25,-226));await WalkTo(new(29,-226),false);await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.Position.Y-5.23f)<.08f,"normal walking reaches the overlook deck without jumping");
        await WalkTo(new(25,-226),false);
        await WalkTo(new(Hoshikawa.World.RoadX(-226),-226));
        foreach(float z in new[]{-221f,-213f,-206f,-200f,-192f})await WalkTo(new(Hoshikawa.World.RoadX(z),z));
        await WalkTo(new(-12,-187));await WalkTo(new(-12,-190.6f),false);await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.Position.Y-5.23f)<.08f,"normal walking reaches the shelter floor without jumping");
        await WalkTo(new(-12,-187),false);
        await WalkTo(new(Hoshikawa.World.RoadX(-180),-180));await WalkTo(new(1.5f,-170));
        Check(g.Player.IsOnFloor()&&g.Region=="Old Relay Road","return route reconnects to the relay plaza");
        // East from the plaza runs the relay road extension's way in, toward the station, closed in the prologue at its barrier.
        await WalkTo(new(12,-160.5f));await WalkTo(new(30,-161));
        Check(!await Head(new(56,-160),true,240)&&g.Player.IsOnFloor()&&g.Player.GlobalPosition.X is >36 and <41,$"the road east from the plaza toward the station stops at its barrier {g.Player.GlobalPosition}");
        // The teahouse ladder is the relay road's shortcut: drawn up, it leaves the terrace out of reach from the junction under its cliff;
        // lowered from the terrace, it is walked both ways and stays down when Mio recovers at the village.
        var ladder=g.World.Parts.Single(p=>p.Name=="Teahouse ladder");bool Turned(float angle)=>ladder.Body.Quaternion.AngleTo(new Quaternion(Vector3.Right,angle))<.01f;var lever=new Vector2(ladder.From.X,ladder.From.Z);var top=new Vector2(ladder.Body.Position.X,ladder.Body.Position.Z-2);var below=top+new Vector2(0,12);
        Place(g.Player,new(below.X,Hoshikawa.World.Height(below.X,below.Y)+.1f,below.Y));await Frames(10);
        Check(!await Head(top,true,240)&&g.Player.GlobalPosition.Y<4&&g.Interaction().Icon!="ladder",
            $"the drawn-up ladder leaves the teahouse terrace out of reach from the junction, and cannot be lowered from below {g.Player.GlobalPosition}");
        Place(g.Player,new(lever.X,Hoshikawa.World.Height(lever.X,lever.Y)+.1f,lever.Y));await Frames(10);
        Check(g.Interaction().Icon=="ladder","the ladder is lowered from the terrace");
        g.Interact();await Frames(130);await WalkTo(top,false);
        Check(g.Opened.Contains(ladder.Name)&&Turned(ladder.Open)&&g.Interaction().Icon!="ladder","lowering the ladder opens the shortcut, once");
        await WalkTo(below,false);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y<2.5f,$"the lowered ladder walks down to the junction {g.Player.GlobalPosition}");
        await WalkTo(top);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-7.5f)<.3f,$"and back up to the teahouse terrace {g.Player.GlobalPosition}");
        // The quarry's remedy pouch lets Mio carry one more remedy for the rest of the prologue.
        var bag=g.Player.Inventory;
        Check(bag.Held.Select(i=>i.Id).SequenceEqual(new[]{"remedy","terminal"})&&bag.Count("remedy")==3&&bag.Count("terminal")==1,"Mio sets out with three remedies and the wrist terminal");
        var pouch=g.World.Pickups.First(p=>p.Item=="pouch").Node;var crate=pouch.GlobalPosition+Vector3.Back*1.3f;
        Place(g.Player,new(crate.X,Hoshikawa.World.Height(crate.X,crate.Z)+.1f,crate.Z));await Frames(10);
        Check(g.Interaction().Icon=="remedy","the remedy pouch waits on its crate at the quarry's end");
        g.Interact();
        Check(!pouch.Visible&&bag.Count("pouch")==1&&bag.Capacity("remedy")==4&&bag.Count("remedy")==4&&g.Interaction().Icon!="remedy"&&g.ToastIcon=="remedy",
            "taking the remedy pouch adds it to Mio's key items and raises the remedies she carries to four");
        // Two resonance cells lie on the relay road, each on standable ground and taken once.
        var cells=g.World.Pickups.Where(p=>p.Item=="cell"&&!Hoshikawa.World.InMaze(p.Node.Position.X,p.Node.Position.Z)&&p.Node.Position.Y<10).Select(p=>p.Node).ToArray();
        foreach(var found in cells)
        {
            var by=found.GlobalPosition+Vector3.Back*1.3f;by.Y=Hoshikawa.World.Height(by.X,by.Z)+.1f;Place(g.Player,by);await Frames(10);
            Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-by.X,g.Player.GlobalPosition.Z-by.Z).Length()<.2f&&g.Interaction().Icon=="resonance",$"a resonance cell lies on standable ground at {found.GlobalPosition}");
            int had=bag.Count("cell");g.Interact();
            Check(!found.Visible&&bag.Count("cell")==had+1&&g.Interaction().Icon!="resonance",$"taking it puts a resonance cell in Mio's supplies ({had+1})");
        }
        g.Player.SkillCharges=Player.MaxSkillCharges;Check(cells.Length==2&&!g.Player.Use("cell")&&bag.Count("cell")==2,"a resonance cell is not spent while Resonance Cut's charges are full");
        g.Player.SkillCharges=1;Check(g.Player.Use("cell")&&g.Player.SkillCharges==2&&bag.Count("cell")==1,"a resonance cell restores one charge of Resonance Cut");
        g.Retry();await Frames(5);
        Check(g.Opened.Contains(ladder.Name)&&Turned(ladder.Open)&&!pouch.Visible&&bag.Count("remedy")==4&&bag.Count("cell")==1&&g.Player.SkillCharges==Player.MaxSkillCharges,
            "the ladder stays down and the pouch taken when Mio recovers at the village, which refills remedies but not cells");
        // The map's edges are its terrain now: a cliff behind Komorebi stops a walker at chest height, and the one wall on land's side is off the beach, here in the cove between two capes.
        float chest=Hoshikawa.World.Height(0,-297)+1.2f;
        using(var cliff=PhysicsRayQueryParameters3D.Create(new(0,chest,-297),new(0,chest,-315),1))
            Check(g.GetWorld3D().DirectSpaceState.IntersectRay(cliff) is {Count:>0} hit&&hit["collider"].As<Node>().Name=="Terrain collision"
                &&!g.World.GetChildren().Any(n=>n.Name.ToString().StartsWith("Valley boundary")),"the mountain wall behind Komorebi closes the northern edge, no boundary box in the open");
        chest=Hoshikawa.World.Height(-64,42)+1.2f;
        using(var surf=PhysicsRayQueryParameters3D.Create(new(-64,chest,42),new(-100,chest,42),1))
            Check(g.GetWorld3D().DirectSpaceState.IntersectRay(surf) is {Count:>0} hit&&hit["collider"].As<Node>().Name=="Invisible wall"
                &&hit["position"].AsVector3() is var at&&Hoshikawa.World.Height(at.X,at.Z)<Hoshikawa.World.WaterLevel-.4f,"the sea wall stands off the west shore, half a metre deep");
        g.CameraYaw=0;
        g.Player.Respawn();await Frames(5);
        await WalkTo(new(0,15));await WalkTo(new(23,15));await WalkTo(new(34,15));await WalkTo(new(34,20));
        Check(g.Player.IsOnFloor(),"Hoshikawa rice fields remain reachable through their fence opening");
        Place(g.Player,new(Hoshikawa.World.BrookX(15),1.2f,15));await Frames(40);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>-.1f,"brook footbridge carries the player");
        Place(g.Player,new(Hoshikawa.World.BrookX(33),Hoshikawa.World.Height(Hoshikawa.World.BrookX(33),33)+.1f,33));await Frames(10);
        await WalkTo(new(15.5f,33));Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>-.2f,"player can climb out of the brook");
        var kawabata=Hoshikawa.World.Kawabata;Place(g.Player,new(kawabata.X,Hoshikawa.World.Height(kawabata.X,kawabata.Y+1.9f)+.1f,kawabata.Y+1.9f));await Frames(10);
        await WalkTo(new(kawabata.X,kawabata.Y-1.2f),false);await Frames(10);float slab=g.Player.GlobalPosition.Y;
        await WalkTo(new(kawabata.X,kawabata.Y+1.9f),false);
        Check(Math.Abs(slab-(Hoshikawa.World.WaterLevel+.08f))<.06f&&g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>.45f,$"the washing steps walk down to their slab at {slab:F2} m and back up the bank");
        g.Player.Respawn();await Frames(5);
        foreach(float z in new[]{40f,50f})await WalkTo(new(Hoshikawa.World.RoadX(z),z));
        await WalkTo(new(-1,60));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-Hoshikawa.World.ShrineLevel)<.3f,"shrine steps reach the plateau");
        g.Player.Respawn();await Frames(5);await WalkTo(new(-8,54));await WalkTo(new(-26,54));await WalkTo(new(-26,30));
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>Hoshikawa.World.Height(-17,30)+.6f,$"west terrace is reachable from its north ramp {g.Player.GlobalPosition}");
        var space=g.GetWorld3D().DirectSpaceState;
        foreach(var (from,to) in new[]{(new Vector2(0,31),new Vector2(0,15)),(new Vector2(0,15),new Vector2(17,15)),(new Vector2(22,15),new Vector2(34,15)),(new Vector2(34,15),new Vector2(34,20))})
        {
            var side=new Vector2(-(to-from).Normalized().Y,(to-from).Normalized().X)*.4f;
            var blocked=Enumerable.Range(0,21).Select(i=>from.Lerp(to,i/20f)).Where(p=>{float y=Hoshikawa.World.Height(p.X,p.Y)+1;
                return space.IntersectRay(PhysicsRayQueryParameters3D.Create(new(p.X-side.X,y,p.Y-side.Y),new(p.X+side.X,y,p.Y+side.Y),1)).Count>0;}).ToArray();
            Check(blocked.Length==0,$"village corridor {from}->{to} is clear {string.Join(" ",blocked)}");
        }
        foreach(var (name,_,size,_,style) in houses)
        {
            // Up from beside the sign, the first thing met is the model's camera-only shell at the eave; along the ground, its front wall.
            var b=g.World.Buildings.Single(n=>n.Name==name);var (_,walls,sign)=Hoshikawa.World.TripoHouses[style];var under=b.ToGlobal(new(sign.X,1.2f,walls.End.Y+.4f));
            Godot.Collections.Dictionary Up(uint mask)=>space.IntersectRay(PhysicsRayQueryParameters3D.Create(under,under+Vector3.Up*8,mask));
            var eave=Up(Hoshikawa.World.CameraLayer);float eaveY=eave.Count>0?b.ToLocal((Vector3)eave["position"]).Y:0;
            Check(eave.Count>0&&Up(1).Count==0&&eaveY>size.Y-.3f,$"{name} eaves stop the camera's spring arm {eaveY:F2} m up but not the player or robots");
            var front=space.IntersectRay(PhysicsRayQueryParameters3D.Create(b.ToGlobal(new(walls.Position.X+1,1,walls.End.Y+2.5f)),b.ToGlobal(new(walls.Position.X+1,1,0)),1));
            Check(front.Count>0&&b.IsAncestorOf((Node)front["collider"])&&Math.Abs(b.ToLocal((Vector3)front["position"]).Z-walls.End.Y)<.1f,name+" walls stop the player at the Tripo model's front wall");
        }
        var pots=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Plant pot")).ToArray();
        Check(pots.Length==4,"hall and clinic have their potted plants");
        foreach(var pot in pots)
        {
            var bottom=pot.GlobalPosition-new Vector3(0,.16f,0);var hit=space.IntersectRay(PhysicsRayQueryParameters3D.Create(bottom+Vector3.Up*.3f,bottom-Vector3.Up*.3f,1));
            Check(hit.Count>0&&Math.Abs(((Vector3)hit["position"]).Y-bottom.Y)<.03f,"plant pot stands on the deck or ground under it: "+pot.Name);
        }
        foreach(var wellName in new[]{"Village well","Komorebi well"})
        {
            var well=g.World.GetNode<Node3D>(wellName);var wellMesh=ActorVisual.Descendants(well).OfType<MeshInstance3D>().Single();var wellBox=wellMesh.GlobalTransform*wellMesh.GetAabb();
            Check(wellMesh.Mesh.GetFaces().Length/3<10000&&wellMesh.MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,NormalEnabled:true,AlbedoColor.R:>1}&&Math.Abs(wellBox.Position.Y-Hoshikawa.World.Height(well.Position.X,well.Position.Z))<.05f&&wellBox.Size.Y>2.6f,
                $"the {wellName} is Tripo's textured model, brightened, grounded, {wellMesh.Mesh.GetFaces().Length/3} triangles");
            var post=space.IntersectRay(PhysicsRayQueryParameters3D.Create(well.GlobalPosition+new Vector3(2,1.5f,0),well.GlobalPosition+new Vector3(0,1.5f,0),1));
            var wellRoof=space.IntersectRay(PhysicsRayQueryParameters3D.Create(well.GlobalPosition+Vector3.Up*6,well.GlobalPosition+Vector3.Up*1.2f,Hoshikawa.World.CameraLayer));
            Check(post.Count>0&&Math.Abs(((Vector3)post["position"]).X-well.GlobalPosition.X-.9f)<.05f&&wellRoof.Count>0,$"the {wellName}'s posts block the player and its roof stops the camera");
        }
        foreach(var (model,x,z,height) in new[]{("lantern",-2.6f,57.5f,1.75f),("lantern",.6f,57.5f,1.75f),("lantern",-6.5f,17.5f,1.75f),("lantern",-6.5f,29f,1.75f),("cart",12.9f,1.6f,1f),("notice",6.4f,17.2f,2.3f),("scarecrow",33.6f,25.8f,1.7f),
            ("lantern",-3.9f,-270.5f,1.75f),("lantern",3.9f,-270.5f,1.75f),("cart",19f,-261f,1f),("notice",5.6f,-251.6f,2.3f),("scarecrow",-29f,-257f,1.7f)})
        {
            var prop=g.World.GetChildren().OfType<Node3D>().Single(n=>Math.Abs(n.Position.X-x)<.01f&&Math.Abs(n.Position.Z-z)<.01f&&n.GetChildren().OfType<StaticBody3D>().Any());
            var mesh=ActorVisual.Descendants(prop).OfType<MeshInstance3D>().Single();var box=mesh.GlobalTransform*mesh.GetAabb();int tris=mesh.Mesh.GetFaces().Length/3;
            var hit=space.IntersectRay(PhysicsRayQueryParameters3D.Create(prop.ToGlobal(new(0,.6f,3)),prop.ToGlobal(new(0,.6f,0)),1));
            Check(tris<10000&&mesh.MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,NormalEnabled:true,AlbedoColor.R:>1}&&Math.Abs(box.Position.Y-Hoshikawa.World.Height(x,z))<.05f&&Math.Abs(box.Size.Y-height)<.1f
                &&hit.Count>0&&prop.IsAncestorOf((Node)hit["collider"]),$"the {model} at ({x}, {z}) is Tripo's textured model, brightened, grounded and solid, {tris} triangles");
        }
        // The second Tripo batch: every model is placed, its own GLB, textured and brightened like the first.
        var placed=g.World.FindChildren("*","Node3D",true,false).OfType<Node3D>().Where(n=>n.SceneFilePath.StartsWith("res://assets/models/")&&!n.SceneFilePath.Contains("/props/"))
            .GroupBy(n=>n.SceneFilePath.GetFile().GetBaseName()).ToDictionary(x=>x.Key,x=>x.ToArray());
        var batch="shrine torii bridge ishigaki festival_mast street_lamp laundry woodpile tea_bench chochin tomato village_bench village_barrel".Split(' ');
        Check(batch.All(m=>placed.TryGetValue(m,out var n)&&n.All(x=>ActorVisual.Descendants(x).OfType<MeshInstance3D>().Single().MaterialOverride is BaseMaterial3D{AlbedoTexture:not null,AlbedoColor.R:>1})),
            "the shrine, torii, bridges, terrace wall, festival masts, street lamps, laundry, woodpile, tea bench, chochin, tomatoes, benches and barrels are Tripo's: "+string.Join(", ",batch.Select(m=>$"{m} {(placed.TryGetValue(m,out var n)?n.Length:0)}")));
        var villageTrees=g.World.GetChildren().OfType<Node3D>().Where(n=>n.Position.Z>0&&n.Position.Z<76&&Math.Abs(n.Position.X)<40&&n.GetChildren().OfType<StaticBody3D>().Any()
            &&"keyaki sugi sakura bamboo shrub".Split(' ').Any(s=>n.Name.ToString().Contains(s))).ToArray();
        Check(villageTrees.Length>=30,$"Hoshikawa is planted with {villageTrees.Length} trees and shrubs");
        var komorebiTrees=g.World.GetChildren().OfType<Node3D>().Where(n=>n.Position.Z<-232&&Math.Abs(n.Position.X)<40&&n.GetChildren().OfType<StaticBody3D>().Any()
            &&"keyaki shrub kaki".Split(' ').Any(s=>n.Name.ToString().StartsWith(s))).ToArray();
        var kaki=komorebiTrees.Where(n=>n.Name.ToString().StartsWith("kaki")).ToArray();
        Check(kaki.Length==9&&komorebiTrees.Count(n=>n.Name.ToString().StartsWith("shrub"))==9,$"Komorebi's orchard has nine persimmon trees and its courtyards nine shrubs, of {komorebiTrees.Length} trees");
        // Every persimmon hangs in a tree's crown: inside its bounds and over a metre up.
        var persimmons=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Orchard persimmon")).ToArray();
        var crowns=kaki.Select(t=>(Tree:t,Box:ActorVisual.Descendants(t).OfType<MeshInstance3D>().Select(m=>m.GlobalTransform*m.GetAabb()).Aggregate((a,b)=>a.Merge(b)))).ToArray();
        var hung=persimmons.Select(p=>crowns.Where(c=>c.Box.HasPoint(p.Position))
            .Select(c=>p.Position.Y-c.Tree.Position.Y).DefaultIfEmpty(-1).Max()).ToArray();
        Check(persimmons.Length==9*14&&hung.All(h=>h>1),$"{persimmons.Length} persimmons hang in the orchard's crowns, the lowest {hung.Min():F2} m up");
        foreach(var tree in villageTrees.Concat(komorebiTrees))
        {
            Check(Math.Abs(tree.Position.Y-Hoshikawa.World.Height(tree.Position.X,tree.Position.Z))<.01f,"village tree grounded: "+tree.Name);
            float bottom=ActorVisual.Descendants(tree).OfType<MeshInstance3D>().Min(m=>(m.GlobalTransform*m.GetAabb()).Position.Y);
            float r=((CylinderShape3D)tree.GetChildren().OfType<StaticBody3D>().Single().GetChild<CollisionShape3D>(0).Shape).Radius*tree.Scale.X;
            Check(Enumerable.Range(0,8).All(i=>Hoshikawa.World.Height(tree.Position.X+r*Mathf.Cos(i*Mathf.Tau/8),tree.Position.Z+r*Mathf.Sin(i*Mathf.Tau/8))>=bottom),"village tree base meets sloped ground: "+tree.Name);
        }
        float railTilt=0;var rails=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Fence rail")).ToArray();
        Check(rails.Length>40,$"field fences are railed ({rails.Length} rails)");
        foreach(var rail in rails)
        {
            var ends=new[]{rail.GetAabb().Position.Z,rail.GetAabb().End.Z}.Select(z=>rail.GlobalTransform*new Vector3(0,0,z)).Select(e=>e.Y-Hoshikawa.World.Height(e.X,e.Z)).ToArray();
            railTilt=Math.Max(railTilt,Math.Abs(ends[0]-ends[1]));
        }
        Check(railTilt<.08f,$"fence rails follow the ground (worst end-to-end height difference {railTilt:F2} m)");
        var lawn=ActorVisual.Descendants(g.World.GetNode("Village grass")).OfType<MeshInstance3D>().SelectMany(m=>m.Mesh.GetFaces().Select(v=>m.GlobalTransform*v)).ToArray();
        Check(lawn.Length>0&&lawn.All(v=>!Hoshikawa.World.OnFootpath(new(v.X,v.Z),0)),"village grass keeps off the footpaths");
        var reeds=ActorVisual.Descendants(g.World.GetNode("River reeds")).OfType<MeshInstance3D>().SelectMany(m=>m.Mesh.GetFaces().Select(v=>m.GlobalTransform*v)).ToArray();
        Check(reeds.Length>0&&reeds.All(v=>!Hoshikawa.World.OnFootpath(new(v.X,v.Z),0)&&!Hoshikawa.World.Landing(new(v.X,v.Z),0)&&!(Math.Abs(v.X)<3.6f&&v.Z is >-13.5f and <-2.5f)&&!(Math.Abs(v.Z-15)<1.2f&&v.X is >17 and <21.6f)),
            $"reeds line the brook and river, clear of the footpaths, the landings, the stone bridge and the footbridge ({reeds.Length/9} blades)");
        // Scene 1 plays as a visual novel driven by the real key path: E first finishes the typing line, then moves on.
        async Task Tap(Key key)
        {
            Input.ParseInputEvent(new InputEventKey {Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey {Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames(1);
        }
        g.Begin();
        Check(g.Mode==GameMode.Dialogue&&g.Speaker==""&&g.Script.SequenceEqual(Prologue.Opening)&&!g.Player.Visible&&g.Blackout>0&&g.GetViewport().GetCamera3D()!=g.Camera,
            "the journey opens from black on narration, the scene camera over the valley");
        // The city moved to the north-west ridge beyond the station. The opening plays the city shot itself: assert the actual scene
        // camera's pose, then the built and merged skyline's bounds against that camera's real frustum. Finding the hidden originals or
        // checking the far plane alone would pass even if Opening.0 cued another shot.
        var cityCamera=g.GetViewport().GetCamera3D();
        var (cityEye,cityAt,_,_)=Game.Shots["city"];
        var paintedEye=new Vector3(cityEye.X,Math.Max(cityEye.Y,Hoshikawa.World.Height(cityEye.X,cityEye.Z)+3),cityEye.Z);
        Check(cityCamera.GlobalPosition.DistanceTo(paintedEye)<.01f&&(-cityCamera.GlobalBasis.Z).Dot((new Vector3(cityAt.X,cityAt.Y,cityAt.Z)-paintedEye).Normalized())>.999f
            &&cityCamera.Fov==50&&cityCamera.Far==Game.SceneFar,
            $"the opening plays the city shot: the scene camera at its eye and heading, {cityCamera.Fov} degrees, far {cityCamera.Far}");
        await Frames(2);cityCamera=g.GetViewport().GetCamera3D();
        var cityColor=new Color("728e8c");
        var skyline=g.World.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>()
            .Where(m=>m.Visible&&m.Mesh is ArrayMesh&&m.MaterialOverride is StandardMaterial3D mat
                &&Math.Abs(mat.AlbedoColor.R-cityColor.R)<.001f&&Math.Abs(mat.AlbedoColor.G-cityColor.G)<.001f&&Math.Abs(mat.AlbedoColor.B-cityColor.B)<.001f).ToArray();
        var bounds=skyline.Length==1?skyline[0].GlobalTransform*skyline[0].Mesh.GetAabb():new Aabb();
        var corners=Enumerable.Range(0,8).Select(i=>bounds.Position+new Vector3((i&1)==0?0:bounds.Size.X,(i&2)==0?0:bounds.Size.Y,(i&4)==0?0:bounds.Size.Z)).ToArray();
        Check(skyline.Length==1&&bounds.Size.X>20&&Math.Abs(bounds.Size.Z-3)<.01f&&corners.All(c=>cityCamera.IsPositionInFrustum(c)),
            $"the built city skyline is one merged mesh {bounds.Size.X:F1} x {bounds.Size.Y:F1} x {bounds.Size.Z:F1} m at {bounds.GetCenter()}, every corner in the opening camera's frustum");
        Check(g.Hud.Portrait("Mio")!=null&&g.World.Residents.All(r=>g.Hud.Portrait(r.Name)!=null)&&g.Hud.Portrait("Zero")==null,"Mio and every resident have a dialogue portrait; unseen Zero has none");
        Check(Hud.Icons.All(n=>Hud.Icon(n) is {} t&&t.GetWidth()==256&&t.GetHeight()==256)&&ResourceLoader.Exists("res://assets/art/ui/logo.png"),$"all {Hud.Icons.Length} HUD icons and the title logo load, the icons 256 px square");
        Check(g.World.Residents.All(r=>r.Body.GetChildren().OfType<Label3D>().Single() is {VisibilityRangeEnd:>0 and <20} label&&label.Layers==Hoshikawa.World.NameLayer)&&(g.GetViewport().GetCamera3D().CullMask&Hoshikawa.World.NameLayer)==0,
            "residents' names float over them only near the follow camera, never in a scene's shots");
        var voiced=Prologue.SceneNames.Where(s=>!Prologue.Unvoiced.Contains(s.Value)).SelectMany(s=>s.Key.Select((b,i)=>(b.Speaker,Key:$"{s.Value}.{i}",Path:$"res://assets/audio/voice/ja/{b.Speaker}/{s.Value}.{i}.mp3")))
            .Where(b=>Prologue.Cast.Contains(b.Speaker)&&!Prologue.Unrecorded.Contains(b.Key)).ToArray();
        Check(voiced.Length>0&&voiced.All(b=>ResourceLoader.Load(b.Path) is AudioStreamMP3 mp3&&mp3.GetLength()>.5),$"each of the cast's {voiced.Length} recorded prologue lines has its Japanese voice at its beat");
        Check(g.Sounds.Count==18&&g.Sounds.Values.All(s=>s!=null&&s.GetLength()>.1)&&new[]{"attack1","attack2","attack3","skill","hurt"}.All(b=>g.Sounds.ContainsKey("mio_"+b)),"every combat sound and each of Mio's five combat shouts loads");
        bool openingFar=true;void WatchOpening(){openingFar&=g.GetViewport().GetCamera3D().Far==Game.SceneFar;}
        g.GetTree().ProcessFrame+=WatchOpening;
        await Frames(10);Check(g.Reveal>0&&g.Reveal<g.Dialogue.Length,"dialogue text types out");
        await Tap(Key.E);Check(g.Beat==0&&g.Reveal==g.Dialogue.Length,"the first press completes the typing line instead of skipping it");
        int presses=1;
        async Task To(int beat){while(g.Mode==GameMode.Dialogue&&g.Beat<beat&&presses<200){await Tap(Key.E);presses++;}}
        while(g.Script.SequenceEqual(Prologue.Opening)&&presses<20){openingFar&=g.GetViewport().GetCamera3D().Far==Game.SceneFar;await Tap(Key.E);presses++;}
        g.GetTree().ProcessFrame-=WatchOpening;
        Check(presses==2*Prologue.Opening.Length&&g.InRoom&&!g.World.Visible&&g.Player.Visible&&g.Mode==GameMode.Dialogue&&g.Script.SequenceEqual(Prologue.Intro)&&g.Speaker=="Zero",
            $"the narration ends in Mio's room, a map of its own, where Zero wakes her ({presses} presses)");
        Check(openingFar&&g.GetViewport().GetCamera3D().Far==Game.SceneFar,"the scene camera's one 500 m far holds through every shot, with no per-shot change");
        bool Sheathed()=>ActorVisual.Descendants(g.Player.Model).OfType<MeshInstance3D>().Where(m=>m.Name.ToString().StartsWith("Sword")).All(m=>!m.Visible);
        Check(g.Player.Visual.Clip=="sleep"&&g.Player.GlobalPosition.DistanceTo(g.Room!.GlobalPosition+Hoshikawa.World.Bed)<.01f&&Sheathed()&&g.Voice.Playing&&g.Voice.Stream?.ResourcePath=="res://assets/audio/voice/ja/Zero/Intro.0.mp3",
            "she sleeps on her futon, her sword left on its rack, and Zero's voice wakes her in Japanese");
        // The clip's blend is run out rather than waited for: a wait lets a short line finish typing in Chinese, saving a press.
        g.Player.Visual.Animator!.Advance(.5f);var sleeper=ActorVisual.Descendants(g.Player.Model).OfType<Skeleton3D>().First();var cover=g.Room!.GetNode<MeshInstance3D>("Blanket");
        var quilt=((ArrayMesh)cover.Mesh).SurfaceGetArrays(0)[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array().Select(v=>v+cover.Position).ToArray();
        bool Covered(Vector3 p)=>quilt.Where(v=>new Vector2(v.X-p.X,v.Z-p.Z).Length()<.04f).Select(v=>v.Y).DefaultIfEmpty(0).Max()>p.Y+.02f;
        Check(new[]{"LeftLeg","RightLeg","LeftFoot","RightFoot","LeftHand","RightHand"}.All(b=>Covered(g.Room!.ToLocal(sleeper.GlobalTransform*sleeper.GetBoneGlobalPose(sleeper.FindBone(b)).Origin))),
            "asleep, her knees, feet and hands lie under the cover draped over her");
        // From here to the end of Yui's scene at the gate, every frame's camera step and turn within a scene is measured: past a scene's
        // first beat the camera only ever moves, never cuts, because the owner finds frequent complete view changes sickening.
        float leap=0,turn=0;Transform3D? seen=null;bool sceneFar=true;
        void Watch(){if(g.Staged)sceneFar&=g.GetViewport().GetCamera3D().Far==Game.SceneFar;var c=g.GetViewport().GetCamera3D().GlobalTransform;if(g.Staged&&g.Beat>0&&seen is {} s){leap=Math.Max(leap,c.Origin.DistanceTo(s.Origin));turn=Math.Max(turn,Mathf.RadToDeg(c.Basis.Z.AngleTo(s.Basis.Z)));}seen=g.Staged?c:null;}
        g.GetTree().ProcessFrame+=Watch;
        presses=0;await To(2);Check(g.Player.Visual.Clip=="wake","at Zero's second call she sits up");
        await To(3);Check(g.Player.Visual.Clip=="terminal_sit","sitting, she lifts the terminal on her wrist to answer");
        await To(6);Check(g.Player.Visual.Clip=="rise","she gets up as Zero smells the paddies");
        await To(7);await Tap(Key.E);presses++;Check(g.Voice.Playing&&g.Voice.Stream?.ResourcePath=="res://assets/audio/voice/ja/Mio/Intro.7.mp3","Mio answers in Japanese");
        await Tap(Key.E);presses++;Check(g.Beat==8&&g.Voice.Playing&&g.Voice.Stream?.ResourcePath=="res://assets/audio/voice/ja/Zero/Intro.8.mp3","Zero's reply cuts her voice off and plays its own");
        await Tap(Key.E);presses++;Check(g.Reveal==g.Dialogue.Length&&g.Voice.Playing,"completing the typing line lets its voice play on");
        await To(9);var toShot=g.ShotTarget.Eye-g.Player.GlobalPosition;
        Check(g.Player.Facing.Dot((toShot with {Y=0}).Normalized())>.8f&&toShot.Length()<2.2f,"for Zero's news of the train the camera moves round to her face");
        await To(Prologue.Intro.Length);
        Check(g.Mode==GameMode.Playing&&presses==2*Prologue.Intro.Length&&g.InRoom&&g.Objective=="Head outside"&&g.Staged,
            $"the waking scene plays every line, two presses each ({presses}), and leaves Mio to head outside while the camera swings back");
        await Frames((int)(Game.CameraBack*60)+10);var ahead=-g.Camera.GlobalBasis.Z;var door=g.Room!.GlobalPosition+Hoshikawa.World.RoomDoor-g.Player.GlobalPosition;
        Check(g.GetViewport().GetCamera3D()==g.Camera&&new Vector2(ahead.X,ahead.Z).Normalized().Dot(new Vector2(door.X,door.Z).Normalized())>.95f,
            "the follow camera takes over behind her, looking at the door out");
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>Hoshikawa.World.RoomAt.Y-.1f,"she stands on the tatami");
        Check((float)cover.Get("blend_shapes/sit")==0&&(float)cover.Get("blend_shapes/folded")==1,"and her cover lies folded at the futon's foot");
        string Art(string node)=>(g.Room!.GetNode<MeshInstance3D>(node).MaterialOverride as StandardMaterial3D)?.AlbedoTexture?.ResourcePath??"";
        Check(new[]{"Tatami","North wall","Post","Engawa","Shoji","Blanket","Photo"}.All(n=>Art(n).StartsWith("res://assets/art/room/"))&&g.Room!.GetNode<MeshInstance3D>("View").CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
            "her room is Codex's art, tatami to Shio's photograph, and the painted view out of the shoji casts no shadow over it");
        var yard=g.Room!.GetNode<MeshInstance3D>("Garden").GetAabb();
        Check(yard.Position.Y<-.4f&&yard.Size.X>20&&g.Room!.GetChildren().Count(n=>n.Name.ToString().StartsWith("shrub"))>=12&&g.Room!.GetNodeOrNull("Underfloor")!=null&&g.Room!.GetNodeOrNull("Terrace edge")!=null,
            "past the engawa her house stands on posts and stones in a hedged garden, whose terrace edge looks out over the painted paddies");
        void Indoors(Vector3 spot){Place(g.Player,g.Room!.GlobalPosition+spot+Vector3.Up*.05f);}
        Indoors(Hoshikawa.World.Photo);await Frames(5);
        Check(g.Interaction()==("",Localization.T("PHOTO")),"the photograph on the wall can be looked at");
        g.Interact();Check(g.Mode==GameMode.Dialogue&&g.Script.SequenceEqual(Prologue.Photo)&&g.Speaker=="Mio","Mio greets her mother's photograph, and Zero hurries her on");g.EndDialogue();
        Indoors(Hoshikawa.World.RoomDoor);await Frames(5);
        Check(g.Interaction()==("",Localization.T("DOOR"))&&g.Objective=="Head outside","the door out is her objective");
        g.Interact();var yui=g.Actor("Yui");
        Check(!g.InRoom&&g.World.Visible&&!Sheathed()&&g.Player.GlobalPosition.DistanceTo(new(Hoshikawa.World.MioDoor.X,Hoshikawa.World.Height(Hoshikawa.World.MioDoor.X,Hoshikawa.World.MioDoor.Z)+.1f,Hoshikawa.World.MioDoor.Z))<.01f,
            "out of the door the valley comes back, Mio on her doorstep with her sword");
        Check(g.Mode==GameMode.Dialogue&&g.Script.SequenceEqual(Prologue.Gate)&&g.Speaker=="Yui"&&yui.Visual.Clip=="wave"&&g.Player.Facing.Dot((yui.Body.GlobalPosition-g.Player.GlobalPosition).Normalized())>.9f,
            "Yui is waving at the gate, and Mio turns to her");
        while(g.Mode==GameMode.Dialogue&&presses<400){await Tap(Key.E);presses++;}
        g.GetTree().ProcessFrame-=Watch;
        Check(sceneFar&&leap<.2f&&turn<6,$"the waking scene and Yui's at the gate move their camera between shots, keep the {Game.SceneFar} m far plane, and never cut (largest step {leap:F2} m, turn {turn:F1} degrees a frame)");
        Check(yui.Visual.Clip=="run"&&g.Objective=="Speak to Renji at the workshop","Yui races off to the workshop");
        var gate=yui.Body.GlobalPosition;await Frames(30);
        Check(yui.Body.GlobalPosition.X<gate.X-1,"she runs west along the footpath");
        g.FinishWalks();
        Check(new Vector2(yui.Body.GlobalPosition.X-Game.YuiWorkshop.At.X,yui.Body.GlobalPosition.Z-Game.YuiWorkshop.At.Z).Length()<.01f&&yui.Visual.Clip=="idle","she waits by Renji's bench");
        var waits=yui.Body.GlobalPosition+Vector3.Back*2;Place(g.Player,waits with {Y=Hoshikawa.World.Height(waits.X,waits.Z)+.1f});await Frames(5);
        g.Interact();Check(g.Script.SequenceEqual(Prologue.YuiWaits),"before Renji has heard, Yui sends Mio to him");g.EndDialogue();
        g.CameraYaw=0;g.Player.Respawn();await Frames(5);
        foreach(var resident in g.World.Residents)
        {
            // Settle on the talk spot under physics first, so a spot inside a prop or wall fails here instead of passing by teleport.
            var talk=resident.Body.GlobalPosition+Vector3.Back*2;talk.Y=Hoshikawa.World.Height(talk.X,talk.Z)+.1f;
            Place(g.Player,talk);await Frames(10);
            Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-talk.X,g.Player.GlobalPosition.Z-talk.Z).Length()<.2f,"talk spot is standable: "+resident.Name);
            g.Interact();
            Check(g.Mode==GameMode.Dialogue&&g.Speaker==resident.Name,"dialogue: "+resident.Name);
            if(resident.Name=="Renji")Check(g.Voice.Playing&&g.Voice.Stream?.ResourcePath=="res://assets/audio/voice/ja/Renji/Briefing.0.mp3"&&g.Actor("Yui").Body.GlobalPosition.DistanceTo(resident.Body.GlobalPosition)<4,"Renji opens the briefing in his Japanese voice; Yui stands by");
            if(resident.Name=="Chiyo")Check(g.Speaker=="Chiyo"&&g.Voice.Stream==null&&g.Script.Any(b=>b.Speaker=="Mio")&&g.Script.Any(b=>b.Text.Contains("Shio")),"Chiyo, who is not in the cast, speaks silently and recognises Shio's terminal at the first meeting");
            g.Mode=GameMode.Playing;
        }
        Check(g.QuestStage==1,"Renji starts the relay mission");
        // The history logs each line as a scene shows it and opens over the scene, which holds still under it; held CTRL fast-forwards.
        async Task Wheel(MouseButton button)
        {
            Input.ParseInputEvent(new InputEventMouseButton {ButtonIndex=button,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventMouseButton {ButtonIndex=button,Pressed=false});await Frames(1);
        }
        g.Play(Prologue.Briefing);await Frames(5);
        Check(g.Log[^1]==("Briefing",0,"Renji",Prologue.Briefing[0].Text,"res://assets/audio/voice/ja/Renji/Briefing.0.mp3")&&g.Log.Count(l=>l.Scene=="Intro")==Prologue.Intro.Length&&g.Voice.Playing,
            $"the history holds every line heard so far ({g.Log.Count}), the waking scene's among them, and ends on the line on screen");
        await Tap(Key.L);float typed=g.Reveal;await Frames(10);
        Check(g.Mode==GameMode.History&&g.Voice.StreamPaused&&g.LogScroll==0&&g.Reveal==typed&&typed<g.Dialogue.Length,"L opens the history over the scene, which stops typing and pauses its voice");
        await Tap(Key.Up);await Tap(Key.Up);await Wheel(MouseButton.WheelUp);await Wheel(MouseButton.WheelDown);
        Check(g.LogScroll==2,"up and the wheel step back through the history, down and the wheel forward");
        for(int i=0;i<4;i++)await Tap(Key.Down);Check(g.LogScroll==0,"and no further than the newest line");
        await Tap(Key.E);Check(g.Replaying==g.Log.Count-1&&g.Voice.StreamPaused&&g.Mode==GameMode.History,"E replays the voice of the line at the bottom, Renji's, while the scene's own stays paused");
        int waking=g.Log.FindLastIndex(l=>l.Scene=="Intro"&&l.Speaker=="Zero"&&l.Voice!=null);g.LogScroll=g.Log.Count-1-waking;await Frames(2);
        g.GetViewport().PushInput(new InputEventMouseButton {ButtonIndex=MouseButton.Left,Pressed=true,Position=g.Hud.Shown.Single(l=>l.Line==waking).Rect.GetCenter()},true);await Frames(1);
        Check(g.Replaying==waking&&g.Mode==GameMode.History,"a click on a line replays its voice, here Zero's in the waking scene");
        int mute=g.Log.FindLastIndex(l=>l.Voice==null&&l.Speaker!="");Check(mute>=0&&!g.Replay(mute)&&g.Replaying==waking,$"a silent resident's line, {g.Log[mute].Speaker}'s, has no voice to replay");
        g.LogScroll=0;await Tap(Key.L);
        Check(g.Mode==GameMode.Dialogue&&!g.Voice.StreamPaused&&g.Voice.Playing&&g.Beat==0&&g.Replaying==-1,"L closes it to the same line, the replay stopped and the line's own voice playing on");
        await Wheel(MouseButton.WheelUp);Check(g.Mode==GameMode.History,"the wheel opens the history too");
        await Tap(Key.Escape);Check(g.Mode==GameMode.Dialogue&&g.Beat==0,"and escape closes the history, not the scene");
        Hold("skip");await Frames(1);
        Check(g.Beat==1&&!g.Voice.Playing&&g.Reveal==g.Dialogue.Length,"holding CTRL moves on at once, cutting Renji's voice, and shows the next line whole");
        Release("skip");await Frames(1);
        Check(g.Beat==1&&g.Voice.Playing&&g.Voice.Stream?.ResourcePath=="res://assets/audio/voice/ja/Yui/Briefing.1.mp3","let go, the line it stopped on speaks, Yui's");
        Hold("skip");while(g.Beat<9&&g.Mode==GameMode.Dialogue)await Frames(1);Release("skip");await Tap(Key.L);
        var camera=g.GetViewport().GetCamera3D();var view=camera.GlobalTransform;await Frames(10);
        Check(g.Mode==GameMode.History&&camera.GlobalTransform.IsEqualApprox(view),"the scene's camera holds still in its move to Yui while the history is open");
        await Tap(Key.L);await Frames(5);Check(g.Beat==9&&!camera.GlobalTransform.IsEqualApprox(view),"and carries on with it once the history closes");
        Hold("skip");await Frames(1);
        bool silent=true;int fast=1;while(g.Mode==GameMode.Dialogue&&fast<600){await Frames(1);fast++;silent&=!g.Voice.Playing;}Release("skip");
        Check(g.Mode==GameMode.Playing&&silent&&g.Log.TakeLast(Prologue.Briefing.Length).Select(l=>(l.Speaker,l.Text)).SequenceEqual(Prologue.Briefing)&&fast<=Prologue.Briefing.Length*6,
            $"held, fast-forward runs the rest of the briefing out unvoiced in {fast} frames, every line into the history");
        await Frames(20);
        Check(yui.Visual.Clip=="walk"&&g.Actor("Renji").Visual.Clip=="work","after the briefing Yui walks to the clinic, and Renji goes back to his bench");
        g.FinishWalks();Check(new Vector2(yui.Body.GlobalPosition.X-Game.YuiClinic.At.X,yui.Body.GlobalPosition.Z-Game.YuiClinic.At.Z).Length()<.01f,"Yui waits outside the clinic");
        Place(g.Player,g.World.Residents.Single(r=>r.Name=="Chiyo").Body.GlobalPosition+Vector3.Back*2);await Frames(5);g.Interact();
        Check(g.Speaker=="Chiyo"&&g.Script.Count==1,"a first-meeting scene plays once, then the resident's usual line");g.EndDialogue();
        // A scene pauses the swing's timer and stands Mio at ease, so one begun mid-swing would resume it with her standing.
        await Press("attack");await Tap(Key.E);
        Check(g.Mode==GameMode.Playing&&!g.Player.Free&&g.Player.Visual.Clip.StartsWith("attack"),"E in the middle of a swing starts no scene");
        await Frames(60);await Tap(Key.E);
        Check(g.Mode==GameMode.Dialogue&&g.Speaker=="Chiyo"&&g.Player.Free,"once the swing is over, E talks to her as before");g.EndDialogue();
        var opponent=g.Enemies[0];
        Vector3 spot=new(0,Hoshikawa.World.Height(0,-29)+.1f,-29);
        // Mio faces north (-Z) and the robot faces her (+Z) unless a check turns it round.
        Place(g.Player,spot);opponent.GlobalPosition=spot+Vector3.Forward*2;opponent.Model.Rotation=Vector3.Zero;g.Player.Model.Rotation=new(0,Mathf.Pi,0);g.Player.Health=100;await Frames(12);
        Hold("guard");await Frames(2);
        float hp=g.Player.Health;string response=g.Player.ReceiveHit(opponent,false);
        Check(response=="deflected"&&g.Player.Health==hp&&opponent.Posture==48,"timed deflect damages enemy posture without health loss");
        if(DisplayServer.GetName()!="headless")g.SaveScreenshot("res://artifacts/combat-deflect.png");
        await Frames(20);while(g.Player.DeflectWindow>0)await Frames(1);response=g.Player.ReceiveHit(opponent,false);
        Check(response=="guarded"&&g.Player.Posture>0,$"late guard builds player posture: response={response}, guard={g.Player.Guarding}, window={g.Player.DeflectWindow}, posture={g.Player.Posture}");
        response=g.Player.ReceiveHit(opponent,true);
        Check(response=="hit"&&g.Player.Health==hp-Enemy.PerilousDamage,$"perilous strike bypasses guard and takes {Enemy.PerilousDamage} vitality");Release("guard");
        await Frames(65);g.Player.Dodge(Vector3.Right);hp=g.Player.Health;
        Check(g.Player.ReceiveHit(opponent,true)=="evaded"&&g.Player.Health==hp,"dodge evades perilous damage");
        await Frames(50);Place(g.Player,spot);opponent.GlobalPosition=spot+Vector3.Forward*2;g.Player.Model.Rotation=new(0,Mathf.Pi,0);
        bool Fx(string name)=>g.GetChildren().Any(n=>n.Name.ToString().Contains(name));
        float enemyHp=opponent.Health;await Press("attack",2);for(int i=0;i<30&&opponent.Health==enemyHp;i++)await Frames(1);
        Check(Engine.TimeScale<1&&Fx("Sparks")&&Fx("Cut streak"),"a landed swing holds the valley in a brief hit-stop, throws sparks and cuts a streak across the plating");await Frames(40);
        Check(enemyHp-opponent.Health==Enemy.SwordDamage&&!opponent.Dead&&Engine.TimeScale==1,"from the front a swing only scratches a robot's plating");
        float afterHit=opponent.Health;await Frames(30);Check(opponent.Health==afterHit,"one swing cannot hit again after its active frame");
        // With no robot near, a second press during the first swing waits for its link, well before its end, and each swing lunges.
        opponent.GlobalPosition=spot+Vector3.Forward*14;Place(g.Player,spot);await Frames(30);var lungeFrom=g.Player.GlobalPosition;var trail=g.Player.GetNode<SwordTrail>("Sword trail");
        await Press("attack");await Frames(4);bool slashing=trail.Emitting&&(trail.GlobalTransform*trail.Mesh.GetAabb()).Grow(.05f).HasPoint(trail.Blade().Tip);await Press("attack");string first=g.Player.Visual.Animator!.CurrentAnimation.ToString();await Frames((int)(Player.Swings[0].Link*60)-8);
        Check(first.Contains("attack1")&&g.Player.Visual.Animator.CurrentAnimation.ToString().Contains("attack2"),$"a queued attack chains at the first swing's link ({first} -> {g.Player.Visual.Animator.CurrentAnimation})");
        float blade=trail.Blade().Base.DistanceTo(trail.Blade().Tip);
        Check(slashing&&blade>.25f&&blade<.6f,$"the sword trail's ribbon follows the blade while it swings ({blade:F2} m)");
        await Frames(40);var stepped=g.Player.GlobalPosition-lungeFrom;
        Check(stepped.Z<-.7f&&Math.Abs(stepped.X)<.1f,$"the two swings lunge Mio forward ({-stepped.Z:F2} m)");
        opponent.Reset();opponent.GlobalPosition=spot+Vector3.Forward*4.2f;opponent.Model.Rotation=Vector3.Zero;Place(g.Player,spot);await Frames(30);
        Check(g.Player.SkillCharges==Player.MaxSkillCharges&&g.Player.Skill()&&g.Player.SkillCharges==Player.MaxSkillCharges-1,"Resonance Cut spends one of its charges");
        Check(!g.Player.Skill()&&g.Player.SkillCharges==Player.MaxSkillCharges-1,"Resonance Cut cannot be recast while it is cast");
        // The slam's hit-stop holds Mio about seven frames longer than the cast itself.
        int cast=(int)(Player.SkillLength*60)+15;await Frames((int)(Player.SkillSlam*60)+4);
        Check(opponent.Stunned&&opponent.Health==opponent.MaxHealth&&opponent.Posture==0&&Fx("Resonance wave")&&Fx("Resonance pillar"),"Resonance Cut's slam sends out its wave and stuns a robot at extended range, doing it no harm");
        Check(opponent.GetNode<CpuParticles3D>("Stun crackle").Emitting,"jade sparks crackle over a stunned robot");
        await Frames(cast-(int)(Player.SkillSlam*60)-4);
        opponent.GlobalPosition=spot+Vector3.Forward*2;Check(!g.Player.CanShutDown(opponent),"a robot facing Mio cannot be shut down, even stunned");
        opponent.Model.Rotation=new(0,Mathf.Pi,0);Check(g.Player.CanShutDown(opponent),"a robot in reach with its back to Mio can be shut down");
        int purse=g.Player.Growth.Stardust;g.Player.Attack();Check(opponent.Dead,"an attack from behind shuts a robot down outright");
        Check(g.Player.Growth.Stardust==purse+Stats.PatrolReward&&g.Gained==Stats.PatrolReward&&g.GainTime>0,$"a shut-down patrol leaves Mio {Stats.PatrolReward} stardust");
        opponent.Reset();opponent.GlobalPosition=spot+Vector3.Forward*2;opponent.Model.Rotation=Vector3.Zero;
        opponent.TakeHit(0,100);Check(opponent.Broken,"full posture opens execution window");
        g.Player.Attack();Check(opponent.Dead,"attack executes a broken robot");opponent.Reset();
        g.Player.Health=35;int herbs=bag.Count("remedy");
        Check(!g.Player.Use("remedy")&&g.Player.Health==35&&bag.Count("remedy")==herbs,"healing is blocked during an attack, and keeps the remedy");await Frames(70);
        Check(g.Player.Use("remedy")&&g.Player.Health==80&&bag.Count("remedy")==herbs-1,"remedy restores health and consumes one charge");
        // The items screen opens with I over play, or from the pause menu, uses the item shown with E or its Use button and closes back
        // to where it opened, play frozen under it.
        Button Focused()=>(Button)g.Hud.GetViewport().GuiGetFocusOwner();
        Button Labelled(string text)=>g.Hud.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text==text);
        int charges=g.Player.SkillCharges;g.Player.Health=30;await Tap(Key.I);herbs=bag.Count("remedy");
        Check(g.Mode==GameMode.Inventory&&g.Hud.Selected=="remedy"&&Focused().Text==""&&g.Hud.FindChildren("*","Button",true,false).Count(b=>((Button)b).Text=="")==bag.Held.Count(),
            "I opens the items screen with a slot for each item Mio holds, the first one focused and shown");
        var still=g.Player.GlobalPosition;Hold("forward");await Frames(10);Release("forward");
        Check(g.Player.GlobalPosition==still,"play stays frozen under the items screen");
        await Tap(Key.E);Check(g.Mode==GameMode.Inventory&&g.Player.Health==75&&bag.Count("remedy")==herbs-1,"E on the items screen uses the remedy it shows");
        await Tap(Key.Right);Check(g.Hud.Selected=="cell"&&!Labelled("Use").Disabled,"the arrow keys move the selection to the next slot, a resonance cell");
        await Tap(Key.Down);Check(Items.Get(g.Hud.Selected).Kind==ItemKind.Key&&!Labelled("Use").Visible,"and down to the key items, which have no Use button");
        await Tap(Key.I);Check(g.Mode==GameMode.Playing,"I closes the items screen back to play");
        await Tap(Key.Escape);Labelled("Items").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(g.Mode==GameMode.Inventory,"the pause menu's Items button opens the items screen");
        g.Player.SkillCharges=2;await Tap(Key.Right);Labelled("Use").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(g.Player.SkillCharges==3&&bag.Count("cell")==0&&g.Hud.Selected=="cell"&&Labelled("Use").Disabled,"its Use button spends the last resonance cell, which keeps its slot, now empty");
        await Tap(Key.Escape);Check(g.Mode==GameMode.Paused,"escape closes it back to the pause menu it came from");
        Labelled("Items").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);Labelled("Back").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(g.Mode==GameMode.Paused,"so does its Back button");
        // The settings screen opens from the pause menu or the title, sets the voice and the music each on its own bus with the arrow keys, and closes back with Esc or Back.
        HSlider Slider(string bus)=>g.Hud.FindChildren(bus,"HSlider",true,false).OfType<HSlider>().Single();
        float BusDb(string bus)=>AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(bus));
        Check(Volume.Buses.All(b=>AudioServer.GetBusIndex(b)>=0&&AudioServer.GetBusSend(AudioServer.GetBusIndex(b))=="Master"&&Volume.Level(b)==Volume.Steps&&BusDb(b)==0),"the voice and the music each have a bus under Master, at full volume");
        Check(g.Voice.Bus=="Voice"&&g.Music.Players.Values.All(p=>p.Bus=="Music"),"the dialogue voice plays on the voice bus and every music track on the music bus");
        Labelled("Settings").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(g.Mode==GameMode.Settings&&g.Hud.FindChildren("*","HSlider",true,false).Count==Volume.Buses.Length&&g.Hud.GetViewport().GuiGetFocusOwner()==Slider("Voice"),"the pause menu's Settings button opens the settings screen on the voice slider");
        await Tap(Key.Left);
        Check(Volume.Level("Voice")==Volume.Steps-1&&Slider("Voice").Value==Volume.Steps-1&&Math.Abs(BusDb("Voice")-Volume.Db(Volume.Steps-1))<.001f&&Volume.Level("Music")==Volume.Steps&&BusDb("Music")==0,"left on the voice slider lowers the voice bus a step and leaves the music alone");
        await Tap(Key.Down);Check(g.Hud.GetViewport().GuiGetFocusOwner()==Slider("Music"),"down moves to the music slider");
        for(int i=0;i<3;i++)await Tap(Key.Left);
        Check(Volume.Level("Music")==Volume.Steps-3&&Math.Abs(BusDb("Music")-Volume.Db(Volume.Steps-3))<.001f&&BusDb("Music")<BusDb("Voice"),"the music slider sets the music bus on its own");
        Check(!AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")),"a bus above level 0 is not muted");
        Slider("Music").Value=0;Check(Volume.Level("Music")==0&&BusDb("Music")<=-80&&AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")),"a slider at its left end mutes its bus");
        await Tap(Key.Down);Check(Focused().Text=="Back","down from the last slider reaches Back");
        await Tap(Key.Escape);Check(g.Mode==GameMode.Paused,"Esc closes the settings back to the pause menu");
        Labelled("Settings").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(Slider("Voice").Value==Volume.Steps-1&&Slider("Music").Value==0,"reopened, the sliders show the levels set");
        Labelled("Back").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);Check(g.Mode==GameMode.Paused,"the Back button closes it too");
        g.Mode=GameMode.Title;g.Hud.RefreshMenu();await Frames(2);Labelled("Settings").EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(g.Mode==GameMode.Settings&&g.SettingsFrom==GameMode.Title,"the title screen's Settings button opens it as well");
        await Tap(Key.Escape);Check(g.Mode==GameMode.Title,"and Esc returns to the title");
        var config=new ConfigFile();Volume.Write(config);Volume.Set("Voice",4,false);Volume.Set("Music",9,false);Volume.Read(config);
        Check(Volume.Level("Voice")==Volume.Steps-1&&Volume.Level("Music")==0,"the volumes round-trip through settings.cfg");
        config.SetValue("audio","Voice",99);config.SetValue("audio","Music",-5);Volume.Read(config);
        Check(Volume.Level("Voice")==Volume.Steps&&Volume.Level("Music")==0,"a saved volume out of range is clamped to the sliders' ends");
        foreach(string bus in Volume.Buses)Volume.Set(bus,Volume.Steps,false);
        g.Mode=GameMode.Paused;g.Hud.RefreshMenu();await Frames(2);
        g.SetPaused(false);g.Player.SkillCharges=charges;
        for(int charge=1;charge<Player.MaxSkillCharges;charge++){await Frames(cast);Check(g.Player.Skill(),$"Resonance Cut casts again on charge {charge+1}");}
        await Frames(cast);Check(g.Player.SkillCharges==0&&!g.Player.Skill(),$"with its {Player.MaxSkillCharges} charges spent Resonance Cut waits for a rest");
        var scout=g.Enemies.First(e=>e.Kind==Enemy.Scout);g.Player.Health=100;g.Player.Invulnerable=0;
        Check(scout.Health==scout.MaxHealth&&scout.MaxHealth<opponent.MaxHealth&&scout.Model.Scale.X<opponent.Model.Scale.X&&g.Player.ReceiveHit(scout,true)=="hit"&&g.Player.Health==100-scout.Strike(true)&&scout.Strike(true)<opponent.Strike(true),
            $"scouts are smaller, weaker and strike lighter than the patrols ({100-g.Player.Health:F1} damage)");
        // Drones: their own model on a spinning halo rotor, holding their height over the ground as they patrol; a full combo of the sword shuts one down.
        var drone=g.Enemies.First(e=>e.Kind==Enemy.Drone);var rotor=drone.Model.FindChild("Rotor") as Node3D;
        Check(drone.MaxHealth<scout.MaxHealth&&drone.Model.Scale.X<scout.Model.Scale.X&&drone.Strike(false)<scout.Strike(false)&&rotor!=null&&!ActorVisual.Descendants(drone.Model).OfType<Skeleton3D>().Any(),
            "drones are their own rotor model, smaller, weaker and lighter-hitting than the scouts");
        float Hover(Enemy e)=>e.GlobalPosition.Y-Hoshikawa.World.Height(e.GlobalPosition.X,e.GlobalPosition.Z);
        drone.SetPhysicsProcess(true);Place(g.Player,new(0,0,30));before=drone.GlobalPosition;var spin=rotor!.Basis;await Frames(60);
        Check(drone.State=="PATROL"&&drone.GlobalPosition.DistanceTo(before)>.4f&&Math.Abs(Hover(drone)-Enemy.Hover)<.12f&&drone.Model.Position.Y==Enemy.Lift&&!rotor.Basis.IsEqualApprox(spin),
            $"a drone patrols its loop holding its height over the ground ({Hover(drone):F2} m) and its body over that, its rotor turning");
        drone.SetPhysicsProcess(false);Place(g.Player,spot);drone.GlobalPosition=spot+Vector3.Forward*2;drone.Model.Rotation=Vector3.Zero;g.Player.Model.Rotation=new(0,Mathf.Pi,0);await Frames(12);
        purse=g.Player.Growth.Stardust;int hits=0;bool knocked=true;float left=drone.Health;
        for(int i=0;i<90&&!drone.Dead;i++)
        {
            if(i%10==0)await Press("attack");else await Frames(1);
            if(drone.Health<left){hits++;left=drone.Health;knocked&=drone.Dead||drone.Staggered;}
        }
        Check(drone.Dead&&hits==3&&knocked&&g.Player.Growth.Stardust==purse+Stats.DroneReward,$"three sword hits from the front shut a drone down, each knocking it off its swing, for {Stats.DroneReward} stardust");
        drone.SetPhysicsProcess(true);await Frames(40);spin=rotor.Basis;await Frames(10);drone.SetPhysicsProcess(false);
        Check(rotor.Basis.IsEqualApprox(spin)&&Math.Abs(drone.GlobalPosition.Y+drone.Model.Position.Y-Hoshikawa.World.Height(drone.GlobalPosition.X,drone.GlobalPosition.Z))<.02f&&drone.Model.Rotation.X>.4f,
            "a shut-down drone's rotor stops and it drops onto the ground, tipped forward");
        // Patrol and aggro also execute their own real physics loop.
        var live=g.Enemies[0];live.Reset();live.SetPhysicsProcess(true);
        Place(g.Player,new(0,0,30));before=live.GlobalPosition;await Frames(60);
        Check(live.GlobalPosition.DistanceTo(before)>.4f&&live.State=="PATROL","robot follows its patrol route");
        Place(g.Player,live.GlobalPosition+Vector3.Back*6);await Frames(30);Check(live.State=="PURSUE","robot acquires a nearby countryside player");
        Check(g.Music.Current=="battle","a robot after Mio brings in the battle music");
        g.Player.Health=100;g.Player.Invulnerable=0;g.Player.Stun=0;
        Place(g.Player,live.GlobalPosition+Vector3.Back*2);await Frames(110);
        Check(g.Player.Health==100-Enemy.StrikeDamage,$"enemy windup resolves a real strike that takes {Enemy.StrikeDamage} vitality");
        g.SetPaused(true);before=live.GlobalPosition;await Frames(30);Check(live.GlobalPosition==before,"pause freezes patrol simulation");g.SetPaused(false);
        live.Stun(.25f);await Frames(5);Check(live.State=="STUNNED"&&live.Badge=="stunned","a stun holds a robot, its stunned icon over its head");await Frames(20);Check(!live.Stunned&&live.State!="STUNNED","the stun wears off by itself");
        Place(g.Player,new(0,0,30));before=live.GlobalPosition;var facing=live.Forward;await Frames(10);
        Check(live.State=="RECOVER"&&live.GlobalPosition.DistanceTo(before)<.02f&&live.Forward.Dot(facing)>.999f,"a recovering robot stays put and keeps its facing even once Mio is out of its sight");
        // Stunned, it neither turns nor strikes while Mio walks round behind it; then her real attack input shuts it down.
        live.Stun(Enemy.ResonanceStun);var back=live.Forward;var behind=live.GlobalPosition-back*2;behind.Y=Hoshikawa.World.Height(behind.X,behind.Z)+.1f;Place(g.Player,behind);g.Player.Model.Rotation=new(0,Mathf.Atan2(back.X,back.Z),0);await Frames(30);
        Check(live.State=="STUNNED"&&live.Forward.Dot(back)>.999f&&g.Player.CanShutDown(live)&&live.Badge=="shutdown","a stunned robot keeps its back turned while Mio gets behind it, its icon now the shutdown one");
        await Press("attack");Check(live.Dead&&live.Badge=="","behind a robot, Mio's attack button shuts it down and clears its icon");
        Check(g.Music.Current=="battle","the battle music outlasts the fight a moment");await Frames((int)(Music.Calm*60)+10);
        Check(g.Music.Current=="relay","then the relay road's music returns");
        var growth=g.Player.Growth;purse=growth.Stardust;int standing=g.Patrols.Count(e=>!e.Dead);
        foreach(var e in g.Enemies)e.SetPhysicsProcess(false);foreach(var e in g.Patrols)e.Execute();
        Check(g.QuestStage==2&&g.Enemies.Where(e=>e.Kind==Enemy.Scout).All(e=>!e.Dead),"all three patrols disabled advances the mission, the scouts left standing");
        Check(growth.Stardust==purse+standing*Stats.PatrolReward,$"each patrol shut down once pays once ({standing} for {standing*Stats.PatrolReward} stardust)");
        // Hoshikawa's well is the save point. Resting there refills Mio and brings back the scouts she shut down, but not the patrols the mission
        // counts; its screen raises a stat a point for each level's cost and trades stardust for resonance cells.
        var downed=g.Enemies.First(e=>e.Kind==Enemy.Scout);purse=growth.Stardust;downed.Execute();
        Check(downed.Dead&&growth.Stardust==purse+Stats.ScoutReward,$"a shut-down scout leaves Mio {Stats.ScoutReward} stardust");
        // The valley's map still draws its river band, so the station's empty one is a rule and not a dead counter.
        var savePoint=Hoshikawa.World.SavePoints[0].At;Place(g.Player,new(savePoint.X+2,Hoshikawa.World.Height(savePoint.X+2,savePoint.Y)+.1f,savePoint.Y));await Frames(10);
        g.Hud.MapRivers=0;g.Hud.QueueRedraw();await Frames(2);
        Check(g.Region=="Hoshikawa"&&g.Hud.MapRivers>0,$"the valley's minimap draws its river band ({g.Region}, {g.Hud.MapRivers} bands)");
        Check(g.Player.IsOnFloor()&&g.Interaction()==(Hud.StardustIcon,Localization.T(Hoshikawa.World.SavePointName).ToUpperInvariant())&&g.GetNode<OmniLight3D>("Save point light Hoshikawa").GlobalPosition.DistanceTo(new(savePoint.X,g.Player.GlobalPosition.Y,savePoint.Y))<1.5f,
            "Hoshikawa's well is the save point, lit, its name on the prompt");
        g.Player.Health=20;g.Player.SkillCharges=0;g.Player.Stamina=0;await Tap(Key.E);
        Check(g.Mode==GameMode.Rest&&g.Player.Health==g.Player.MaxHealth&&g.Player.SkillCharges==Player.MaxSkillCharges&&!downed.Dead&&downed.GlobalPosition.DistanceTo(downed.Home)<.5f&&g.Patrols.All(e=>e.Dead)
            &&!drone.Dead&&drone.GlobalPosition.DistanceTo(drone.Home)<.5f&&drone.Model.Position.Y==Enemy.Lift&&drone.Model.Rotation.X==0,
            "E at the save point rests Mio and opens its screen; the scout and the drone she shut down are back home, the drone aloft, the patrols stay down");
        still=g.Player.GlobalPosition;Hold("forward");await Frames(10);Release("forward");Check(g.Player.GlobalPosition==still,"play stays frozen under the save point's screen");
        Button[] Pressable(string text)=>g.Hud.FindChildren("*","Button",true,false).OfType<Button>().Where(b=>b.Text==text||b.Name.ToString().StartsWith(text+" ")).ToArray();
        var raise=Pressable("Raise");int levelBefore=growth.Level,cost=growth.NextCost,carried=growth.Stardust;float vitality=g.Player.MaxHealth;
        Check(raise.Length==Stats.All.Length&&carried>=cost&&Focused()==raise[0]&&raise.Select((b,i)=>!b.Disabled&&b.TooltipText==b.AccessibilityName&&b.AccessibilityName==Localization.F("Raise {0}",Localization.T(Stats.All[i].Short))).All(ok=>ok)&&raise.Select(b=>b.AccessibilityName).Distinct().Count()==raise.Length,
            $"a Raise button for each of the {Stats.All.Length} stats, the first focused, each named for its stat as tooltip and accessible name ({string.Join(", ",raise.Select(b=>b.AccessibilityName))}), with {carried} stardust for a level costing {cost}");
        await Tap(Key.Enter);
        Check(growth.Level==levelBefore+1&&growth.Points("hp")==1&&growth.Stardust==carried-cost&&g.Player.MaxHealth==vitality+Stats.Get("hp").PerPoint&&g.Player.Health==g.Player.MaxHealth&&growth.NextCost>cost&&Focused()==Pressable("Raise")[0],
            $"Enter on HP's Raise spends {cost} stardust on {Stats.Get("hp").PerPoint} more vitality, filled at once; the next level costs {growth.NextCost}");
        growth.Stardust=Math.Min(growth.NextCost,Items.Get("cell").Price)-1;g.Hud.RefreshMenu();await Frames(2);
        Check(Pressable("Raise").Concat(Pressable("Buy")).All(b=>b.Disabled)&&g.Hud.GetViewport().GuiGetFocusOwner()==Labelled("Back"),"short of the next level's cost and every price, each Raise and Buy button is disabled and Back takes the focus");
        growth.Stardust=growth.NextCost+Stats.Cost(growth.Level+1);Pressable("Raise")[2].EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Pressable("Raise")[3].EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
        Check(growth.Points("atk")==1&&growth.Points("def")==1&&growth.Stardust==0&&growth.Level==levelBefore+3,"ATK and DEF each take a point");
        var traded=Items.Get("cell");growth.Stardust=traded.Price*(bag.Capacity("cell")-bag.Count("cell"))+5;g.Hud.RefreshMenu();await Frames(2);
        while(!Pressable("Buy")[0].Disabled){Pressable("Buy")[0].EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);}
        Check(bag.Count("cell")==bag.Capacity("cell")&&growth.Stardust==5,$"Buy trades {traded.Price} stardust for each resonance cell, until Mio carries all {bag.Capacity("cell")}");
        await Tap(Key.Escape);Check(g.Mode==GameMode.Playing&&g.ReadSave() is {} kept&&kept.Items["cell"]==bag.Count("cell")&&kept.Points["atk"]==1&&kept.Stardust==5,
            "escape leaves the save point's screen back to play, saving what was raised and bought there");
        // Hoshikawa's well is the first row of SavePoints, and a rest there counts as one: a defeat brings her back beside it, not to the street.
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(downed,false);await Frames(2);
        bool wellFelled=g.Mode==GameMode.Defeated;g.Retry();await Frames(10);
        Check(wellFelled&&g.RestedAt==0&&g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-savePoint.X,g.Player.GlobalPosition.Z-(savePoint.Y+2)).Length()<.5f
            &&g.ToastTitle=="BACK AT THE VILLAGE",$"a defeat after resting at Hoshikawa's well brings her back beside it {g.Player.GlobalPosition}");
        // Komorebi's well is the second Starwell, the same screen.
        var northern=Hoshikawa.World.SavePoints[1].At;Place(g.Player,new(northern.X+2,Hoshikawa.World.Height(northern.X+2,northern.Y)+.1f,northern.Y));await Frames(10);
        Check(Hoshikawa.World.SavePoints.Length==8&&Hoshikawa.World.RegionAt(g.Player.GlobalPosition)=="Komorebi"&&g.Player.IsOnFloor()&&g.Interaction()==(Hud.StardustIcon,Localization.T(Hoshikawa.World.SavePointName).ToUpperInvariant())
            &&g.GetNode<OmniLight3D>("Save point light Komorebi").GlobalPosition.DistanceTo(new(northern.X,g.Player.GlobalPosition.Y,northern.Y))<1.5f,"Komorebi's well is the other Starwell, lit, its name on the prompt");
        g.Player.Health=20;await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.Player.Health==g.Player.MaxHealth,"and E there rests Mio and opens the same screen");
        await Tap(Key.Escape);
        // ATK scales the sword's damage and posture damage; DEF divides a strike's damage.
        var dummy=downed;Place(g.Player,spot);dummy.GlobalPosition=spot+Vector3.Forward*2;dummy.Model.Rotation=Vector3.Zero;g.Player.Model.Rotation=new(0,Mathf.Pi,0);await Frames(12);
        float dummyHp=dummy.Health;await Press("attack",2);for(int i=0;i<30&&dummy.Health==dummyHp;i++)await Frames(1);await Frames(40);
        Check(Math.Abs(dummyHp-dummy.Health-Enemy.SwordDamage*growth.Scale("atk"))<.001f&&Math.Abs(dummy.Posture-Enemy.SwordPosture*growth.Scale("atk"))<.001f&&growth.Scale("atk")>1,
            $"a point of ATK makes the sword bite {growth.Scale("atk"):F1} times as hard");
        g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;g.Player.Stun=0;hp=g.Player.Health;g.Player.ReceiveHit(dummy,false);
        Check(Math.Abs(hp-g.Player.Health-dummy.Strike(false)/growth.Scale("def"))<.001f&&hp-g.Player.Health<dummy.Strike(false),$"a point of DEF takes {dummy.Strike(false)-(hp-g.Player.Health):F1} off a scout's strike");
        // Falling costs Mio nothing she carries: the stardust stays in her purse, through the defeat and the recovery at the village.
        await Frames(50);growth.Stardust=300;g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(dummy,false);
        bool defeated=g.Mode==GameMode.Defeated&&growth.Stardust==300;g.Retry();await Frames(5);
        Check(defeated&&growth.Stardust==300,"falling, and recovering at the village, Mio keeps her 300 stardust");growth.Reset();g.Player.Rest();dummy.Reset();
        Place(g.Player,g.World.RelayPosition+Vector3.Back*2);g.Interact();
        Check(g.QuestStage==3&&g.Speaker=="Zero","relay activation contacts remote Zero");g.Mode=GameMode.Playing;
        Place(g.Player,g.World.Residents[0].Body.GlobalPosition+Vector3.Back*2);await Frames(60);g.Interact();
        Check(g.QuestStage==Quest.Morning,"returning to Renji ends the first day");
        int mother=g.Script.FindIndex(b=>b.Speaker=="Mio"&&b.Text.Contains("mother"));
        Check(g.Script[^1].Speaker==""&&g.Script[g.NightFrom].Text.StartsWith("Night")&&mother>g.NightFrom&&g.Script[mother+1].Speaker=="Zero","the first day closes on the lantern night, where Zero changes the subject from Mio's mother");
        for(int i=0;i<40&&(g.Speaker!="Mio"||Prologue.Unrecorded.Contains($"Homecoming.{g.Beat}"));i++)await Tap(Key.E);
        Check(g.Voice.Playing&&g.Voice.Stream?.ResourcePath==$"res://assets/audio/voice/ja/Mio/Homecoming.{g.Beat}.mp3","the homecoming voices Mio under its own scene key");
        // The second day: Mio wakes in her room, Renji learns platform two's departure signal answers only to the station's own lever, and she does four errands in
        // any order before she takes him his telephone; the third morning she meets the others at the rockfall, which they clear.
        var gardener=g.Actor("KOMA-7").Body;var komaHome=gardener.GlobalPosition;var renji=g.Actor("Renji").Body;var sota=g.Actor("Sota").Body;var sotaHome=sota.GlobalPosition;
        await Tap(Key.Escape);
        Check(g.Mode==GameMode.Dialogue&&!g.Voice.Playing&&g.InRoom&&!g.World.Visible&&g.Script.SequenceEqual(Prologue.DayTwo)&&g.OnCard&&g.Blackout==1&&g.Player.Visual.Clip=="sleep",
            "escape skips the rest of the homecoming and silences it; the second day opens on its card over black, Mio asleep on her futon");
        await Frames(30);Check(g.Blackout==1&&g.Reveal==g.Dialogue.Length&&g.Voice.Stream==null,"the black holds under the card, shown whole and silent");
        await Tap(Key.E);Check(g.Beat==1&&!g.OnCard&&g.Speaker=="Zero"&&g.NightFrom==-1,"one press moves past the card to Zero waking her by day");
        await Frames(20);Check(g.Blackout<1&&g.Player.Visual.Clip=="wake","the black lifts as she sits up");
        g.EndDialogue();var blanket=g.Room!.GetNode<MeshInstance3D>("Blanket");
        Check(g.Mode==GameMode.Playing&&g.Objective=="Head outside"&&(float)blanket.Get("blend_shapes/folded")==1&&g.Room.GetNode<Node3D>("Telephone").Visible,"skipped, the morning leaves her up, her cover folded, to head outside");
        g.LeaveRoom();
        Check(!g.InRoom&&g.Mode==GameMode.Playing&&g.Objective=="Speak to Renji at the workshop"&&g.ObjectivePosition==renji.GlobalPosition&&!g.AtHome,"out of the door she goes to see Renji, and her door does not take her back in yet");
        async Task TalkTo(Node3D who,Vector3? side=null){var talk=who.GlobalPosition+(side??Vector3.Back*2);talk.Y=Hoshikawa.World.Height(talk.X,talk.Z)+.1f;Place(g.Player,talk);await Frames(10);g.Interact();}
        await TalkTo(renji);
        Check(g.QuestStage==Quest.Ready&&g.Script.SequenceEqual(Prologue.HalfDone)&&g.Speaker=="Renji"&&g.Staged,"on the second morning Renji learns the station's signal answers only to its own lever, and sends her to get ready");
        g.EndDialogue();Check(g.Mode==GameMode.Dialogue&&g.Script.SequenceEqual(Prologue.PickTwo)&&g.Speaker=="","leaving Renji, she settles with Zero on the two she will ask");
        g.EndDialogue();Check(g.Objective=="Get ready to set out ({0}/4)"&&g.ErrandsDone==0&&g.ObjectiveText==Localization.F("Get ready to set out ({0}/4)",0),$"getting ready counts four errands on the objective: {g.ObjectiveText}");
        await TalkTo(renji);Check(g.Script.SequenceEqual(Prologue.RenjiReady),"meanwhile Renji repeats what she needs");g.EndDialogue();
        await TalkTo(sota);
        Check(g.Script.SequenceEqual(Prologue.SotaJoins)&&g.Heard.Contains("Sota")&&g.ErrandsDone==1,"Sota joins her, which takes the place of his first meeting");g.EndDialogue();
        await TalkTo(sota);Check(g.Script.SequenceEqual(Prologue.Usual("Sota")),"then he says his usual line");g.EndDialogue();
        var yui2=g.Actor("Yui").Body;Check(g.ObjectivePosition.DistanceTo(g.Player.GlobalPosition)<=new[]{yui2.GlobalPosition,gardener.GlobalPosition}.Min(p=>p.DistanceTo(g.Player.GlobalPosition))+.01f,"the objective marks the nearest errand left");
        g.Player.Inventory.Take("remedy");g.Player.Inventory.Take("remedy");await TalkTo(yui2);
        Check(g.Script.SequenceEqual(Prologue.Crossbow)&&g.Player.Inventory.Count("remedy")==g.Player.Inventory.Capacity("remedy")&&g.ErrandsDone==2,"at the clinic Mio mends Yui's crossbow, and Chiaki sends her off with remedies");g.EndDialogue();
        await TalkTo(g.Actor("Chiaki").Body);Check(g.Script.SequenceEqual(Prologue.Usual("Chiaki"))||g.Script.SequenceEqual(Prologue.FirstMeeting["Chiaki"]),"Chiaki, the crossbow done, speaks as usual");g.EndDialogue();
        await TalkTo(gardener);
        Check(g.Script.SequenceEqual(Prologue.KomaAsks)&&g.Script.Any(b=>b.Speaker=="Tetsuzo")&&g.Hud.Portrait("Tetsuzo")==null&&g.ErrandsDone==3,"KOMA-7 agrees at once and tells its keeper, whose voice comes from inside the house");
        for(int i=0;i<40&&g.Speaker!="Tetsuzo";i++)await Tap(Key.E);
        Check(g.Speaker=="Tetsuzo"&&g.Voice.Stream==null&&g.SpeakerRole=="","Grandpa Tetsu speaks silently, unseen");g.EndDialogue();
        await TalkTo(g.Actor("Chiyo").Body);Check(g.Script.SequenceEqual(Prologue.ChiyoLamp)&&g.ErrandsDone==3,"Chiyo promises a lantern at the east gate, which is not one of the errands");g.EndDialogue();
        Check(g.ObjectivePosition.DistanceTo(new(Hoshikawa.World.MioDoor.X,g.ObjectivePosition.Y,Hoshikawa.World.MioDoor.Z))<.01f,"the last errand left is at home");
        var doorstep=new Vector3(Hoshikawa.World.MioDoor.X,Hoshikawa.World.Height(Hoshikawa.World.MioDoor.X,Hoshikawa.World.MioDoor.Z)+.1f,Hoshikawa.World.MioDoor.Z);Place(g.Player,doorstep);await Frames(10);
        Check(g.AtHome&&g.Interaction()==("",Localization.T("DOOR")),"from the second day her own door takes her home");
        g.Interact();Check(g.InRoom&&g.Mode==GameMode.Playing&&g.Objective=="Mend Renji's telephone"&&g.Player.Facing.X<-.9f&&g.Player.GlobalPosition.DistanceTo(g.Room!.GlobalPosition+Hoshikawa.World.RoomDoor)<1,"in at her door, facing into her room, she is to mend the telephone");
        Indoors(Hoshikawa.World.Telephone+Vector3.Left*.6f);await Frames(5);
        Check(g.Interaction()==("repair",Localization.T("TELEPHONE"))&&g.ObjectivePosition==g.Room!.GlobalPosition+Hoshikawa.World.Telephone,"Renji's telephone on the floor is the objective, to repair");
        g.Interact();Check(g.Script.SequenceEqual(Prologue.PhoneFixed)&&g.QuestStage==Quest.Handover&&g.ToastTitle=="READY TO SET OUT","mending it is the fourth errand: Mio is ready to set out");
        g.EndDialogue();Check(!g.Room!.GetNode<Node3D>("Telephone").Visible&&g.Objective=="Head outside"&&g.Interaction().Label=="","she takes the mended telephone with her");
        g.LeaveRoom();Check(g.Objective=="Bring Renji his telephone"&&g.ObjectivePosition==renji.GlobalPosition,"and brings it to Renji");
        await TalkTo(renji);
        Check(g.QuestStage==Quest.Home&&g.Script.SequenceEqual(Prologue.Evening)&&g.Script[g.NightFrom].Speaker==""&&g.NightFrom==g.Script.Count-1,"at evening Renji sets the meeting at the rockfall, and night falls on the last line");
        g.EndDialogue();
        Check(renji.GlobalPosition.DistanceTo(Game.AtRockfall["Renji"].At with {Y=renji.GlobalPosition.Y})<.01f&&gardener.GlobalPosition.DistanceTo(Game.AtRockfall["KOMA-7"].At with {Y=gardener.GlobalPosition.Y})<.01f
            &&g.Actor("Renji").Visual.Clip=="idle"&&g.Blackout>0&&g.Objective=="Go home and rest","Renji and KOMA-7 go up to the rockfall in the dark, and Mio is to go home");
        Place(g.Player,doorstep);await Frames(10);g.Interact();
        Check(g.InRoom&&g.QuestStage==Quest.Rockfall&&g.Script.SequenceEqual(Prologue.NightTwo)&&g.NightFrom==0&&g.Speaker=="Zero","home, she talks with Zero into the second night");
        g.EndDialogue();
        Check(g.InRoom&&g.Script.SequenceEqual(Prologue.DayThree)&&g.OnCard&&g.Player.Visual.Clip=="sleep"&&!g.Room!.GetNode<Node3D>("Telephone").Visible
            &&sota.GlobalPosition.DistanceTo(Game.AtRockfall["Sota"].At with {Y=sota.GlobalPosition.Y})<.01f,"she sleeps to the third day's card, while Sota and Yui set out for the rockfall");
        g.EndDialogue();g.LeaveRoom();
        Check(g.Objective=="Meet the others at the rockfall"&&g.World.Rockfall.Count==32&&g.World.Rockfall.All(n=>n.Visible&&(n is not StaticBody3D b||b.CollisionLayer==1))&&g.World.RockfallSign.Count==2&&g.World.RockfallSign.All(l=>l.Text==World.ClosedSign),"the barrier and the rockfall still close the station road, and its sign says so");
        foreach(var who in new[]{"Renji","KOMA-7","Sota","Yui"})
        {
            var talk=g.Actor(who).Body.GlobalPosition+Vector3.Left*1.6f;talk.Y=Hoshikawa.World.Height(talk.X,talk.Z)+.1f;Place(g.Player,talk);await Frames(10);
            Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-talk.X,g.Player.GlobalPosition.Z-talk.Z).Length()<.2f&&g.Interaction().Label==Localization.T(who).ToUpperInvariant(),"at the rockfall, there is room to talk to "+who);
        }
        g.Interact();Check(g.QuestStage==Quest.Beyond&&g.Script.SequenceEqual(Prologue.Rockfall)&&g.Staged,"they open the road");
        while(g.Beat<Prologue.Cleared&&g.Mode==GameMode.Dialogue)await Tap(Key.E);
        Check(g.Blackout>.5f&&g.World.Rockfall.All(n=>!n.Visible&&(n is not StaticBody3D b||b.CollisionLayer==0))&&g.World.RockfallSign.All(l=>l.Text==World.StationSign),"as the narration says, the barrier and the boulders are cleared under a moment's black, and the sign only points the way");
        g.EndDialogue();
        Check(gardener.GlobalPosition.DistanceTo(komaHome)<.01f&&g.Objective=="Take the station road east"&&g.ObjectivePosition==g.World.MazeEnd,"KOMA-7 goes back to its tomatoes, and the station road is open, on to Tunnel Mountain's Station tunnel");
        var through=new Vector3(41,Hoshikawa.World.Height(41,-160)+.1f,-160);Place(g.Player,through);await Frames(10);
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-41,g.Player.GlobalPosition.Z+160).Length()<.2f,"Mio can stand where the barrier stood");
        // Tunnel Mountain, the relay road's extension. Its robots stand still here: the walk is of the ground, its parts and its traps.
        foreach(var e in mazeRobots)e.SetPhysicsProcess(false);
        Vector3 On(Vector2 p)=>new(p.X,Hoshikawa.World.Height(p.X,p.Y)+.1f,p.Y);
        async Task Walk(params (float X,float Z)[] points){foreach(var (x,z) in points)await WalkTo(new(x,z));}
        await Walk((48,-160),(60,-160),(74,-160));
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>8.8f&&g.Region==Hoshikawa.World.MazeName&&g.ToastTitle=="TUNNEL MOUNTAIN"&&g.Music.Current=="relay",$"the road runs on over its bridge above the Wash into Tunnel Mountain, under the relay road's music {g.Player.GlobalPosition}");
        await Walk((86,-159.5f),(92,-158.5f));var courtWell=Hoshikawa.World.SavePoints[2].At;Place(g.Player,On(courtWell+new Vector2(2,0)));await Frames(10);
        Check(g.Interaction().Icon==Hud.StardustIcon&&g.GetNode<OmniLight3D>("Save point light Court").GlobalPosition.DistanceTo(new(courtWell.X,g.Player.GlobalPosition.Y,courtWell.Y))<1.5f,"the Court's well is Tunnel Mountain's first Starwell, lit");
        await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.RestedAt==2&&g.ReadSave()?.RestedAt==2,"Mio rests at it, which saves the journey");await Tap(Key.Escape);
        // The Bell ledge over the shrine terrace is out of reach from it until its stair is let down from the ledge.
        var bellStair=g.World.Parts.Single(p=>p.Name=="Bell stair");bool Down(World.Part part)=>part.Body.Quaternion.AngleTo(new Quaternion(Vector3.Up,part.Yaw)*new Quaternion(part.Kind is "gate" or "rail"?Vector3.Up:Vector3.Right,part.Open))<.01f;
        bool Shut(World.Part part)=>part.Body.Quaternion.AngleTo(new Quaternion(Vector3.Up,part.Yaw)*new Quaternion(part.Kind is "gate" or "rail"?Vector3.Up:Vector3.Right,part.Closed))<.01f;
        var bellFoot=new Vector2(bellStair.To.X,bellStair.To.Z);var bellBrow=new Vector2(bellStair.Body.Position.X,bellStair.Body.Position.Z);var bellLedge=bellBrow+(bellBrow-bellFoot).Normalized()*1.5f;
        await Walk((96,-152),(98,-144.5f),(96,-138),(96,-131),(bellFoot.X-.6f,bellFoot.Y+.6f));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-14)<.4f&&!await Head(bellLedge,true,200)&&g.Player.GlobalPosition.Y<16&&g.Interaction().Icon!="ladder",$"up the stone steps to the shrine terrace, where the drawn-up Bell stair leaves the ledge out of reach {g.Player.GlobalPosition}");
        // Leg 1: down the abutment stair into the Wash, round by the Pit, the Narrows and the canyon, up its ramp and the Catwalk to the pass road,
        // keeping to the Catwalk's inner side where the canyon has eaten its brink.
        Place(g.Player,On(new(88,-158.5f)));await Frames(5);
        await Walk((85.4f,-155),(85,-151),(80.5f,-147.5f),(76.5f,-146.5f),(75,-140),(77,-134),(78,-128),(81.5f,-119.5f),(84,-113),(88,-108.5f),(92,-104.5f),(98,-100.5f),(106,-98),(116,-96.5f),(130,-97),(142,-100),(147,-102),
            (150,-105),(152.5f,-108),(154,-110.5f),(148,-111),(144.5f,-109.2f),(142,-107.8f),(140,-106.5f),(137,-105.3f),(130,-103.4f),(122,-103.2f),(120.5f,-109),(120,-114.5f),(122,-117.7f),(128,-118.2f));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-18)<.6f&&!g.Sprung.Contains("Hairpin rocks"),$"leg 1 climbs from the Wash by the canyon's ramp and the Catwalk to the pass road {g.Player.GlobalPosition}");
        // Rocks parked on the Hairpin's corner roll down the pass road at her when she comes near its foot, and strike like a patrol.
        var hairpin=g.World.Parts.Single(p=>p.Name=="Hairpin rocks");g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;
        await WalkTo(new(hairpin.To.X,hairpin.To.Z),false);for(int i=0;i<240&&hairpin.Body.Visible;i++)await Frames(1);
        Check(g.Sprung.Contains(hairpin.Name)&&!hairpin.Body.Visible&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f,$"the Hairpin's rocks roll down the pass road onto her and break, striking like a patrol ({hp-g.Player.Health:F0})");
        await Walk((140,-118),(145,-117.5f),(151,-122),(149,-128),(140,-131.5f),(130,-133.5f),(123,-138.5f),(121,-144),(116,-143),(110,-140),(bellLedge.X,bellLedge.Y));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-20)<.6f,$"round the Hairpin and over the saddle to the Bell ledge {g.Player.GlobalPosition}");
        Place(g.Player,On(new(bellStair.From.X,bellStair.From.Z)));await Frames(10);
        Check(g.Interaction()==("ladder",Localization.T("STAIR")),"the Bell stair is let down from the ledge");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(bellStair.Name)&&Down(bellStair),"letting the Bell stair down opens the shortcut");
        await WalkTo(bellBrow,false);await WalkTo(bellFoot+(bellFoot-bellBrow).Normalized()*1.5f,false);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-14)<.4f,$"the Bell stair walks down to the shrine terrace {g.Player.GlobalPosition}");
        await WalkTo(bellBrow);await WalkTo(bellLedge);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-20)<.6f,$"and back up to the ledge, a few steps from the Court's Starwell {g.Player.GlobalPosition}");
        // A dormant scout lies still where it fell: from its back she shuts it down before it wakes; in front of it, it gets up.
        var dormant=mazeRobots.Single(e=>e.Sleeps==-135);dormant.SetPhysicsProcess(true);Place(g.Player,dormant.GlobalPosition-dormant.Forward*1.6f);g.Player.Model.Rotation=new(0,Mathf.Atan2(dormant.Forward.X,dormant.Forward.Z),0);await Frames(20);
        Check(dormant.Asleep&&g.Player.CanShutDown(dormant)&&g.Locked==null,"a dormant scout in the Pit stays down while Mio comes at its back");
        await Press("attack",2);await Frames(20);Check(dormant.Dead,"and her attack from behind shuts it down before it wakes");
        dormant.Reset();Place(g.Player,dormant.GlobalPosition+dormant.Forward*3);await Frames(10);
        Check(!dormant.Dead&&!dormant.Asleep&&dormant.State=="STAGGER"&&Hips(dormant,false)<Hips(dormant,true),"in front of it, it wakes and gets up");
        await Frames(30);Check(dormant.State=="RECOVER"&&Hips(dormant,false)>.8f*Hips(dormant,true),$"standing in half a second, its guard up before it comes on ({Hips(dormant,false)/Hips(dormant,true):F2})");dormant.Reset();dormant.SetPhysicsProcess(false);
        // The Cut gate is barred on the Halt's side: from the Crossing it will not open, and it closes the Cut.
        var cutGate=g.World.Parts.Single(p=>p.Name=="Cut gate");var gateWest=new Vector2(cutGate.To.X,cutGate.To.Z);var gateEast=new Vector2(cutGate.From.X,cutGate.From.Z);
        Place(g.Player,On(gateWest-(gateEast-gateWest).Normalized()*3));await Frames(10);
        Check(!await Head(gateEast,true,200)&&g.Player.GlobalPosition.X<Hoshikawa.World.CutGate.X,$"the closed Cut gate stops her at the Crossing's end of the Cut {g.Player.GlobalPosition}");
        Place(g.Player,On(gateWest));await Frames(10);g.Interact();
        Check(g.Interaction()==("ladder",Localization.T("GATE"))&&!g.Opened.Contains(cutGate.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE","from that side the gate will not open");
        // Leg 2, the long way round to the Halt: from the canyon over the weir into the Mill ravine, past the sawmill, the kilns and the fields,
        // down the field path into the gorge, up the back stair to the Row, over the hanging bridge to Bench 1, down the terrace stair and over
        // the trestle. Each bridge is crossed on a stringer beside its rotten plank; the logs and barrels roll at her, but she is spared them,
        // and the maze's robots are set aside: the walk is of the ground and the built colliders on it.
        var hangingPlank=g.World.Parts.Single(p=>p.Name=="Hanging bridge rotten plank");var rotten=g.World.Parts.Single(p=>p.Name=="Trestle rotten plank");
        var layers=mazeRobots.ToDictionary(e=>e,e=>e.CollisionLayer);foreach(var e in mazeRobots)e.CollisionLayer=0;g.Player.Invulnerable=1e9f;
        Place(g.Player,On(new(145,-101)));await Frames(10);
        await Walk((157,-100),(169,-98),(181,-99),(186,-97),(188,-93),(190,-87),(198,-75),(210,-65),(216,-60),(228,-59),(240,-47),(249,-39),(253,-37),(265,-31));
        // The kilns' pouch, on its barrel by the kiln path: the prologue's second, one of the four that raise her remedies to seven.
        var kilnPouch=g.World.GetNode<Node3D>("Kiln pouch");
        await WalkTo(new(268,-28.4f));await Frames(5);
        Check(g.Player.IsOnFloor()&&g.Interaction()==("remedy",Localization.T("Remedy pouch").ToUpperInvariant()),$"the kilns' pouch waits on its barrel by the kiln path {g.Player.GlobalPosition}");
        await Tap(Key.E);await Frames(2);
        Check(!kilnPouch.Visible&&bag.Count("pouch")==2,$"taking it is the prologue's second pouch (pouches {bag.Count("pouch")})");
        await Walk((277,-30),(289,-34),(294,-36),
            (304,-46),(309,-53),(308,-64),(304,-67),(292,-73),(286,-77),(285,-78),(274,-89),(269,-94),(266,-98),(260,-104),(248,-101),(236,-99),(230,-99),(230,-104),(235,-109),(235,-112),(242,-117),(242,-125),(248,-130),(258,-131.5f),(264,-133));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-20)<.6f&&g.Sprung.Contains("Ravine logs")&&g.Sprung.Contains("Back stair barrels"),$"leg 2 climbs by the Mill ravine, the fields and the gorge up the back stair to the Row's bridgehead, past the ravine's logs and the stair's barrels {g.Player.GlobalPosition}");
        await Walk((266,-133),(270.5f,-132.2f),(275.5f,-132.2f),(282,-133),(286,-133));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-18)<.6f&&g.Sprung.Contains(hangingPlank.Name),$"over the hanging bridge on a stringer, its rotten plank giving way beside her, to Bench 1 {g.Player.GlobalPosition}");
        await Walk((289,-138),(288,-150),(288,-158),(283,-170),(280.5f,-171),(275,-169.8f),(269,-169.6f),(264,-170.4f),(252,-170));
        var haltWell=Hoshikawa.World.SavePoints[3].At;await WalkTo(haltWell+new Vector2(2,0));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-14.5f)<.6f,$"down the terrace stair and over the trestle beside its rotten plank to the Halt, where the maze runs on {g.Player.GlobalPosition}");
        foreach(var e in mazeRobots)e.CollisionLayer=layers[e];g.Player.Invulnerable=0;
        // The Halt's well is the second Starwell. Resting there re-arms the traps, and a defeat brings her back to it.
        await Tap(Key.E);await Tap(Key.Escape);
        Check(g.RestedAt==3&&!g.Sprung.Any()&&rotten.Body.Visible&&hangingPlank.Body.Visible&&((StaticBody3D)hangingPlank.Body).CollisionLayer==1&&hairpin.Body.Visible&&hairpin.Body.Position.DistanceTo(hairpin.From)<.01f,"resting at the Halt re-arms the planks, the logs, the barrels and the rocks");
        // The trestle's rotten plank, stepped on in its middle, gives way under her into the gorge's head.
        Place(g.Player,rotten.From+Vector3.Up*.1f);await Frames(5);
        // A pause the moment it creaks holds it: it gives way only while she plays.
        g.SetPaused(true);await Frames(60);
        Check(g.Sprung.Contains(rotten.Name)&&((StaticBody3D)rotten.Body).CollisionLayer==1&&rotten.Body.Transform.Origin.DistanceTo(rotten.Rest.Origin)<.01f,"a pause holds the creaking plank where it is");
        g.SetPaused(false);await Frames(90);
        var fell=g.Player.GlobalPosition;Check(g.Sprung.Contains(rotten.Name)&&fell.Y<rotten.From.Y-3&&Math.Abs(fell.Y-Hoshikawa.World.Height(fell.X,fell.Z))<.2f&&((StaticBody3D)rotten.Body).CollisionLayer==0,$"the trestle's rotten plank gives way under her, down past its beams to the gorge's floor {fell}");
        // The hanging bridge's boards sag 35 cm midway, and she walks on them, not on the line between its ends.
        var hanging=g.World.GetNode<Node3D>("Hanging bridge");var span=Hoshikawa.World.Decks.Single(d=>d.Name=="Hanging bridge");
        float spanLength=new Vector3(span.B.X-span.A.X,Hoshikawa.World.Height(span.B.X,span.B.Y)-Hoshikawa.World.Height(span.A.X,span.A.Y),span.B.Y-span.A.Y).Length();
        Place(g.Player,hanging.ToGlobal(new(0,.3f,2.5f)));await Frames(20);var onBoards=hanging.ToLocal(g.Player.GlobalPosition);
        Check(g.Player.IsOnFloor()&&Math.Abs(onBoards.Y+.35f*(1-4*onBoards.Z*onBoards.Z/(spanLength*spanLength)))<.06f,$"on the hanging bridge she stands on its sagging boards, {-onBoards.Y:F2} m under the line between its ends");
        Place(g.Player,On(gateEast));await Frames(10);g.Interact();await Frames(130);
        Check(g.Opened.Contains(cutGate.Name)&&Down(cutGate)&&await Head(gateWest-(gateEast-gateWest).Normalized()*3,true,240),"unbarred from the Halt's side, the gate opens the Cut through to the Crossing");
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);
        bool felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&g.Player.GlobalPosition.DistanceTo(On(haltWell+new Vector2(0,2)))<.5f&&g.ToastTitle=="BACK AT THE STARWELL"&&g.Opened.Contains(cutGate.Name)&&g.Opened.Contains(bellStair.Name),"a defeat brings Mio back to the Starwell she last rested at, the Bell stair and the gate still open");
        // Leg 3, the heights: back over the trestle, up the terrace stair and the three benches, through the Drying yard, whose gates drop
        // behind her on its robots and lift for good once they are shut down, along the east face to the Station overlook, up the Shelf past
        // its cable drum to the Mast, and down the Ridge path to the Signalman's ledge over the Halt, where she lets the Halt stair down.
        foreach(var e in mazeRobots)e.CollisionLayer=0;g.Player.Invulnerable=1e9f;
        static bool Raised(World.Part gate)=>gate.Body.Position.DistanceTo(gate.Rest.Origin+Vector3.Up*gate.Open)<.01f&&((AnimatableBody3D)gate.Body).CollisionLayer==0;
        static bool Lowered(World.Part gate)=>gate.Body.Position.DistanceTo(gate.Rest.Origin)<.01f&&((AnimatableBody3D)gate.Body).CollisionLayer==1;
        var drying=g.World.Parts.Where(p=>p.Yard=="Drying yard").ToArray();var dryers=mazeRobots.Where(e=>Hoshikawa.World.InYard("Drying yard",e.Home)).ToArray();
        await Walk((252,-170),(264,-170.4f),(269,-169.6f),(275,-169.8f),(280.5f,-171),(283,-170),(285,-167.5f),(287,-160),(288,-152),(289.5f,-135),(289.5f,-118),(288,-100),(289.5f,-92.5f),(295.5f,-93),(297,-100),(298.5f,-118));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-22)<.6f&&drying.Length==2&&drying.All(Raised),$"leg 3 climbs back over the trestle and up the terraces to the Drying yard, its gates raised over the bench {g.Player.GlobalPosition}");
        // Its patrol sees her at the gate but keeps to its yard, so it can never be left outside when the gates drop; once she is in, it comes.
        var guard=dryers.Single(e=>e.Kind==Enemy.Patrol);guard.SetPhysicsProcess(true);await Frames(60);
        Check(guard.State=="PATROL"&&Hoshikawa.World.InYard("Drying yard",guard.GlobalPosition,2),$"the Drying yard's patrol, in sight of her at its gate, keeps to its yard {guard.GlobalPosition}");
        await WalkTo(new(298.5f,-123));await Frames(30);
        Check(guard.State!="PATROL",$"once she is in the yard its patrol comes for her ({guard.State})");guard.SetPhysicsProcess(false);
        Check(drying.All(Lowered)&&dryers.Length==3&&dryers.Count(e=>e.Asleep)==2&&!await Head(new(298.5f,-116),true,120)&&drying.All(Lowered),"stepping into the Drying yard drops its gates behind her, shutting her in with a patrol and two dormant scouts");
        foreach(var e in dryers)e.Execute();await Frames(110);
        Check(g.Cleared.Contains("Drying yard")&&drying.All(Raised),"once they are shut down its gates lift");
        await Walk((298.5f,-116),(298.5f,-126));await Frames(30);Check(drying.All(Raised),"and they never drop again");
        var drum=g.World.Parts.Single(p=>p.Name=="Shelf drum");
        await Walk((298.5f,-135),(297,-150),(298.5f,-157.5f),(304.5f,-158),(306,-150),(307.5f,-135),(307.5f,-118),(308,-112),(317,-113.5f),(325,-117),(331.5f,-121.5f),(333,-125));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-27.5f)<.6f&&!g.Sprung.Contains(drum.Name),$"from the top bench the overlook road runs along the east face to the Station overlook {g.Player.GlobalPosition}");
        // The Shelf's lower way is the one way down to the East yard and its pouch: a deliberate detour off the leg. The overlook deck is
        // entered at its open west side, and its south edge drops onto the shelf over a 0.6 m lip she walks off, so the way back is a hop.
        var eastPouch=g.World.GetNode<Node3D>("East yard pouch");
        await Walk((332.6f,-122.6f),(334.6f,-121.8f),(336,-119.6f),(336.2f,-117.8f),(337.5f,-113),(341,-110.5f),(343.5f,-115.5f),(343,-125),(342.5f,-137),(343,-150),(344.5f,-160),(346,-165),(347,-171));
        await WalkTo(new(eastPouch.GlobalPosition.X-1.3f,eastPouch.GlobalPosition.Z+1.3f));await Frames(5);
        Check(g.Player.IsOnFloor()&&g.Region==Hoshikawa.World.MazeName&&g.Interaction()==("remedy",Localization.T("Remedy pouch").ToUpperInvariant()),
            $"down the Shelf's lower way, the East yard's pouch waits on its barrel {g.Player.GlobalPosition}");
        await Tap(Key.E);await Frames(2);
        Check(!eastPouch.Visible&&bag.Count("pouch")==3,$"taking it is the prologue's third pouch (pouches {bag.Count("pouch")})");
        await WalkTo(new(347,-171));await Walk((346,-165),(344.5f,-160),(343,-150),(342.5f,-137),(343,-125),(343.5f,-115.5f),(341,-110.5f),(337.5f,-113),(336.2f,-118.5f));
        // The return is the deck's south lip, half a metre over the Shelf: the rim rock closes the walk-only way round (measured: she
        // stalls at (334.2, 27.16, -118.3) trying it), so she presses up to the lip, takes a pace back and jumps — every step on her own
        // feet. A body thrown across that lift first proves the jump is what carries her: with it there she stays below the deck.
        async Task JumpTheLip()
        {
            Hold("forward");await Frames(30);Release("forward");await Frames(4);   // up against the lip
            Hold("back");await Frames(6);Release("back");await Frames(4);          // a pace back from it
            g.CameraYaw=0;Hold("forward");await Press("jump",2);await Frames(40);Release("forward");await Frames(4);
        }
        var lifted=new StaticBody3D{Name="TEST lip obstruction",CollisionLayer=1,CollisionMask=0,Position=new(336.2f,27.55f,-118.35f)};
        lifted.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(2,2.1f,.3f)}});g.World.AddChild(lifted);await Frames(2);
        await JumpTheLip();
        Check(!(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y>27.2f),$"a body across the lip stops the way back onto the deck ({g.Player.GlobalPosition})");
        lifted.QueueFree();await Frames(3);
        bool regained=false;
        for(int attempt=0;attempt<3&&!regained;attempt++)
        {
            await JumpTheLip();
            var p=g.Player.GlobalPosition;
            regained=g.Player.IsOnFloor()&&p.Y>27.4f&&Math.Abs(p.Y-27.5f)<.5f&&p.X is >333.6f and <339.6f&&p.Z is >-124.6f and <-118.6f;
        }
        Check(regained,$"up to the lip and a genuine jump regains the Station overlook deck {g.Player.GlobalPosition}");
        await WalkTo(new(334.6f,-121.8f));await WalkTo(new(332.6f,-122.6f));
        await Walk((333.5f,-129.5f),(331.5f,-134.5f),(329.5f,-142.5f),(327,-151.5f),(324.5f,-159),(320,-163));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-34)<.6f&&g.Sprung.Contains(drum.Name),$"up the Shelf, its cable drum rolling down at her, to the Mast at the top of the map {g.Player.GlobalPosition}");
        var haltStair=g.World.Parts.Single(p=>p.Name=="Halt stair");var haltFoot=new Vector2(haltStair.To.X,haltStair.To.Z);var haltBrow=new Vector2(haltStair.Body.Position.X,haltStair.Body.Position.Z);
        await Walk((315,-170),(310,-180),(302,-190),(293,-196),(284,-199),(275,-200),(266,-197),(258,-190),(252,-183.5f),(haltStair.From.X,haltStair.From.Z));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-21.5f)<.6f&&g.Interaction()==("ladder",Localization.T("STAIR")),$"down the Ridge path and along the Signalman's ledge to the Halt stair's head, over the Halt {g.Player.GlobalPosition}");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(haltStair.Name)&&Down(haltStair),"letting the Halt stair down opens the third shortcut");
        await WalkTo(haltBrow,false);await WalkTo(haltFoot+(haltFoot-haltBrow).Normalized()*1.5f,false);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-14.5f)<.6f&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(haltWell)<7,$"the Halt stair walks down onto the Halt, a few steps from its Starwell {g.Player.GlobalPosition}");
        // Leg 4, the north wood: up the Halt stair, through the Wood gate and up the Rim way past its logs to the Ropeway head, round the wood
        // by the Rim way north and down the Wood road. The charcoal pits off it shut her in too, and a defeat there lifts their gate.
        await WalkTo(haltBrow);await Walk((246,-183),(252,-183.5f),(258,-190),(266,-197),(275,-200),(284,-199),(286,-212),(292,-224),(304,-234),(314,-246),(320,-254),(324,-258));
        var rimLogs=g.World.Parts.Single(p=>p.Name=="Rim way logs");
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-30.5f)<.6f&&g.Sprung.Contains(rimLogs.Name),$"leg 4 climbs the Halt stair and the Rim way, its logs rolling down at her, to the Ropeway head {g.Player.GlobalPosition}");
        await Walk((318,-263),(312,-270),(298,-280),(278,-288),(258,-290),(240,-286),(224,-278),(212,-268),(202,-256),(196,-242));
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-28)<.6f,$"round the north wood by the Rim way north to the Wood road {g.Player.GlobalPosition}");
        var pits=g.World.Parts.Single(p=>p.Yard=="Charcoal pits");
        await Walk((206,-238),(212,-233.5f),(217,-229.5f));await Frames(30);
        Check(Lowered(pits)&&!await Head(new(206,-238),true,120),"stepping into the charcoal pits drops their gate behind her");
        g.CameraPitch=-.45f;g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(1);
        Check(felled&&Raised(pits)&&!g.Cleared.Contains("Charcoal pits")&&g.RestedAt==3&&g.Opened.Contains(haltStair.Name),"a defeat in the pits lifts their gate, and the Halt stair stays down");
        Check(g.ToastTitle=="BACK AT THE STARWELL"&&g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo(g.Player.GlobalPosition+Vector3.Up*1.35f)<12f
            &&Math.Abs(g.CameraPitch+.45f)<.001f&&g.CameraYaw==0&&g.ArrivalLift==0&&g.RevealShare==0,
            $"Retry at the Halt's checkpoint follows her from its first frame and keeps both the player's aim and BACK AT THE STARWELL ({g.ToastTitle})");
        await Frames(4);foreach(var e in mazeRobots)e.CollisionLayer=0;g.Player.Invulnerable=1e9f;
        // Down the Wood road and along the Long ledge, high over the Crossing, to the Signal yard on the cliff over the Court, where she lets
        // the Great stair down; the Station tunnel's mouth at the yard's east end is the door to the station.
        Place(g.Player,On(new(196,-242)));await Frames(10);
        await Walk((192,-228),(188,-214),(184,-202),(180,-194),(164,-193.5f),(146,-194),(128,-193.5f),(122,-193.5f),(115,-192),(110,-188),(107.5f,-184.5f),(104,-178));
        var great=g.World.Parts.Single(p=>p.Name=="Great stair");var greatFoot=new Vector2(great.To.X,great.To.Z);var greatBrow=new Vector2(great.Body.Position.X,great.Body.Position.Z);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-16.5f)<.6f,$"down the Wood road and along the Long ledge into the Signal yard {g.Player.GlobalPosition}");
        await WalkTo(new(great.From.X,great.From.Z));Check(g.Interaction()==("ladder",Localization.T("STAIR")),"the Great stair waits drawn up at the yard's edge over the Court");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(great.Name)&&Down(great),"letting the Great stair down opens the last shortcut");
        await WalkTo(greatBrow,false);await WalkTo(greatFoot+(greatFoot-greatBrow).Normalized()*1.5f,false);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-10)<.5f&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(courtWell)<9,$"the Great stair walks down into the Court, beside the first Starwell {g.Player.GlobalPosition}");
        // The Court is the station's nearest Starwell, and the checkpoint until Mio rests at the Forecourt's: rest here again so the station's
        // defeat can be read against it. (The rest regroups the maze's robots, so they are set aside again for the walks that follow.)
        Place(g.Player,On(courtWell+new Vector2(2,0)));await Frames(10);
        Check(g.Interaction().Icon==Hud.StardustIcon,"the Court's Starwell prompts under the Great stair");
        await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.RestedAt==2,"Mio rests at the Court's Starwell once more: the station's checkpoint");
        await Tap(Key.Escape);foreach(var e in mazeRobots)e.CollisionLayer=0;g.Player.Invulnerable=1e9f;
        // Back up it in steps along the plate's own line: the Great stair is a 1.5 m walk plate hung over the Court's flat floor, its foot
        // flush with it and no riser to catch a walker, so a straight line aimed at the ledge from off its centre crosses the floor under the
        // plate and dead-ends at the ledge (measured: every direct climb from the foot's centre band succeeds, starts 1.4 m off walk under it).
        await WalkTo(greatFoot+(greatFoot-greatBrow).Normalized()*1.5f);
        await WalkTo(greatFoot.Lerp(greatBrow,.2f));await WalkTo(greatFoot.Lerp(greatBrow,.55f));await WalkTo(greatFoot.Lerp(greatBrow,.85f));
        await WalkTo(greatBrow+(greatBrow-greatFoot).Normalized()*2.5f);await Walk((104,-176),(120,-176),(133,-176));
        // The station's two portals: through the blackout door to the hillside above Hoshikawa Station and back, with no premature end.
        var mountainSideDoor=Hoshikawa.World.Doors.Single(d=>d.Kind==Hoshikawa.World.DoorKind.Portal&&d.At.X<200);var stationSideDoor=Hoshikawa.World.Doors.Single(d=>d.Kind==Hoshikawa.World.DoorKind.Portal&&d.At.X>200);
        var parcelsKey=g.World.Pickups.Single(p=>p.Item=="parcels_key").Node;
        // Each row's landing is the other side's: through the mountain row she arrives on the station's hillside, and back through the
        // station row she arrives at the Signal yard's mouth.
        var stationLanding=Hoshikawa.World.DoorLanding(mountainSideDoor);var mountainLanding=Hoshikawa.World.DoorLanding(stationSideDoor);
        // The rockfall is not the only guard: before Beyond the mouth neither prompts nor opens.
        var stageBefore=g.QuestStage;g.QuestStage=Quest.Rockfall;await Frames(2);
        Check(g.Player.GlobalPosition.DistanceTo(Hoshikawa.World.DoorPoint(mountainSideDoor))<2.2f&&g.Interaction().Label=="",
            "before the rockfall is cleared the Station tunnel's mouth offers nothing");
        var beforeMouth=g.Player.GlobalPosition;await Tap(Key.E);await Frames(3);
        Check(g.Player.GlobalPosition.DistanceTo(beforeMouth)<.5f&&g.Region==Hoshikawa.World.MazeName&&g.Mode==GameMode.Playing,
            $"and the mapped E there does not take her through before Beyond {g.Player.GlobalPosition}");
        g.QuestStage=stageBefore;await Frames(2);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-16.5f)<.6f&&g.Region==Hoshikawa.World.MazeName&&g.Interaction()==("",Localization.T("STATION TUNNEL").ToUpperInvariant()),
            $"once Beyond, the Station tunnel's mouth leads through {g.Player.GlobalPosition}");
        // The player's aim before the door must survive the arrival reveal; the reveal itself is a separate lift/pitch that the
        // existing blackout fade hands back to the normal follow camera.
        g.CameraPitch=-.45f;
        Check(g.Mode==GameMode.Playing&&g.Player.Free,"the tunnel is entered in play, with Mio free to act");
        await Tap(Key.E);
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-stationLanding.X,g.Player.GlobalPosition.Z-stationLanding.Z).Length()<.5f,
            $"E at the tunnel mouth sets her down on the station's hillside {g.Player.GlobalPosition}");
        Check(g.Region==Hoshikawa.World.StationName&&g.QuestStage==Quest.Beyond&&g.Mode==GameMode.Playing,$"the station's hillside is its own region {g.Region}");
        // Both landings face the way out, player and camera alike: real vectors from the arrival, not a wrapped angle between the rows.
        Vector3 CameraView(){var v=-g.GetViewport().GetCamera3D().GlobalBasis.Z;return new Vector3(v.X,0,v.Z).Normalized();}
        Check(g.Player.Facing.Dot(Vector3.Right)>.99f&&CameraView().Dot(Vector3.Right)>.99f,
            $"at the station landing Mio and the camera face east down the lineman's path ({g.Player.Facing}, {CameraView()})");
        Check(g.ToastTitle=="HOSHIKAWA STATION",$"the station's name is toasted as she arrives ({g.ToastTitle})");
        // The minimap's river bands are only ever in range within 50 m of a river's Z, so the landing cannot test them; the garage, where the
        // valley's Z −8 band would otherwise be 28 m away, does that below.
        Check(Music.Track(g.Region,false)=="relay"&&Music.Track(g.Region,true)=="battle","the station falls back to the relay track, a fight still to the battle track");
        Check(g.Interaction().Label=="","the landing is far enough from the door that E does not immediately take her back");
        Check(g.ArrivalLift>0&&g.RevealShare>.9f&&Math.Abs(g.CameraPitch+.45f)<.001f,
            $"the arrival begins its reveal with the player's aim preserved (lift {g.ArrivalLift}, share {g.RevealShare})");
        // Return through the door while the reveal is still active: it must clear, and keep her aim, before the normal camera.
        Place(g.Player,On(new(380,-149.5f)));await Frames(2);
        Check(g.Interaction()==("",Localization.T("STATION TUNNEL").ToUpperInvariant()),"at the station's end of the tunnel E leads back");
        await Tap(Key.E);await Frames(3);
        Check(g.ArrivalLift==0&&g.Camera.Far==260&&Math.Abs(g.CameraPitch+.45f)<.001f&&g.GetViewport().GetCamera3D().GlobalPosition.Y<25f,
            $"returning while the reveal is active clears it and keeps the player's aim {g.GetViewport().GetCamera3D().GlobalPosition}");
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-mountainLanding.X,g.Player.GlobalPosition.Z-mountainLanding.Z).Length()<.5f&&g.Region==Hoshikawa.World.MazeName,
            $"the reveal's return lands at the Signal yard {g.Player.GlobalPosition}");
        Check(g.Player.Facing.Dot(Vector3.Left)>.99f&&CameraView().Dot(Vector3.Left)>.99f,
            $"and back there Mio and the camera face west into Tunnel Mountain ({g.Player.Facing}, {CameraView()})");
        Check(g.Objective=="Take the station road east"&&g.ObjectivePosition==g.World.MazeEnd&&!g.Opened.Contains(World.ParcelsDoorRow.Name),
            "back in Tunnel Mountain with the parcels door still locked, the objective is the station road east and its marker the Signal yard's mouth");
        // Re-enter and hold forward+run through the fade; the reveal must survive the movement and hand back to the player's aim.
        Place(g.Player,On(new(133,-176)));await Frames(2);
        Check(g.Mode==GameMode.Playing&&g.Player.Free&&g.Interaction()==("",Localization.T("STATION TUNNEL").ToUpperInvariant()),"the tunnel's mouth still leads through after the reveal's return");
        await Tap(Key.E);
        Check(g.ArrivalLift>0&&new Vector2(g.Player.GlobalPosition.X-stationLanding.X,g.Player.GlobalPosition.Z-stationLanding.Z).Length()<1.5f,
            $"the re-entry begins the reveal at the station landing {g.Player.GlobalPosition}");
        Check(g.Objective=="Find the parcels key"&&g.ObjectivePosition==parcelsKey.GlobalPosition,
            "on the station without the key the objective marks the old signal room's key, whose marker is the pickup itself");
        Hold("forward");Hold("run");await Frames(25);
        var revealCam=g.GetViewport().GetCamera3D();
        float ActualPitch()=>Mathf.RadToDeg(Mathf.Asin(-Mathf.Clamp(g.GetViewport().GetCamera3D().GlobalBasis.Z.Y,-1,1)));
        Check(g.ArrivalLift>0&&g.RevealShare>.9f&&Mathf.Abs(ActualPitch())<2f
            &&revealCam.GlobalPosition.Y-g.Player.GlobalPosition.Y>11.5f
            &&new Vector2(g.Player.GlobalPosition.X-stationLanding.X,g.Player.GlobalPosition.Z-stationLanding.Z).Length()>1.6f,
            $"holding forward and run keeps the arrival reveal: eye {revealCam.GlobalPosition}, pitch {ActualPitch():F1}, player {g.Player.GlobalPosition}, share {g.RevealShare}");
        var revealRidge=new Vector3(660,Hoshikawa.World.Height(660,-148),-148);
        Check(revealCam.Fov==59&&revealCam.Far>=360&&revealCam.GlobalPosition.DistanceTo(revealRidge)>260&&revealCam.IsPositionInFrustum(revealRidge),
            $"the reveal keeps the 59-degree view and includes the distant ridge beyond the ordinary 260 m far plane ({revealCam.Far:F1} m)");
        // Real built-roof and v9 Nagoya rail tops: the reveal frustum and terrain clearance, with the oversized station footprint
        // excluded from the rays (its top sits about 6 m above the roof, so hitting it proves nothing about seeing the roof).
        var stationBody=g.World.GetNode<StaticBody3D>("Station footprint Station building");
        bool Clear(Vector3 target,out float gap)
        {
            var query=PhysicsRayQueryParameters3D.Create(g.GetViewport().GetCamera3D().GlobalPosition,target,1);
            query.Exclude=new Godot.Collections.Array<Rid>{stationBody.GetRid()};
            var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(query);
            gap=hit.Count>0?g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo((Vector3)hit["position"]):float.PositiveInfinity;
            return hit.Count==0;
        }
        var shell=World.StationObstacles.Single(o=>o.Name=="Station building");float roofY=World.StationFootprint(shell).Low+7+1.4f;
        var roofA=new Vector3(shell.At.X+2,roofY,shell.At.Y);var roofB=new Vector3(shell.At.X+56,roofY,shell.At.Y);
        Vector3 NagoyaRailTop(int track)
        {
            // Merge bakes these source boxes at their existing transforms.
            var rail=g.World.GetNode<MeshInstance3D>($"Nagoya track {track} north rail");
            return rail.ToGlobal(Vector3.Up*(((BoxMesh)rail.Mesh).Size.Y/2));
        }
        var rail1=NagoyaRailTop(1);var rail2=NagoyaRailTop(2);
        Check(new[]{roofA,roofB,rail1,rail2}.All(p=>g.GetViewport().GetCamera3D().IsPositionInFrustum(p)),
            $"the built station roof and the Nagoya rail tops {rail1}, {rail2} are in the reveal's real frustum");
        bool roofAClear=Clear(roofA,out var gapA);bool roofBClear=Clear(roofB,out var gapB);bool rail1Clear=Clear(rail1,out var gap1);bool rail2Clear=Clear(rail2,out var gap2);
        Check(roofAClear&&roofBClear&&rail1Clear&&rail2Clear,
            $"the real station roof and both Nagoya rails clear the terrain (first hit distances {gapA:F1}, {gapB:F1}, {gap1:F1}, {gap2:F1})");
        var westRoof=new Vector3(shell.At.X-shell.Size.X/2,roofY,shell.At.Y);
        var nearRoofClear=Clear(westRoof,out var nearGap);
        Check(!nearRoofClear&&g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo(westRoof)-nearGap>3f,
            $"the west roof edge stays behind the hillside, {g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo(westRoof)-nearGap:F1} m of the ray blocked");
        // Inject a body into the reveal sightline: the same clearance test must see it, then clear once it is removed.
        var blocker=new StaticBody3D{Name="TEST sightline obstruction",CollisionLayer=1,CollisionMask=0,Position=new(400,29,-140)};
        blocker.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(6,10,6)}});g.World.AddChild(blocker);await Frames(2);
        Check(!Clear(roofA,out _),"an injected body in the reveal sightline blocks the roof ray");
        blocker.QueueFree();await Frames(2);
        Check(Clear(roofA,out _),"with the injected body removed the real roof ray clears again");
        // A horizontal-only mouse move must not snap the level reveal pitch or the player's own aim. The handler is called directly:
        // in headless mode Input.ParseInputEvent does not reach _UnhandledInput, so injected events there prove nothing.
        Input.MouseMode=Input.MouseModeEnum.Captured;
        g._UnhandledInput(new InputEventMouseMotion{Relative=new Vector2(5,0)});await Frames(2);
        Check(Math.Abs(g.CameraPitch+.45f)<.001f&&Mathf.Abs(ActualPitch())<2f,
            $"a horizontal-only mouse move keeps the player's aim ({g.CameraPitch}) and the level reveal pitch ({ActualPitch():F1})");
        Input.MouseMode=Input.MouseModeEnum.Visible;
        // The existing fade hands the reveal to the normal follow at the player's aim while the input is still held.
        await Frames(60);Release("forward");Release("run");await Frames(5);
        Check(g.RevealShare==0&&g.Camera.Far==260&&g.GetViewport().GetCamera3D().GlobalPosition.Y<25f&&Math.Abs(g.CameraPitch+.45f)<.001f&&Mathf.Abs(ActualPitch()-Mathf.RadToDeg(g.CameraPitch))<3f,
            $"the fade hands the reveal back to the normal follow camera at the player's aim ({ActualPitch():F1} vs {Mathf.RadToDeg(g.CameraPitch):F1})");
        await WalkTo(new(384,-146));await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-19.2f)<.5f,$"the lineman's path leaves the portal shelf downhill {g.Player.GlobalPosition}");
        // The station's robots stand aside while she walks its layout: the walk is of its ground, its parts and its traps. Their own probes
        // below bring one back for its behaviour.
        foreach(var e in stationRobots){e.SetPhysicsProcess(false);e.CollisionLayer=0;}
        // The oil drums wait at the head of the lineman's path's own run, on v9's first walk: walking down toward its foot puts her within
        // reach of the trigger, and they roll down onto her, striking like a patrol.
        var stationDrums=g.World.Parts.Single(p=>p.Name=="Station oil drums");
        g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;
        await WalkTo(new(385.5f,-140));await WalkTo(new(377,-133));
        for(int i=0;i<240&&stationDrums.Body.Visible;i++)await Frames(1);
        Check(g.Sprung.Contains(stationDrums.Name)&&!stationDrums.Body.Visible&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f,
            $"the drums on the lineman's path roll down onto her and break, striking like a patrol ({hp-g.Player.Health:F0})");
        // The v9 first walk's own way down the lineman's path and across the Forecourt to the garage, on mapped input and physics with no
        // Place()/reset inside the segment. The isolated probes below may reposition her only after this continuous leg.
        await Walk((376,-132),(390,-125),(382,-116),(392,-104),(386,-92),(400,-80),(418,-72),(438,-68),(458,-76),(490,-79),(510,-72),(510,-70));
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-Hoshikawa.World.Forecourt.X,g.Player.GlobalPosition.Z-Hoshikawa.World.Forecourt.Y).Length()<2.5f&&g.Interaction().Icon==Hud.StardustIcon,
            $"the lineman's path walks down from the drums to the Forecourt Starwell {g.Player.GlobalPosition}");
        await Walk((508,-58),(522,-50),(532,-46),(539,-42),(544,-38));
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-544,g.Player.GlobalPosition.Z+38).Length()<1.5f,
            $"and on across the forecourt to the garage approach {g.Player.GlobalPosition}");
        // v9's forecourt ellipse: the deck's roundabout is rx 19 / ry 9 m with a 4 m SVG stroke, so 42 x 22 m outside and 34 x 14 m inside,
        // the stroke measured square to the path. It lies on the level ground, carries no collider, and leaves the clock and routes alone.
        // The mesh is the existing 64-segment band: vertices 2i and 2i+1 are the outer and inner samples at angle TAU*i/64, so the pairs
        // are read at those exact indices; a nearest-anywhere match would accept a nearby wrong sample.
        var ellipse=g.World.GetNodeOrNull<MeshInstance3D>("Forecourt ellipse band");
        var ellipseVerts=ellipse?.Mesh is ArrayMesh ellipseMesh?ellipseMesh.SurfaceGetArrays(0)[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array():Array.Empty<Vector3>();
        float nearX(float dir)=>ellipseVerts.Where(v=>Math.Abs(v.Z+63)<.6f&&Math.Sign(v.X-478)==Math.Sign(dir)).Select(v=>v.X).OrderBy(x=>Math.Abs(x-478)).First();
        float nearZ(float dir)=>ellipseVerts.Where(v=>Math.Abs(v.X-478)<.6f&&Math.Sign(v.Z+63)==Math.Sign(dir)).Select(v=>v.Z).OrderBy(z=>Math.Abs(z+63)).First();
        Check(ellipse!=null&&ellipse.Visible&&ellipseVerts.Length==128&&ellipseVerts.All(v=>Math.Abs(v.Y-(Hoshikawa.World.MeshHeight(v.X,v.Z)+.10f))<.02f)
            &&ellipseVerts.Min(v=>v.X)<457.2f&&ellipseVerts.Max(v=>v.X)>498.8f&&ellipseVerts.Min(v=>v.Z)<-73.8f&&ellipseVerts.Max(v=>v.Z)>-52.2f
            &&Math.Abs(nearX(-1)-461)<.2f&&Math.Abs(nearX(1)-495)<.2f&&Math.Abs(nearZ(-1)+70)<.2f&&Math.Abs(nearZ(1)+56)<.2f
            &&!ellipse!.GetChildren().OfType<CollisionObject3D>().Any(),
            $"the forecourt keeps v9's 4 m stroke on the 19 x 9 m centreline: 42 x 22 m outside, 34 x 14 m inside, on the ground with no collider "
            +$"({ellipseVerts.Length} vertices, x {ellipseVerts.Min(v=>v.X):F1}..{ellipseVerts.Max(v=>v.X):F1}, z {ellipseVerts.Min(v=>v.Z):F1}..{ellipseVerts.Max(v=>v.Z):F1})");
        var pairErrors=new List<string>();
        foreach(int i in new[]{1,5,8,13,21,29,37,45,53,61})
        {
            float t=Mathf.Tau*i/64,c=Mathf.Cos(t),s=Mathf.Sin(t);
            var path=new Vector2(19*c,9*s);var normal=new Vector2(9*c,19*s).Normalized()*2;var centre=new Vector2(478,-63);
            var outer=centre+path+normal;var inner=centre+path-normal;var o=ellipseVerts[i*2];var n=ellipseVerts[i*2+1];
            if(new Vector2(o.X,o.Z).DistanceTo(outer)>.002f||new Vector2(n.X,n.Z).DistanceTo(inner)>.002f)
                pairErrors.Add($"i={i} ({i*360.0/64:F3} deg): out ({o.X:F3},{o.Z:F3}) vs ({outer.X:F3},{outer.Y:F3}), in ({n.X:F3},{n.Z:F3}) vs ({inner.X:F3},{inner.Y:F3})");
        }
        Check(pairErrors.Count==0,
            $"the built band's exact outer/inner vertex pairs lie on the 19 x 9 m path offset 2 m normal at ten off-axis sample angles of the 64-segment mesh, within 2 mm {string.Join("; ",pairErrors.Take(3))}");
        using(var ellipseRay=PhysicsRayQueryParameters3D.Create(new(478,9.5f,-54),new(478,5.9f,-54),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(ellipseRay);Check(hit.Count>0&&hit["collider"].As<Node>().Name!="Forecourt ellipse band","the forecourt ellipse is paving, not an obstacle");}
        // The parcels approach: the real door stands proud of the station's east wall, the paving follows the ground over the whole
        // walking strip, the divider is a legible curb and open railing (not a wall-height slot), and the false service panel is gone.
        var parcelDoor=g.World.GetNode<MeshInstance3D>("Parcels door");var stationEast=g.World.GetNode<MeshInstance3D>("Station east wall");
        float doorFace=parcelDoor.Position.X+((BoxMesh)parcelDoor.Mesh).Size.X/2,wallFace=stationEast.Position.X+((BoxMesh)stationEast.Mesh).Size.X/2;
        Check(doorFace>wallFace+.05f,$"the parcels door stands proud of the station's east wall face ({doorFace:F2} > {wallFace:F2})");
        Check(g.World.GetNodeOrNull("Parcels return service door")==null,"the parcels bay has no false service-panel endpoint");
        var paving=g.World.GetNodeOrNull<MeshInstance3D>("Parcels bay paving");
        var pavingVerts=paving is {Mesh:ArrayMesh}?paving.Mesh.SurfaceGetArrays(0)[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array():Array.Empty<Vector3>();
        Check(paving!=null&&pavingVerts.Length>50&&pavingVerts.All(v=>Math.Abs(v.Y-(Hoshikawa.World.MeshHeight(v.X,v.Z)+.10f))<.02f)
            &&pavingVerts.Min(v=>v.X)<=558.4f&&pavingVerts.Max(v=>v.X)>=560.2f&&pavingVerts.Min(v=>v.Z)<=-132.5f&&pavingVerts.Max(v=>v.Z)>=-108.5f,
            $"the parcels bay paving follows the ground over the walking strip and its edges ({pavingVerts.Length} vertices)");
        Check(g.World.FindChildren("Parcels bay railing post *","MeshInstance3D",true,false).Count>=8
            &&g.World.FindChildren("Parcels bay railing rail *","MeshInstance3D",true,false).Count==2&&g.World.GetNodeOrNull("Parcels bay curb")!=null,
            "the parcels divider is a legible curb and open railing, not a wall-height slot");
        Check(Hoshikawa.World.StationObstacles.Single(o=>o.Name=="Parcels bay fence").High==1.8f,"the parcels railing's shared collision stays non-jumpable");
        // The gantry's bridge, ramp and the old line's rails, by their built world coordinates; then a real walk up the ramp, no flags.
        var bridge=g.World.GetNode<Node3D>("Gantry bridge");
        var parapets=bridge.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().Contains("Gantry parapet")).ToArray();
        Check(parapets.Length==2&&parapets.All(p=>Math.Abs(p.Position.Z)<3&&p.GlobalPosition.DistanceTo(bridge.GlobalPosition)<4),
            "the gantry's two parapets sit on its bridge deck");
        Check(parapets.All(p=>p.GetChildren().OfType<StaticBody3D>().Any(b=>b.GetChildren().OfType<CollisionShape3D>().Any(s=>s.Shape is BoxShape3D shape&&shape.Size.Y>=1.5f)))
            &&bridge.GetChildren().OfType<MeshInstance3D>().Count(n=>n.Name.ToString().StartsWith("Gantry end rail"))==2
            &&bridge.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Gantry end rail")).All(p=>p.GetChildren().OfType<StaticBody3D>().Any()),
            "the parapets and both end rails are physical, over her jump");
        Check(Hoshikawa.World.StationObstacles.Count(o=>o.Name.StartsWith("Gantry leg"))==2&&g.World.GetNodeOrNull<StaticBody3D>("Station footprint Gantry leg west") is { } westLeg&&westLeg.GetChildren().OfType<CollisionShape3D>().Count()==1,
            "the gantry's two solid legs are their shared footprint rows");
        var ramp=g.World.GetNode<StaticBody3D>("Gantry ramp");
        float rampLength=Mathf.Sqrt(Hoshikawa.World.CraneRampRun*Hoshikawa.World.CraneRampRun+Hoshikawa.World.CraneRampRise*Hoshikawa.World.CraneRampRise);
        float gantryDeck=Hoshikawa.World.Height(593.5f,-138.75f)+Hoshikawa.World.CraneRise;
        var rampTop=ramp.ToGlobal(new Vector3(0,0,-rampLength/2));
        Check(rampTop.DistanceTo(new Vector3(Hoshikawa.World.CraneRampTop.X,gantryDeck,Hoshikawa.World.CraneRampTop.Y))<.6f,$"the gantry ramp's top meets the bridge deck ({rampTop})");
        // The crane's cell stands on the bridge, six metres over the yard: from the ground under it E takes nothing, and the only way up
        // is the ramp. Then the north edge is the one way down.
        var craneCell=g.World.Pickups.Single(p=>p.Item=="cell"&&new Vector2(p.Node.Position.X,p.Node.Position.Z).DistanceTo(Hoshikawa.World.CraneCell)<.1f);
        while(bag.Count("cell")>=bag.Capacity("cell"))bag.Take("cell");
        int cellsBefore=bag.Count("cell");
        Place(g.Player,On(new(Hoshikawa.World.CraneCell.X+1.2f,Hoshikawa.World.CraneCell.Y)));await Frames(10);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-6)<.5f&&g.Interaction().Icon!="resonance"&&craneCell.Node.Visible,
            $"under the gantry the crane's cell, {Hoshikawa.World.CraneDeck-Hoshikawa.World.Height(Hoshikawa.World.CraneCell.X,Hoshikawa.World.CraneCell.Y):F1} m up, is out of reach from the yard floor");
        await Tap(Key.E);await Frames(2);
        Check(craneCell.Node.Visible&&bag.Count("cell")==cellsBefore,"E on the yard floor under it takes nothing");
        Place(g.Player,On(Hoshikawa.World.CraneRampFoot));await Frames(10);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-6)<.6f,"the gantry ramp's foot stands on the yard floor");
        await WalkTo(new(594,-138.5f));await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-gantryDeck)<.6f,$"under her own input she walks the gantry ramp up onto its bridge {g.Player.GlobalPosition}");
        await WalkTo(Hoshikawa.World.CraneCell);await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-Hoshikawa.World.CraneDeck)<.3f&&g.Interaction().Icon=="resonance",
            $"on the deck the crane's cell stands at its own height, {g.Player.GlobalPosition.Y:F2} m over the yard's {Hoshikawa.World.Height(Hoshikawa.World.CraneCell.X,Hoshikawa.World.CraneCell.Y):F2}");
        await Tap(Key.E);await Frames(2);
        Check(!craneCell.Node.Visible&&bag.Count("cell")==cellsBefore+1,$"taking it on the deck puts a resonance cell in her supplies ({cellsBefore}->{bag.Count("cell")})");
        // The south parapet and the end rail hold her on the deck even at a run and a jump; the north edge is open.
        Place(g.Player,new(591.5f,Hoshikawa.World.CraneDeck+.1f,-139.4f));await Frames(10);
        g.CameraYaw=Mathf.Pi;Hold("run");Hold("forward");await Press("jump",2);await Frames(50);Release("forward");Release("run");await Frames(10);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-Hoshikawa.World.CraneDeck)<.4f&&g.Player.GlobalPosition.Z<-137.1f,
            $"the gantry's south parapet holds her on the deck at a run and a jump {g.Player.GlobalPosition}");
        Place(g.Player,new(596.4f,Hoshikawa.World.CraneDeck+.1f,-138.2f));await Frames(10);
        g.CameraYaw=-Mathf.Pi/2;Hold("run");Hold("forward");await Press("jump",2);await Frames(50);Release("forward");Release("run");await Frames(10);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-Hoshikawa.World.CraneDeck)<.4f&&g.Player.GlobalPosition.X<596.6f,
            $"the gantry's end rail holds her on the deck too {g.Player.GlobalPosition}");
        Place(g.Player,new(593.5f,Hoshikawa.World.CraneDeck+.1f,-139.6f));await Frames(10);
        g.CameraYaw=0;Hold("forward");await Frames(70);Release("forward");await Frames(40);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y<6.4f&&g.Player.GlobalPosition.Z<-141f,
            $"the open north edge is the way down: she drops off the bridge into the yard {g.Player.GlobalPosition}");
        g.CameraYaw=Mathf.Pi;Hold("run");Hold("forward");await Press("jump",2);await Frames(50);Release("forward");Release("run");await Frames(10);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Y<6.8f,
            $"and nothing climbs her back up the six metres to the deck {g.Player.GlobalPosition}");
        var oldRails=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().Contains("Old line rail")).ToArray();
        bool OnOld(Vector2 p)=>oldRails.Any(r=>{float half=r.Mesh is BoxMesh b?b.Size.Z/2:0;return new[]{-half,half}.Any(s=>{var e=r.ToGlobal(new Vector3(0,0,s));return new Vector2(e.X-p.X,e.Z-p.Y).Length()<1.5f;});});
        Check(oldRails.Length>0&&new[]{new Vector2(386,-151.5f),new Vector2(394,-154),new Vector2(406,-159),new Vector2(416,-162.5f),new Vector2(421,-164.5f)}.All(OnOld),
            "the old line's rails run from the portal down to S5");
        // The two rails share their 3D side points through every bend and across the track-bed join: each segment's end meets the next's start.
        bool RailsContinuous()
        {
            var rails=oldRails.Select(r=>{float half=r.Mesh is BoxMesh b?b.Size.Z/2:0;return (Mesh:r,Ends:new[]{r.ToGlobal(new Vector3(0,0,-half)),r.ToGlobal(new Vector3(0,0,half))});}).ToArray();
            for(int i=0;i<6;i++)
            {
                var thisSide=oldRails.Where(r=>r.Name.ToString().StartsWith($"Old line rail {i} ")).ToArray();
                var nextSide=oldRails.Where(r=>r.Name.ToString().StartsWith($"Old line rail {i+1} ")).ToArray();
                if(thisSide.Length!=2||nextSide.Length!=2)return false;
                foreach(var a in thisSide)
                {
                    float halfA=a.Mesh is BoxMesh ba?ba.Size.Z/2:0;var endA=a.ToGlobal(new Vector3(0,0,halfA));
                    if(!nextSide.Any(b=>{float hb=b.Mesh is BoxMesh bb?bb.Size.Z/2:0;return b.ToGlobal(new Vector3(0,0,-hb)).DistanceTo(endA)<.001f;}))return false;
                }
            }
            return true;
        }
        Check(RailsContinuous(),"both old-line rails share their 3D endpoints through every bend and the track-bed join");
        // The gate and fence joins, the bank at a jump and dodge, and the dock's return step: the real colliders and physics.
        var s1=g.World.Parts.Single(p=>p.Name==Hoshikawa.World.S1Name);
        Check(s1.Kind=="gate"&&s1.Body is AnimatableBody3D&&s1.Body.GetChildren().OfType<CollisionShape3D>().Count()==1,"S1 is a hinged gate Part, its one leaf the only collider");
        Check(new[]{560.05f,562f,563.95f}.All(x=>{using var s1Ray=PhysicsRayQueryParameters3D.Create(new(x,6.6f,-107),new(x,6.6f,-109),1);var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(s1Ray);return hit.Count>0&&hit["collider"].As<Node>().Name==Hoshikawa.World.S1Name;}),
            "the shut S1 leaf closes the full 4 m service road opening to the yard side");
        // The east and north fences meet in a 0.4 m overlap. Each is probed half a metre from the corner on its own side, and each
        // body's collider is switched off in turn: the seam depends on both, so removing either one fails rather than borrowing the other.
        var northFence=g.World.GetNode<StaticBody3D>("Station footprint Yard north fence");
        var eastFence=g.World.GetNode<StaticBody3D>("Station footprint Yard east fence");
        using var northSeamRay=PhysicsRayQueryParameters3D.Create(new(627.3f,northFence.GlobalPosition.Y,-159.2f),new(627.3f,northFence.GlobalPosition.Y,-161f),1);
        using var eastSeamRay=PhysicsRayQueryParameters3D.Create(new(626.5f,eastFence.GlobalPosition.Y,-159.9f),new(628.8f,eastFence.GlobalPosition.Y,-159.9f),1);
        string SeamHit(PhysicsRayQueryParameters3D ray){var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(ray);return hit.Count>0?hit["collider"].As<Node>().Name.ToString():"";}
        Check(SeamHit(northSeamRay)=="Station footprint Yard north fence"&&SeamHit(eastSeamRay)=="Station footprint Yard east fence",
            $"the east and north fences each close their side of the seam ({SeamHit(northSeamRay)}, {SeamHit(eastSeamRay)})");
        northFence.CollisionLayer=0;await Frames(1);
        Check(SeamHit(northSeamRay)==""&&SeamHit(eastSeamRay)=="Station footprint Yard east fence","with the north fence's collider removed the seam's north ray is open and its east ray still closed");
        eastFence.CollisionLayer=0;await Frames(1);
        Check(SeamHit(northSeamRay)==""&&SeamHit(eastSeamRay)=="","with both colliders removed both seam rays are open");
        northFence.CollisionLayer=1;eastFence.CollisionLayer=1;await Frames(1);
        Check(SeamHit(northSeamRay)=="Station footprint Yard north fence"&&SeamHit(eastSeamRay)=="Station footprint Yard east fence","both fences back, both seam rays close again");
        using(var stripRay=PhysicsRayQueryParameters3D.Create(new(561,7f,-152),new(561,7f,-162),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(stripRay);Check(hit.Count>0&&hit["collider"].As<Node>().Name.ToString().Contains("strip")||hit.Count>0&&hit["collider"].As<Node>().Name.ToString().Contains("fence"),"the north-west strip closes the yard's west side");}
        Place(g.Player,On(new(600,-125)));await Frames(10);g.CameraYaw=Mathf.Pi;Hold("run");Hold("forward");await Press("jump",2);await Frames(40);Release("forward");Release("run");await Frames(10);
        Check(g.Player.GlobalPosition.Z<-124.3f&&g.Player.GlobalPosition.Y<7.3f,$"a jump does not clear the warehouse bank's 1.35 m face and wall {g.Player.GlobalPosition}");
        Place(g.Player,On(new(600,-125)));await Frames(10);g.CameraYaw=Mathf.Pi;Hold("forward");await Press("dodge",4);await Frames(30);Release("forward");
        Check(g.Player.GlobalPosition.Z<-124.3f&&g.Player.GlobalPosition.Y<7.3f,$"a dodge does not clear the bank either {g.Player.GlobalPosition}");
        Place(g.Player,On(new(630,-140)));await Frames(10);g.CameraYaw=Mathf.Pi/2;Hold("run");Hold("forward");await Press("jump",2);await Frames(40);Release("forward");Release("run");await Frames(10);
        Check(g.Player.GlobalPosition.X>628.3f,$"a jump from outside the east fence does not clear it {g.Player.GlobalPosition}");
        Place(g.Player,On(new(562,-109)));await Frames(10);await WalkTo(new(562,-124));await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-6.25f)<.4f,$"the S1 strip steps back up onto the loading dock {g.Player.GlobalPosition}");
        // The parcels bay's fence, its return and the approach it forces: in from the gate's side, up the bay to the door.
        using(var bayRay=PhysicsRayQueryParameters3D.Create(new(561,7.2f,-120),new(559.4f,7.2f,-120),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(bayRay);Check(hit.Count>0&&hit["collider"].As<Node>().Name.ToString().Contains("Parcels bay"),"the parcels bay's fence stands between the dock and the door");}
        Place(g.Player,On(new(562,-120)));await Frames(10);g.CameraYaw=Mathf.Pi/2;Hold("run");Hold("forward");await Press("jump",2);await Frames(40);Release("forward");Release("run");await Frames(10);
        Check(g.Player.GlobalPosition.X>560.4f,$"a jump from the dock does not clear the parcels bay's fence {g.Player.GlobalPosition}");
        Place(g.Player,On(new(562,-109)));await Frames(10);await WalkTo(new(559.2f,-109));await WalkTo(new(559.2f,-129));await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-6.2f)<.45f&&g.Player.GlobalPosition.X<560.5f,
            $"the parcels bay's fence turns the door's approach behind S1, in from the gate's side {g.Player.GlobalPosition}");
        // The future parcels key door's 2.2 m proximity: in-bay reach from inside, and no stance north of the return within reach.
        Place(g.Player,On(new(559.2f,-131.7f)));await Frames(10);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z>-132.8f&&new Vector2(g.Player.GlobalPosition.X-558,g.Player.GlobalPosition.Z+130).Length()<2.2f,
            $"the parcels approach is used from inside the bay, within the door's reach {g.Player.GlobalPosition}");
        Place(g.Player,On(new(558.8f,-133.5f)));await Frames(10);
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-558,g.Player.GlobalPosition.Z+130).Length()>2.2f,
            $"north of the bay's return the parcels door is out of reach {g.Player.GlobalPosition}");
        using(var returnRay=PhysicsRayQueryParameters3D.Create(new(559,7.2f,-134),new(559,7.2f,-132),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(returnRay);Check(hit.Count>0&&hit["collider"].As<Node>().Name.ToString().Contains("Parcels bay return"),"the bay's return fence stands between the north dock and the door");}
        g.CameraYaw=Mathf.Pi;Hold("run");Hold("forward");await Press("jump",2);await Frames(40);Release("forward");Release("run");await Frames(10);
        Check(g.Player.GlobalPosition.Z<-132.8f&&new Vector2(g.Player.GlobalPosition.X-558,g.Player.GlobalPosition.Z+130).Length()>2.2f,
            $"a jump from the north dock does not clear the bay's return into the door's reach {g.Player.GlobalPosition}");
        // The warehouse's yard-facing stair is the bank's one way up: from the yard through the north wall's opening to Warehouse 2's door.
        Place(g.Player,On(new(611,-126)));await Frames(10);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-6)<.4f,"the warehouse stair's foot stands on the yard floor");
        await WalkTo(new(611,-120),false);await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-7.35f)<.4f,$"under her own input she climbs the warehouse stair into its north door {g.Player.GlobalPosition}");
        await WalkTo(new(618,-117),false);await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-7.35f)<.4f&&new Vector2(g.Player.GlobalPosition.X-619,g.Player.GlobalPosition.Z+116).Length()<2,
            $"the warehouse floor reaches the sleeping scout's post {g.Player.GlobalPosition}");
        // Warehouse 2's west wall carries a 2 m service door onto the bank's western apron, where the approved (595,-117) drone waits.
        // The doorway is solid either side and closed above it, and it is the apron's only way in, so the bank stays no route round the
        // yard. From the sleeper's post Mio walks through it on mapped input, engages the drone and comes back, with no reposition.
        using(var doorRay=PhysicsRayQueryParameters3D.Create(new(605,8.5f,-116),new(590,8.5f,-116),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(doorRay);Check(hit.Count==0,"the service door opens Warehouse 2's west wall onto its west apron at walking height");}
        using(var lintelRay=PhysicsRayQueryParameters3D.Create(new(605,9.9f,-116),new(590,9.9f,-116),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(lintelRay);var body=hit.Count>0?hit["collider"].As<Node>():null;Check(body!=null&&body.GetParent()?.Name=="Warehouse 2 west wall lintel","the service door's lintel closes the wall above its 2.4 m opening");}
        foreach(float z in new[]{-118f,-114f})
            using(var jambRay=PhysicsRayQueryParameters3D.Create(new(605,8.5f,z),new(590,8.5f,z),1))
                Check(g.GetWorld3D().DirectSpaceState.IntersectRay(jambRay).Count>0,$"the west wall stays solid at z {z} beside the service door");
        var apronDrone=stationRobots.Single(e=>e.Kind==Enemy.Drone&&e.Home.DistanceTo(new Vector3(595,Hoshikawa.World.Height(595,-117)+.1f,-117))<.5f);
        g.Player.Invulnerable=1e9f;apronDrone.SetPhysicsProcess(true);apronDrone.CollisionLayer=4;
        await WalkTo(new(610,-116));await WalkTo(new(598,-116));await Frames(8);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-7.35f)<.4f&&new Vector2(g.Player.GlobalPosition.X-595,g.Player.GlobalPosition.Z+117).Length()<4f
            &&!apronDrone.Asleep&&apronDrone.State is "PURSUE" or "WINDUP" or "STRIKE",
            $"through the service door Mio stands on the apron by the approved drone, which comes for her ({apronDrone.State}, {g.Player.GlobalPosition})");
        await Press("attack",2);await Frames(20);
        Check(apronDrone.Health<apronDrone.MaxHealth||apronDrone.Staggered||apronDrone.Stunned,
            $"and her sword reaches it from the warehouse's own way out ({apronDrone.Health:F0}/{apronDrone.MaxHealth})");
        apronDrone.SetPhysicsProcess(false);apronDrone.CollisionLayer=0;
        await WalkTo(new(612,-116));await Frames(5);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-7.35f)<.4f&&g.Player.GlobalPosition.X>610,
            $"and she walks back through the door onto the warehouse floor ({g.Player.GlobalPosition})");
        g.Player.Invulnerable=0;
        // S1 is barred from the service road and the parcels door from anyone without its key: both refuse with real E input, and neither
        // opens, so the walk that follows is the only way in.
        Place(g.Player,On(new(562,-106.2f)));await Frames(10);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z>-108.2f,"the service road ends at S1's shut leaf");
        Check(g.Mode==GameMode.Playing&&g.Player.Free&&g.Interaction()==("ladder",Localization.T("GATE")),
            "the shut S1 shows its ordinary gate prompt from the road side, with Mio free to act");
        await Tap(Key.E);await Frames(2);
        Check(!g.Opened.Contains(World.S1Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&g.Mode==GameMode.Playing,"from the service road S1 will not open on the mapped E");
        Check(!await Head(new(562,-116),true,90)&&g.Player.GlobalPosition.Z>-108.2f,$"and its shut leaf holds her out of the yard {g.Player.GlobalPosition}");
        Place(g.Player,On(new(559.2f,-129)));await Frames(10);
        Check(g.Mode==GameMode.Playing&&g.Player.Free&&g.Interaction()==("",Localization.T("PARCELS DOOR")),"the parcels door prompts with no icon before it has its key");
        await Tap(Key.E);await Frames(2);
        Check(g.ToastTitle=="PARCELS DOOR LOCKED"&&!g.Opened.Contains(World.ParcelsDoorRow.Name)&&parcelsKey.Visible&&g.Mode==GameMode.Playing,
            "without the key the parcels door reports its lock on the mapped E and leaves the key to be found");
        // The drawn first walk's own last half, on her own feet: the depot road through the bus garage to the open ground, the yard's
        // southeast gap, the old signal room's key, S1 from the yard's side, and the parcels door. Every leg is walked on the built ground.
        // Back at the garage approach after the isolated parcels and gantry probes: the drums, the Forecourt and this approach were walked
        // continuously above. From here the garage and the yard are walked again.
        Place(g.Player,On(new(544,-38)));await Frames(10);
        Check(g.Region==World.StationName&&g.Objective=="Find the parcels key"&&g.ObjectivePosition==parcelsKey.GlobalPosition,
            "on the station without the key the objective marks the old signal room's key");
        await Walk((548,-37),(553,-36),(558,-36),(562,-36),(566,-36));await Frames(2);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.X>544&&g.Player.GlobalPosition.X<568&&g.Player.GlobalPosition.Z>-42&&g.Player.GlobalPosition.Z<-34,
            $"under her own input she walks into the bus garage's through way {g.Player.GlobalPosition}");
        // At the garage the legacy river band at Z −8 is 28 m away, inside the minimap's 50 m reach: this is where the station's exclusion is
        // what keeps the band off the map, and where the HUD really draws its map.
        int mapDraws=g.Hud.Redraws;g.Hud.MapRivers=0;g.Hud.QueueRedraw();await Frames(2);
        Check(g.Region==World.StationName&&g.Hud.Redraws>mapDraws&&g.Hud.MapRivers==0,
            $"at the garage, within the valley river band's reach, the station's minimap draws no river ({g.Region}, {g.Hud.MapRivers} bands, {g.Hud.Redraws-mapDraws} draws)");
        // The garage's own supply, off the through line: a resonance cell on its floor, taken with E.
        var garageCell=g.World.Pickups.Single(p=>p.Item=="cell"&&new Vector2(p.Node.Position.X,p.Node.Position.Z).DistanceTo(World.GarageCell)<.1f);
        await WalkTo(new(565,-31.2f));await Frames(5);
        while(bag.Count("cell")>=bag.Capacity("cell"))bag.Take("cell");
        int garageCells=bag.Count("cell");
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.X<568&&g.Interaction()==("resonance",Localization.T("Resonance cell").ToUpperInvariant()),
            $"off the garage's through line its resonance cell is within reach {g.Player.GlobalPosition}");
        await Tap(Key.E);await Frames(2);
        Check(!garageCell.Node.Visible&&bag.Count("cell")==garageCells+1&&g.ToastTitle==Items.Get("cell").Name,
            $"taking it puts the garage's resonance cell in Mio's supplies ({garageCells}->{bag.Count("cell")})");
        await Walk((570,-38),(573,-41));await Frames(2);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.X>568,$"and out of its eastern opening onto the depot road {g.Player.GlobalPosition}");
        await Walk((577,-43),(582,-46),(590,-55),(598,-64),(605,-73),(612,-82),(616,-89),(620,-96),(623,-102),(623.5f,-107));
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z>-108f&&!World.StationBlocked(623.5f,-107)&&g.Region==World.StationName,
            $"the depot road runs on to the yard's fence and its southeast gap {g.Player.GlobalPosition}");
        // The parked 11 m wagon lies across the yard's middle, on Siding 2: the way to the yard's deep row goes round its western end.
        await Walk((624,-113),(624.5f,-118),(622,-126),(619,-131),(612,-132),(610,-138),(613,-141.5f),(616,-141),(617.5f,-149));
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z<-108.4f,$"she passes the southeast gap into the freight yard {g.Player.GlobalPosition}");
        // The hump's wagon waits with its trailing end at the head of Siding 2, its 11 m body standing down the drawn line; its foot is
        // 17.4 m off the itinerary, so reaching it is a deliberate detour. The hump is a 12 cm bed under the wheels, not a block round them.
        var humpWagon=g.World.Parts.Single(p=>p.Name=="Hump wagon");
        var hump=Hoshikawa.World.StationObstacles.Single(o=>o.Name=="Hump");
        float humpTop=Hoshikawa.World.StationFootprint(hump).Low+hump.High;
        var parked=humpWagon.Body.GlobalPosition;
        Check(hump.High<Hoshikawa.World.WagonWheelBottom&&Hoshikawa.World.WagonWheelBottom<.5f&&parked.Y+Hoshikawa.World.WagonWheelBottom>humpTop+.02f&&parked.Y+1.07f>humpTop+.5f,
            $"the hump's {hump.High:F2} m bed sits under the wagon's wheels ({Hoshikawa.World.WagonWheelBottom:F2} m over the yard) and its chassis, not through them ({humpTop:F2} m)");
        using(var wagonRay=PhysicsRayQueryParameters3D.Create(parked+Vector3.Up*4.5f,parked+Vector3.Up*.3f,1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(wagonRay);Check(hit.Count>0&&hit["collider"].As<Node>().Name=="Hump wagon","the wagon parked at the head is a solid body, its own long box");}
        var siding2=Hoshikawa.World.StationSidings.Single(s=>s.Name=="Siding 2").Points.Select(p=>new Vector2(p.X,p.Z)).ToArray();
        float OffSiding(Vector2 q)
        {
            float best=float.MaxValue;
            for(int i=1;i<siding2.Length;i++)
            {
                var a=siding2[i-1];var d=siding2[i]-a;float t=Mathf.Clamp((q-a).Dot(d)/d.LengthSquared(),0,1);
                best=Math.Min(best,q.DistanceTo(a+d*t));
            }
            return best;
        }
        var sidingRails=g.World.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Siding 2 rail")&&n.Mesh is BoxMesh)
            .Select(n=>(Side:n.Name.ToString().EndsWith(" -1")?-1:1,Local:n.GlobalTransform.AffineInverse(),Half:((BoxMesh)n.Mesh).Size/2)).ToArray();
        // Clip the cylinder's lowest tread line to each finite rail head in box-local X and Z. The rail and wheel names identify
        // their built sides (the rails are laid eastbound, opposite the wagon); a displaced wheel cannot borrow the other side.
        (float Overlap,float Lift,float Across,float Tilt) Tread(Node3D set,MeshInstance3D wheel)
        {
            var across=set.GlobalTransform.Basis.X.Normalized();var axis=wheel.GlobalTransform.Basis.Y.Normalized();
            var mesh=(CylinderMesh)wheel.Mesh;
            var down=wheel.GlobalTransform.Basis.Transposed()*Vector3.Down;down.Y=0;down=down.Normalized();
            var bottom=wheel.ToGlobal(down*mesh.BottomRadius-Vector3.Up*mesh.Height/2);
            var top=wheel.ToGlobal(down*mesh.TopRadius+Vector3.Up*mesh.Height/2);
            int side=wheel.Name.ToString().StartsWith("Wagon wheel west")?-1:1;
            float overlap=0,lift=float.PositiveInfinity;
            foreach(var r in sidingRails)
            {
                if(r.Side!=side)continue;
                var a=r.Local*bottom;var d=r.Local*top-a;
                float lo=0,hi=1;
                if(!Clip(a.X,d.X,r.Half.X,ref lo,ref hi)||!Clip(a.Z,d.Z,r.Half.Z,ref lo,ref hi))continue;
                float width=(hi-lo)*new Vector2(top.X-bottom.X,top.Z-bottom.Z).Length();
                if(width<=overlap)continue;
                overlap=width;lift=Math.Max(Math.Abs(a.Y+lo*d.Y-r.Half.Y),Math.Abs(a.Y+hi*d.Y-r.Half.Y));
            }
            return (overlap,lift,Mathf.Abs(axis.Dot(across)),Mathf.Abs(axis.Y));
        }
        static bool Clip(float at,float delta,float half,ref float lo,ref float hi)
        {
            if(Math.Abs(delta)<1e-6f)return Math.Abs(at)<=half;
            float a=(-half-at)/delta,b=(half-at)/delta;
            lo=Math.Max(lo,Math.Min(a,b));hi=Math.Min(hi,Math.Max(a,b));return hi>lo;
        }
        var axles=humpWagon.Body.GetNode<Node3D>("Spin").GetChildren().OfType<Node3D>().Where(n=>n.Name.ToString().StartsWith("Wheel set")).ToArray();
        var rigid=humpWagon.Body.GetNode<Node3D>("Spin").GetChildren().OfType<Node3D>().Where(n=>!n.Name.ToString().StartsWith("Wheel set")).ToArray();
        var wheels=axles.SelectMany(a=>a.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Wagon wheel"))).ToArray();
        var hangers=axles.Select(a=>a.GetNodeOrNull<MeshInstance3D>("Wagon axle hangers")).ToArray();
        var hangerVerts=hangers.Select(h=>h?.Mesh is ArrayMesh m?m.SurfaceGetArrays(0)[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array():Array.Empty<Vector3>()).ToArray();
        Check(hangers.Length==4&&hangers.All(h=>h!=null&&!h.GetChildren().OfType<CollisionObject3D>().Any())
            &&hangerVerts.All(v=>v.Any(p=>p.X<-.8f&&p.Y<.1f)&&v.Any(p=>p.X<-.8f&&p.Y>.44f)&&v.Any(p=>p.X>.8f&&p.Y<.1f)&&v.Any(p=>p.X>.8f&&p.Y>.44f)),
            $"each moving wagon axle has two non-colliding hangers from axle level to the chassis ({hangers.Count(h=>h!=null)}/4)");
        Check(hangerVerts.All(v=>v.Length>0&&Math.Abs(v.Min(p=>p.Y)-.09f)<.001f),"the hangers meet the axle boxes without overlapping their coplanar faces");
        Check(wheels.Length>0&&wheels[0].MaterialOverride is StandardMaterial3D wheelMaterial
            &&hangers.All(h=>h?.MaterialOverride is StandardMaterial3D metal&&metal.AlbedoColor.R>wheelMaterial.AlbedoColor.R+.15f),
            "the wagon hangers use lighter metal so they read against the wheels");
        var hangerTops=hangers.SelectMany((h,i)=>hangerVerts[i].Where(v=>v.Y>.44f).Select(v=>(Mesh:h!,Vertex:v))).ToArray();
        (float Overlap,float Lift,float Across,float Tilt) WorstContact()
        {
            var worst=(Overlap:float.MaxValue,Lift:0f,Across:1f,Tilt:0f);
            foreach(var wheel in wheels)
            {
                var c=Tread((Node3D)wheel.GetParent(),wheel);
                worst.Overlap=Math.Min(worst.Overlap,c.Overlap);worst.Lift=Math.Max(worst.Lift,c.Lift);
                worst.Across=Math.Min(worst.Across,c.Across);worst.Tilt=Math.Max(worst.Tilt,c.Tilt);
            }
            return worst;
        }
        g.Arm();
        var restContact=WorstContact();
        Check(sidingRails.Length==4&&axles.Length==4&&wheels.Length==8&&restContact.Overlap>.03f&&restContact.Across>.98f&&restContact.Tilt<.05f&&restContact.Lift<.06f,
            $"parked at the head, every tread covers the head of its own rail with the wheel's axis across the axle ({restContact.Overlap:F3} m overlap, {restContact.Across:F3} across, {restContact.Tilt:F3} tilt, {restContact.Lift:F3} m off the head)");
        // An ordinary load still turns about its Spin, and a re-arm stops it where it was built: observed on the drums themselves.
        Place(g.Player,On(new(377,-133)));await Frames(10);
        var drumSpin=stationDrums.Body.GetNode<Node3D>("Spin");
        var drumBuilt=drumSpin.GetChildren().OfType<Node3D>().Select(n=>n.Rotation).ToArray();
        for(int i=0;i<90&&!g.Sprung.Contains(stationDrums.Name);i++)await Frames(1);
        float drumTurn=0;
        for(int i=0;i<40;i++){await Frames(1);drumTurn=Math.Max(drumTurn,Math.Abs(drumSpin.Rotation.X));}
        Check(g.Sprung.Contains(stationDrums.Name)&&drumTurn>.05f,$"an ordinary load still turns about its spin axis ({drumTurn:F2} rad)");
        g.Arm();
        Check(drumSpin.Rotation.Length()<.001f&&drumSpin.GetChildren().OfType<Node3D>().Select((n,i)=>n.Rotation.DistanceTo(drumBuilt[i])<.001f).All(b=>b),
            "a re-arm stops an ordinary load where it was built, its barrel still");
        // A sloped load keeps the projection its run always used: the 3D slope direction with Y dropped, so its hit footprint is
        // (Size+.4)/cos of the slope and its shove |along|·7, not a flat 7. The stand is beyond the flat footprint, inside the sloped one.
        var barrels=g.World.Parts.Single(p=>p.Name=="Back stair barrels");
        var slopeDir=(barrels.To-barrels.From).Normalized();slopeDir.Y=0;float slopeCos=slopeDir.Length();
        float slopedReach=(barrels.Size+.4f)/slopeCos;
        var flatDir=new Vector2(slopeDir.X,slopeDir.Z).Normalized();
        var stand=barrels.To+new Vector3(flatDir.X,0,flatDir.Y)*.78f;stand.Y=Hoshikawa.World.Height(stand.X,stand.Z)+.2f;
        g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;
        Place(g.Player,stand);float shove=0;
        for(int i=0;i<300&&Math.Abs(hp-g.Player.Health)<.01f;i++){await Frames(1);shove=Math.Max(shove,new Vector2(g.Player.Velocity.X,g.Player.Velocity.Z).Length());}
        Check(slopeCos<.95f&&slopedReach>.78f&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f&&shove>0&&shove<slopeCos*7f+.3f,
            $"a downhill load keeps its old projection: the back-stair barrels reach {slopedReach:F2} m down a {Mathf.RadToDeg(Mathf.Acos(slopeCos)):F0} degree slope and strike her at .78 m, her shove {shove:F2} m/s under the flat 7");
        // Traps ticks in _Process. Observe its first step after the foot trigger, then put Mio on the real ramp for the whole roll.
        g.Arm();g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;float rampHp=g.Player.Health;
        var tracked=wheels[0];var trackedAxle=(Node3D)tracked.GetParent();
        var wheelRadius=((CylinderMesh)tracked.Mesh).BottomRadius;
        Vector3 RimOffset()=>tracked.GlobalTransform.Basis*new Vector3(wheelRadius,0,0);
        Vector3 lastRim=RimOffset(),lastAxle=trackedAxle.GlobalPosition;
        Place(g.Player,On(new(581,-135.3f)));
        for(int i=0;i<90&&!g.Sprung.Contains(humpWagon.Name);i++)await g.ToSignal(g.GetTree(),SceneTree.SignalName.ProcessFrame);
        float rollStep=Game.Roll*(float)g.GetProcessDeltaTime();
        float launch=humpWagon.Body.Position.DistanceTo(humpWagon.Rest.Origin);
        Check(g.Sprung.Contains(humpWagon.Name)&&launch>0&&launch<=rollStep+.001f,
            $"the first observed wagon motion is one roll step from its rest ({launch:F3} m, at most {rollStep:F3} m)");
        Place(g.Player,new(594,Hoshikawa.World.Height(594,-134.5f)+5.2f,-134.5f));
        float worstEnd=0,worstCentre=0,overhang=0,worstOverlap=1,worstLift=0,worstAcross=1,worstTilt=0,rimLo=float.MaxValue,rimHi=float.MinValue,rigidTurn=0,slip=0,hangerOutside=0,hangerGap=0;
        int rollSamples=0,treadSamples=0,rimTop=0,rimForward=0,rimBottom=0;
        bool rampCrossing=false;
        for(int i=0;i<520;i++)
        {
            if(i>0)await g.ToSignal(g.GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!humpWagon.Body.Visible)break;
            var b=humpWagon.Body;var fwd=b.GlobalTransform.Basis.Z;var flat=new Vector2(fwd.X,fwd.Z).Normalized();
            var centre=new Vector2(b.GlobalPosition.X,b.GlobalPosition.Z);
            var rampGap=g.Player.GlobalPosition-b.GlobalPosition;
            rampCrossing|=g.Player.IsOnFloor()&&Math.Abs(rampGap.X)<rollStep&&Math.Abs(rampGap.Z)<1&&rampGap.Y>Hoshikawa.World.WagonHitTop;
            var rear=centre-flat*Hoshikawa.World.WagonLong/2;var front=centre+flat*Hoshikawa.World.WagonLong/2;
            worstCentre=Math.Max(worstCentre,OffSiding(centre));rollSamples++;
            // Both ends are measured while they are over the drawn rails, whose west end is x 570; past it the leading end runs on over the
            // yard, as a body the length of the run's tail must, and that overhang is reported rather than counted as leaving the rails.
            if(front.X>=570f)worstEnd=Math.Max(worstEnd,Math.Max(OffSiding(rear),OffSiding(front)));
            else overhang=Math.Max(overhang,570f-front.X);
            var c=WorstContact();
            worstOverlap=Math.Min(worstOverlap,c.Overlap);worstLift=Math.Max(worstLift,c.Lift);
            worstAcross=Math.Min(worstAcross,c.Across);worstTilt=Math.Max(worstTilt,c.Tilt);treadSamples+=wheels.Length;
            rigidTurn=Math.Max(rigidTurn,rigid.Max(r=>r.Rotation.Length()));
            var wagonSpin=b.GetNode<Node3D>("Spin");
            foreach(var (mesh,vertex) in hangerTops)
            {
                var tip=wagonSpin.ToLocal(mesh.ToGlobal(vertex));
                hangerOutside=Math.Max(hangerOutside,Math.Max(Math.Abs(tip.X)-1.5f,Math.Abs(tip.Z)-5.3f));hangerGap=Math.Max(hangerGap,Math.Abs(tip.Y-1.07f));
            }
            // Subtract the wheel's translation: on the straight the top advances relative to the axle, and a mark near the bottom
            // travels back by approximately the axle's step (not exactly: the mark sweeps an arc over the finite frame).
            var rim=RimOffset();var axleAt=trackedAxle.GlobalPosition;var travel=axleAt-lastAxle;
            rimLo=Math.Min(rimLo,rim.Y);rimHi=Math.Max(rimHi,rim.Y);
            if(lastAxle.X<611.5f&&travel.X<-.001f&&Math.Abs(travel.Z)<.001f)
            {
                float advance=(rim-lastRim).Dot(travel.Normalized());
                if(rim.Y>.35f&&lastRim.Y>.35f){rimTop++;if(advance>0)rimForward++;}
                if(rim.Y<-.4f&&lastRim.Y<-.4f){rimBottom++;slip=Math.Max(slip,Math.Abs(travel.Length()+advance));}
            }
            lastRim=rim;lastAxle=axleAt;
        }
        float rampDamage=rampHp-g.Player.Health;var rampEnd=g.Player.GlobalPosition;bool rampFinished=!humpWagon.Body.Visible;
        Check(rimHi-rimLo>.8f&&rimTop>20&&rimForward==rimTop&&rimBottom>20&&slip<.025f,
            $"a rim swings {rimHi-rimLo:F2} m: on the straight its top advances relative to the axle in {rimForward}/{rimTop} samples and its bottom slips at most {slip:F3} m per frame ({rimBottom} samples)");
        Check(rollSamples>250&&treadSamples>1500&&worstOverlap>.03f&&worstAcross>.98f&&worstTilt<.05f&&worstLift<.06f,
            $"every tread rides the head of its own rail through the whole roll, both legs and the bend ({worstOverlap:F3} m overlap, {worstAcross:F3} across the axle, {worstTilt:F3} tilt, {worstLift:F3} m off the head, {treadSamples} samples)");
        Check(hangerOutside<.04f&&hangerGap<.08f,$"the moving axle hangers stay under the rigid wagon chassis through the bend ({hangerOutside:F3} m outside, {hangerGap:F3} m vertical gap)");
        Check(rigidTurn<.01f,$"the wagon's body parts never turn while it rolls ({rigidTurn:F3} rad)");
        Check(worstEnd<.12f&&worstCentre<.85f&&overhang<1.2f,
            $"the wagon's ends ride Siding 2's drawn line through its bend, {worstEnd:F2} m off the rails at most and {worstCentre:F2} m of chord at the corner; past the rails' end its leading end overhangs {overhang:F2} m ({rollSamples} samples)");
        g.Arm();
        Check(humpWagon.Body.Transform.IsEqualApprox(humpWagon.Rest)&&axles.All(a=>a.Transform.IsEqualApprox(a.GetMeta("parked").AsTransform3D()))&&rigid.All(r=>r.Rotation.Length()<.001f)
            &&wheels.All(w=>w.Transform.IsEqualApprox(w.GetMeta("parked").AsTransform3D())),
            "a re-arm puts every axle and wheel back to its full built transform, the body still");
        // The genuine walking route to the trigger, for the strike itself.
        Place(g.Player,On(new(617.5f,-149)));await Frames(5);
        g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;
        await Walk((616,-146),(610,-145),(600,-145),(592,-143),(586,-138),(581,-135.3f));
        for(int i=0;i<520&&humpWagon.Body.Visible;i++)await Frames(1);
        Check(g.Sprung.Contains(humpWagon.Name)&&!humpWagon.Body.Visible&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f,
            $"the wagon comes down Siding 2 onto her at the foot of its run and breaks, striking like a patrol ({hp-g.Player.Health:F0})");
        Check(rampFinished&&rampCrossing&&rampEnd.Y>9.5f&&Math.Abs(rampDamage)<.01f,
            $"the wagon passes and breaks without striking Mio on the ramp ({rampEnd}, crossing on floor: {rampCrossing}, {rampDamage:F0} taken)");
        await Walk((586,-138),(592,-143),(600,-145),(610,-145),(616,-146),(617.5f,-149));
        // The signal room's duty roster is the plan's non-interactive placeholder: a board inside the room on its north wall, merged and
        // with no collider or prompt. Walk to it first, then back to the key.
        await WalkTo(new(618,-157.6f));await Frames(5);
        var roster=g.World.FindChildren("Signal room duty roster*","MeshInstance3D",true,false).Cast<MeshInstance3D>().ToArray();
        Check(roster.Length==8&&roster.All(n=>!n.Visible)&&roster.All(n=>!n.GetChildren().OfType<CollisionObject3D>().Any())
            &&g.Player.IsOnFloor()&&g.Interaction()==("",""),
            $"the signal room's duty roster is a merged, non-colliding, non-interactive placeholder on its north wall ({roster.Length} pieces)");
        using(var rosterRay=PhysicsRayQueryParameters3D.Create(new(618,7.85f,-157.5f),new(618,7.85f,-160),1))
        {var hit=g.GetWorld3D().DirectSpaceState.IntersectRay(rosterRay);Check(hit.Count>0&&hit["collider"].As<Node>().Name=="Station footprint Signal room north wall","the roster has no collider; the room's north wall stands behind it");}
        await WalkTo(new(618,-153.5f));await Frames(5);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z<-151.4f&&g.Interaction()==("repair",Localization.T("Parcels key").ToUpperInvariant()),
            $"inside the old signal room the parcels key is within reach {g.Player.GlobalPosition}");
        await Tap(Key.E);await Frames(2);
        Check(!parcelsKey.Visible&&g.Player.Inventory.Count("parcels_key")==1&&g.ToastTitle=="Parcels key"&&g.Objective=="Reach the parcels door",
            "taking the key on the mapped E puts it in her key items, and the objective turns to the parcels door");
        // Back along the drawn return: out of the room, west along the yard's deep row, north up the dock corridor to S1's yard side, whose
        // gate is still shut. The parcels door is unlocked from the bay first, so S1 is proved a way through and not a second key gate.
        await WalkTo(new(618,-150.2f));await Walk((610,-150.2f),(608,-152.4f),(580,-152.4f),(570,-152.4f),(564,-150),(561,-146),(561,-138),(561,-132),(562,-109.3f));
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z>-110.2f&&g.Interaction()==("ladder",Localization.T("GATE")),
            $"the dock corridor climbs back to S1's yard side, where its shut gate waits {g.Player.GlobalPosition}");
        Check(!g.Opened.Contains(World.S1Name)&&Shut(s1),"S1 is still shut while she carries the key");
        // The bay's mouth, then the door, with S1 shut throughout: the key alone opens it.
        await Walk((560.5f,-109),(559.2f,-112),(559.2f,-120),(559.2f,-129));await Frames(5);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.X<560.5f&&g.Mode==GameMode.Playing&&g.Player.Free&&g.Interaction()==("",Localization.T("PARCELS DOOR")),
            $"the bay's fence turns her in to the parcels door, within its reach, with Mio free to act {g.Player.GlobalPosition}");
        // On the mapped E the key opens it and she goes in at the parcels room, the key kept; straight back out through the same door, she
        // stands in the bay again, clear of its reach. Leg 1's walk inside comes after the Forecourt's rest, below.
        await Tap(Key.E);bool unlocked=g.Opened.Contains(World.ParcelsDoorRow.Name);await Frames(8);
        Check(unlocked&&g.InsideStation&&!g.World.Visible&&g.Station.Visible&&g.Player.Inventory.Count("parcels_key")==1&&g.Mode==GameMode.Playing&&Shut(s1)&&g.ToastTitle!="TO BE CONTINUED",
            $"on the mapped E the key opens the parcels door with S1 shut and takes her in at the parcels room, keeping the key {g.Player.GlobalPosition}");
        await WalkTo(new(Hoshikawa.World.StationPoint(124.3f,10,Hoshikawa.World.F1).X,Hoshikawa.World.StationPoint(124.3f,10,Hoshikawa.World.F1).Z));
        Check(g.Interaction()==("",Localization.T("PARCELS DOOR")),"inside, the parcels door leads back out");
        await Tap(Key.E);await Frames(8);
        var bayLanding=Hoshikawa.World.StationExits.Single(e=>e.Name=="PARCELS DOOR").Out;
        Check(!g.InsideStation&&g.World.Visible&&!g.Station.Visible&&g.Player.IsOnFloor()&&g.Region==World.StationName&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(bayLanding)<.5f
            &&g.Interaction().Label==""&&g.Objective=="Reach the parcels door"&&g.ObjectivePosition==World.DoorPoint(World.ParcelsDoorRow),
            $"and through it she is back in the bay, clear of the door's reach, the objective still marking it as the way in {g.Player.GlobalPosition}");
        // Back up the corridor to S1's yard side and open it there, one-way and with real input, then walk out on the drawn way.
        await Walk((559.2f,-112),(560.5f,-109),(562,-109.3f));await Frames(5);
        Check(g.Player.IsOnFloor()&&g.Interaction()==("ladder",Localization.T("GATE"))&&Shut(s1),"back at S1's yard side its shut gate still waits");
        await Tap(Key.E);await Frames(130);
        Check(g.Opened.Contains(World.S1Name)&&Down(s1),"from the freight yard S1 opens on the mapped E, and its leaf swings out over the road");
        Check(g.ToastTitle=="SHORTCUT OPENED"&&g.Interaction().Icon!="ladder","and its prompt goes once it is open");
        bool S1RayBlocked(float x){using var r=PhysicsRayQueryParameters3D.Create(new(x,6.6f,-109),new(x,6.6f,-107),1);return g.GetWorld3D().DirectSpaceState.IntersectRay(r).Count>0;}
        var s1ClearSamples=Enumerable.Range(0,40).Select(i=>560.05f+i*.1f).ToArray();
        Check(s1ClearSamples.All(x=>!S1RayBlocked(x))&&S1RayBlocked(559.95f)&&S1RayBlocked(564.05f),
            "with S1 open its posts sit in the fence wings and the full 4 m aperture (560..564) is clear");
        // Out through the open gate onto the service road, then the arcade's pouch: the station's own, and the prologue's fourth.
        await Walk((562,-105.5f));await Frames(5);
        Check(g.Player.IsOnFloor()&&g.Player.GlobalPosition.Z>-107.6f,$"the open S1 lets her walk from the yard out onto the service road {g.Player.GlobalPosition}");
        // The approved arcade approach, on her own feet: back up the service road, across the forecourt to the shop row's eastern gap,
        // through it into the covered way, then along it past the two dormant scouts to the pouch.
        await Walk((562,-96),(562,-80),(556,-74),(544,-70),(530,-64),(516,-56),(504,-50),(492,-46),(486,-45),(480,-44),(480,-41),(480,-38),(480,-33));
        Check(g.Player.IsOnFloor()&&g.Region==World.StationName&&g.Player.GlobalPosition.Z is >-38 and <-29&&g.Player.GlobalPosition.X<490,
            $"through the shop row's eastern gap Mio walks the covered arcade {g.Player.GlobalPosition}");
        // The arcade's two scouts lie dormant in the station's register: one woken from its front comes for her, and one struck from behind
        // shuts down before it rises. A station robot pays the same stardust as the maze's.
        var arcadeSleeper=stationRobots.First(e=>e.Sleeps!=null&&Math.Abs(e.Home.X-462)<.5f);
        arcadeSleeper.SetPhysicsProcess(true);arcadeSleeper.CollisionLayer=4;
        g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;
        await WalkTo(new(462,-31));await Frames(8);
        Check(!arcadeSleeper.Asleep,$"walking up in front of the arcade's first scout wakes it ({arcadeSleeper.State})");
        for(int i=0;i<180&&arcadeSleeper.State is "ASLEEP" or "STAGGER" or "RECOVER" or "PATROL";i++)await Frames(1);
        Check(arcadeSleeper.State is "PURSUE" or "WINDUP" or "STRIKE",$"and comes for her in the covered way ({arcadeSleeper.State})");
        int stationPurse=g.Player.Growth.Stardust;arcadeSleeper.Execute();
        Check(arcadeSleeper.Dead&&g.Player.Growth.Stardust==stationPurse+Stats.ScoutReward,$"a station scout shuts down for {Stats.ScoutReward} stardust");
        var arcadeBackstab=stationRobots.First(e=>e.Sleeps!=null&&Math.Abs(e.Home.X-512)<.5f);
        arcadeBackstab.SetPhysicsProcess(true);arcadeBackstab.CollisionLayer=4;
        // Behind it is its north side: she comes round the way's far edge so the approach stays within its back's arc the whole way in.
        await WalkTo(new(500,-37.4f));await WalkTo(new(512,-37.4f));await WalkTo(new(512,-36.2f));
        g.Player.Model.Rotation=new(0,Mathf.Atan2(arcadeBackstab.Forward.X,arcadeBackstab.Forward.Z),0);await Frames(15);
        Check(arcadeBackstab.Asleep&&g.Player.CanShutDown(arcadeBackstab),"the arcade's second scout, come at from behind, stays down");
        await Press("attack",2);await Frames(20);
        Check(arcadeBackstab.Dead,"and her attack shuts it down before it wakes");
        for(int i=0;i<90&&!g.Player.Free;i++)await Frames(1);
        foreach(var e in new[]{arcadeSleeper,arcadeBackstab}){e.SetPhysicsProcess(false);e.CollisionLayer=0;}
        // Along the covered way to the pouch, still on her own feet, and its E.
        var arcade=g.World.GetNode<Node3D>("Arcade pouch");var arcadeStand=arcade.GlobalPosition+Vector3.Back*1.3f;
        await WalkTo(new(arcadeStand.X,arcadeStand.Z));await Frames(8);
        Check(g.Player.IsOnFloor()&&g.Interaction()==("remedy",Localization.T("Remedy pouch").ToUpperInvariant()),$"the arcade's pouch waits on its barrel at the covered way's end {g.Player.GlobalPosition}");
        await Tap(Key.E);await Frames(2);
        Check(!arcade.Visible&&bag.Count("pouch")==4&&bag.Capacity("remedy")==7&&bag.Count("remedy")==7,
            $"the arcade's pouch is the prologue's fourth, raising the remedies Mio carries to seven and filling them (pouches {bag.Count("pouch")}, capacity {bag.Capacity("remedy")}, remedies {bag.Count("remedy")})");
        // What the real Vitals() draw emitted, at the draw calls themselves: seven filled remedy icons and the H cap's own rect, each
        // inside the vitals panel (36..342 by the panel's own edges) and clear of one another, with the last icon's outer edge left of the cap.
        await Frames(3);
        var iconAt=g.Hud.RemedyDrawAt;var iconSize=g.Hud.RemedyDrawSize;var iconTint=g.Hud.RemedyDrawTint;var cap=g.Hud.RemedyHcap;
        int icons=Math.Min(iconAt.Count,Math.Min(iconSize.Count,iconTint.Count));
        bool InPanel(Rect2 r)=>r.Position.X>=36&&r.End.X<=342&&r.Position.Y>=g.Hud.CanvasHeight-132&&r.End.Y<=g.Hud.CanvasHeight-38;
        var rects=Enumerable.Range(0,icons).Select(i=>new Rect2(iconAt[i]-Vector2.One*iconSize[i]/2,Vector2.One*iconSize[i])).ToArray();
        float lastEdge=icons>0?rects.Max(r=>r.End.X):0;
        bool apart=icons>0&&rects.Zip(rects.Skip(1)).All(p=>p.Second.Position.X>=p.First.End.X-.001f);
        bool sized=icons>0&&rects.All(r=>r.Size.X>0&&r.Size.Y>0)&&cap.Size.X>0&&cap.Size.Y>0;
        Check(bag.Capacity("remedy")==7&&icons==7&&iconTint.All(c=>c.A>.9f)&&apart&&sized
            &&rects.All(InPanel)&&InPanel(cap)&&cap.Size.X>0&&cap.Position.X>lastEdge&&cap.End.X<398f-54f,
            $"the Vitals draw emitted seven filled remedies and the H cap at the draw calls: {icons} icons, last edge {lastEdge:F1}, cap {cap}, all inside the panel and apart");
        // A defeat on the station before its own Starwell: she wakes at the Court she last rested at, key, gate and door's unlock kept.
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);await Frames(2);
        bool stationFelled=g.Mode==GameMode.Defeated;float stationPitch=g.CameraPitch;g.Retry();await Frames(1);
        Check(stationFelled&&g.RestedAt==2&&g.Player.GlobalPosition.DistanceTo(On(courtWell+new Vector2(0,2)))<.5f&&g.ToastTitle=="BACK AT THE STARWELL",
            $"a defeat on the station brings Mio back to the Court, its own checkpoint's toast intact {g.ToastTitle} ({g.Player.GlobalPosition})");
        Check(g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo(g.Player.GlobalPosition+Vector3.Up*1.35f)<12f
            &&Math.Abs(g.CameraPitch-stationPitch)<.001f&&g.CameraYaw==0&&g.ArrivalLift==0,
            $"Retry on the station puts the camera at the Court's follow position on its first visible frame, not crossing the map ({g.GetViewport().GetCamera3D().GlobalPosition})");
        await Frames(4);
        Check(g.Player.Inventory.Count("parcels_key")==1&&g.Opened.Contains(World.S1Name)&&g.Opened.Contains(World.ParcelsDoorRow.Name)&&Down(s1),
            "the parcels key, S1 and the unlocked door all come through the defeat");
        // Both station loads sprung again with no rest since that Retry: the Forecourt's rest has to be what re-arms them, so they are
        // triggered afresh here and checked still sprung immediately before the mapped E at the well.
        Place(g.Player,On(new(377,-133)));await Frames(10);
        for(int i=0;i<90&&!g.Sprung.Contains(stationDrums.Name);i++)await Frames(1);
        Place(g.Player,On(new(581,-135.3f)));await Frames(10);
        for(int i=0;i<90&&!g.Sprung.Contains(humpWagon.Name);i++)await Frames(1);
        Check(g.Sprung.Contains(stationDrums.Name)&&g.Sprung.Contains(humpWagon.Name),
            $"both station loads are sprung again before the Forecourt rest ({string.Join(", ",g.Sprung)})");
        // The station's Starwell is the Forecourt's; resting there sets it as the checkpoint and its respawn spot is clear.
        var forecourt=Hoshikawa.World.SavePoints[4].At;Check(Hoshikawa.World.SavePoints[4]==("Forecourt",forecourt,null)&&Hoshikawa.World.RegionAt(new Vector3(forecourt.X,0,forecourt.Y))==Hoshikawa.World.StationName,"the Forecourt's well is the station's checkpoint, the fifth Starwell");
        Place(g.Player,On(forecourt+new Vector2(2,0)));await Frames(10);
        Check(g.Player.IsOnFloor()&&g.Interaction()==(Hud.StardustIcon,Localization.T(Hoshikawa.World.SavePointName).ToUpperInvariant())&&g.GetNode<OmniLight3D>("Save point light Forecourt").GlobalPosition.DistanceTo(new(forecourt.X,g.Player.GlobalPosition.Y,forecourt.Y))<1.5f,
            "the Forecourt's well is lit and prompts like the villages' and the maze's");
        await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.RestedAt==4,"Mio rests at the Forecourt's Starwell");await Tap(Key.Escape);
        Check(g.Player.Inventory.Count("parcels_key")==1&&g.Opened.Contains(World.S1Name)&&Down(s1)&&g.Opened.Contains(World.ParcelsDoorRow.Name),
            "resting at the Forecourt keeps the parcels key, S1 open and the parcels door unlocked");
        Check(!g.Sprung.Contains(stationDrums.Name)&&!g.Sprung.Contains(humpWagon.Name)&&stationDrums.Body.Visible&&humpWagon.Body.Visible
            &&stationDrums.Body.Position.DistanceTo(stationDrums.Rest.Origin)<.01f&&humpWagon.Body.Position.DistanceTo(humpWagon.Rest.Origin)<.01f
            &&((StaticBody3D)humpWagon.Body).CollisionLayer==1&&((StaticBody3D)stationDrums.Body).CollisionLayer==1,
            "resting at the Forecourt re-arms the station's oil drums and wagon at the heads of their runs, solid again");
        g.Player.Respawn();await Frames(10);
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-forecourt.X,g.Player.GlobalPosition.Z-(forecourt.Y+2)).Length()<.5f,"the Forecourt's respawn spot 2 m from the well is clear");
        // Resting sent every robot home and put its collider back; the Signal yard's patrols are not fought here, so they stay out of the walk.
        foreach(var e in mazeRobots)e.CollisionLayer=0;
        // A defeat away from the Forecourt, within the station, with the camera settled on her there: Retry's first frame is then read
        // against the checkpoint's own follow position, not the one she fell at, and its toast, aim and cleared reveal are read with it.
        Place(g.Player,On(new(544,-38)));await Frames(60);
        float forecourtPitch=g.CameraPitch;
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);await Frames(2);
        bool forecourtFelled=g.Mode==GameMode.Defeated;g.Retry();await Frames(1);
        Check(forecourtFelled&&g.RestedAt==4&&new Vector2(g.Player.GlobalPosition.X-forecourt.X,g.Player.GlobalPosition.Z-(forecourt.Y+2)).Length()<.5f
            &&g.ToastTitle=="BACK AT THE STARWELL",$"a defeat after resting at the Forecourt brings her back to it {g.Player.GlobalPosition}");
        Check(g.GetViewport().GetCamera3D().GlobalPosition.DistanceTo(g.Player.GlobalPosition+Vector3.Up*1.35f)<12f
            &&Math.Abs(g.CameraPitch-forecourtPitch)<.001f&&g.CameraYaw==0&&g.ArrivalLift==0&&g.RevealShare==0,
            $"Retry at the Forecourt's own Starwell follows her from its first frame, keeping her aim and no reveal ({g.GetViewport().GetCamera3D().GlobalPosition})");
        await Frames(4);
        Check(g.Player.Inventory.Count("parcels_key")==1&&g.Opened.Contains(World.S1Name)&&g.Opened.Contains(World.ParcelsDoorRow.Name)&&Down(s1),
            "and the key, S1 and the door's unlock survive that defeat too");
        foreach(var e in mazeRobots)e.CollisionLayer=0;
        // Every crossing below is taken on the mapped E. The checkpoint, every held item's count — a spent slot included, since she keeps
        // the slot when the last one goes — the key and the openings are snapshotted before the first one, so a trip that reset any of them
        // fails on the comparison rather than passing on state read after it. The remedies are spent empty and a cell is kept, so the
        // snapshot carries both a spent slot and a non-key item a reset would drop.
        string HeldItems()=>string.Join(" ",bag.Held.Select(i=>$"{i.Id}={bag.Count(i.Id)}"));
        while(bag.Take("remedy")){ }
        while(bag.Count("cell")<1)bag.Add("cell");
        var checkpoint=g.RestedAt;var heldKey=g.Player.Inventory.Count("parcels_key");var opens=g.Opened.OrderBy(n=>n).ToArray();string snapshot=HeldItems();
        Check(heldKey==1&&opens.Contains(World.S1Name)&&opens.Contains(World.ParcelsDoorRow.Name)&&Down(s1)
            &&bag.Count("remedy")==0&&bag.Count("cell")>0&&bag.Held.Count(i=>i.Kind==ItemKind.Consumable)>=2,
            $"before leaving the station: the key held, S1 open, the parcels door unlocked, and every held item with a spent slot ({snapshot})");
        // Station to Tunnel Mountain: the landing is more than 2.2 m from the door, so she steps up to it again to return.
        Place(g.Player,On(new Vector2(380,-149.5f)));await Frames(10);
        Check(g.Mode==GameMode.Playing&&g.Player.Free&&g.Interaction()==("",Localization.T("STATION TUNNEL").ToUpperInvariant()),"at the station's end of the tunnel E leads back");
        float returnAim=g.CameraPitch;await Tap(Key.E);await Frames(8);
        Check(g.ArrivalLift==0&&Math.Abs(g.CameraPitch-returnAim)<.001f&&g.GetViewport().GetCamera3D().GlobalPosition.Y<25f
            &&Mathf.Abs(Mathf.RadToDeg(Mathf.Asin(-Mathf.Clamp(g.GetViewport().GetCamera3D().GlobalBasis.Z.Y,-1,1)))-Mathf.RadToDeg(g.CameraPitch))<3f,
            $"the return travel carries no arrival reveal and keeps the player's aim ({Mathf.RadToDeg(g.CameraPitch):F1})");
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-mountainLanding.X,g.Player.GlobalPosition.Z-mountainLanding.Z).Length()<.5f&&g.Region==Hoshikawa.World.MazeName
            &&g.ToastTitle=="TUNNEL MOUNTAIN"&&g.ToastTitle!="TO BE CONTINUED"&&g.Interaction().Label=="",
            $"E there returns her to the Signal yard's mouth, facing Tunnel Mountain, with no early TO BE CONTINUED {g.Player.GlobalPosition}");
        Check(g.RestedAt==checkpoint&&g.Player.Inventory.Count("parcels_key")==heldKey&&g.Opened.OrderBy(n=>n).SequenceEqual(opens)&&Down(s1),
            "the checkpoint she left with, the key and S1's and the door's openings all survive the crossing to Tunnel Mountain");
        Check(HeldItems()==snapshot,$"and every held item comes with her, the spent slot and the cell too ({snapshot} vs {HeldItems()})");
        Check(g.Objective=="Take the station road east"&&g.ObjectivePosition==g.World.MazeEnd,
            "back in Tunnel Mountain the objective is the station road east, its marker the Signal yard's mouth, unlocked or not");
        // Tunnel Mountain to the station, on the mapped E pressed and flushed by hand: the result is read before the same frame's region
        // toast could hide a premature ending.
        Place(g.Player,On(new Vector2(134,-176)));await Frames(10);
        Check(g.Mode==GameMode.Playing&&g.Player.Free&&g.Interaction()==("",Localization.T("STATION TUNNEL").ToUpperInvariant()),"the mountain mouth still leads through");
        Input.ParseInputEvent(new InputEventKey{Keycode=Key.E,PhysicalKeycode=Key.E,Pressed=true});Input.FlushBufferedEvents();
        Check(g.ToastTitle!="TO BE CONTINUED"&&g.Mode==GameMode.Playing
            &&new Vector2(g.Player.GlobalPosition.X-stationLanding.X,g.Player.GlobalPosition.Z-stationLanding.Z).Length()<.5f,
            $"the mapped E at the mountain mouth is the tunnel's transit at once, and no ending toast stands there ({g.ToastTitle})");
        Input.ParseInputEvent(new InputEventKey{Keycode=Key.E,PhysicalKeycode=Key.E,Pressed=false});Input.FlushBufferedEvents();
        await Frames(5);
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-stationLanding.X,g.Player.GlobalPosition.Z-stationLanding.Z).Length()<.5f&&g.ToastTitle=="HOSHIKAWA STATION",
            $"the tunnel sets her down on the station's hillside {g.Player.GlobalPosition}");
        Check(g.RestedAt==checkpoint&&g.Player.Inventory.Count("parcels_key")==heldKey&&g.Opened.OrderBy(n=>n).SequenceEqual(opens)&&Down(s1),
            "and the checkpoint, the key and both openings come back with her through the tunnel to the station");
        Check(HeldItems()==snapshot,$"and every held item comes back with her, the spent slot and the cell too ({snapshot} vs {HeldItems()})");
        Check(g.Objective=="Reach the parcels door"&&g.ObjectivePosition==Hoshikawa.World.DoorPoint(Hoshikawa.World.ParcelsDoorRow),
            "on the station the objective still marks the parcels door, though it is unlocked");
        // Hoshikawa Station's inside, leg 1, in at the parcels door she unlocked, the Forecourt her checkpoint and the prologue's four pouches
        // in her bag: down the freight stair to B1, by the baggage tunnel to the Machine room's Starwell and back by the pump room and its
        // pouch, round the underground mall by its east alley's pouch and the gallery's spur to the steel plate, through the archive and up the
        // arcade stair to the concourse and the parcels counter, and through the south wing, by the kissaten's pouch, to the main doors, out
        // onto the Forecourt and back in. Its robots stand aside, as Tunnel Mountain's and the station's outside did.
        const int B1=Hoshikawa.World.B1,F1=Hoshikawa.World.F1,F2=Hoshikawa.World.F2;
        void Aside(){foreach(var e in insideRobots.Concat(stationRobots).Concat(mazeRobots)){e.SetPhysicsProcess(false);e.CollisionLayer=0;}g.Player.Invulnerable=1e9f;}
        float StationLevel(int floor)=>Hoshikawa.World.StationPoint(0,0,floor).Y;
        Vector3 Inside(float x,float z,int floor)=>Hoshikawa.World.StationPoint(x,z,floor)+Vector3.Up*.1f;
        Vector2 StationPlan(Vector2 p){var at=Hoshikawa.World.StationPoint(p,0);return new(at.X,at.Z);}
        async Task Through(params (float X,float Z)[] points)
        {
            var from=Hoshikawa.World.StationFrame(g.Player.GlobalPosition);
            foreach(var (x,z) in points){var to=new Vector2(x,z);int n=(int)Math.Ceiling(from.DistanceTo(to)/8);for(int k=1;k<=n;k++)await WalkTo(StationPlan(from.Lerp(to,(float)k/n)));from=to;}
        }
        bool Standing(int floor)=>g.InsideStation&&g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-StationLevel(floor))<.3f;
        string Spot()=>$"{Hoshikawa.World.StationFrame(g.Player.GlobalPosition)} on floor {Hoshikawa.World.StationFloor(g.Player.GlobalPosition)}";
        World.Part PartNamed(string name)=>g.World.Parts.Single(p=>p.Name==name);
        // Take the pouch on the barrel at this floor's (x, z) on E: each is one more remedy carried, refilled.
        async Task TakePouch(int pouches)
        {
            await Frames(5);Check(g.Interaction()==("remedy",Localization.T("Remedy pouch").ToUpperInvariant()),$"a station pouch waits on its barrel within reach {Spot()}");
            await Tap(Key.E);await Frames(2);
            Check(bag.Count("pouch")==pouches&&bag.Capacity("remedy")==3+pouches&&bag.Count("remedy")==3+pouches,$"she takes it, the prologue's pouch {pouches} of seven, and carries {3+pouches} remedies, refilled");
        }
        var bayDoor=new Vector2(559.2f,-129);
        Aside();Place(g.Player,On(bayDoor));await Frames(10);
        Check(g.Interaction()==("",Localization.T("PARCELS DOOR"))&&g.Opened.Contains(World.ParcelsDoorRow.Name)&&g.RestedAt==4&&bag.Count("pouch")==4&&bag.Count("parcels_key")==1,
            "back in the parcels bay the unlocked door still leads in, the Forecourt her checkpoint and four pouches held");
        Check(g.World.StationDoorBar.Visible&&g.World.StationDoorBar.IsVisibleInTree(),"the main doors are still barred outside");
        await Tap(Key.E);bool dark=g.Blackout>.9f;await Frames(8);
        Check(dark&&Standing(F1)&&!g.World.Visible&&g.Station.Visible&&g.Region==Hoshikawa.World.StationName&&g.Music.Current=="relay"
            &&g.Objective=="Open the station's main doors"&&g.ObjectivePosition==PartNamed("Main doors").From,$"E at the parcels door brings her in from black, the valley hidden behind her, to the station's parcels room under the relay road's music {Spot()}");
        var signboards=g.Station.GetChildren().OfType<Node3D>().Where(n=>n.Name.ToString().StartsWith("Signboard ")).ToArray();
        Check(signboards.Length==Hoshikawa.World.StationSigns.Length&&Hoshikawa.World.StationSigns.Length==9&&signboards.All(b=>b.GetChildren().OfType<Label3D>().Count(l=>l.Visible&&Hoshikawa.World.StationSigns.Any(s=>s.Text==l.Text))==2),
            "nine signboards hang along the station's legs in place of a minimap, lettered on both faces");
        // No two straight boxes of different colours share a visible face: the same facing in one plane, overlapping over 5 mm each way, with open
        // air 2 cm in front (a pair inside another box, as under the track bed, shows nothing). The originals stay after Merge, with their meshes.
        {
            var all=g.Station.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>().Where(n=>n.Mesh is BoxMesh&&n.MaterialOverride is BaseMaterial3D).ToArray();
            bool Straight(Basis b)=>new[]{b.X,b.Y,b.Z}.All(v=>new[]{v.X,v.Y,v.Z}.All(c=>Math.Abs(c)<.001f||Math.Abs(Math.Abs(c)-1)<.001f));
            bool Solid(Vector3 at)=>all.Any(n=>{var l=n.GlobalTransform.AffineInverse()*at;var half=((BoxMesh)n.Mesh).Size/2;return Math.Abs(l.X)<half.X&&Math.Abs(l.Y)<half.Y&&Math.Abs(l.Z)<half.Z;});
            // Air: in no box, and in a room or on a ground the cells say stands open, not in the earth the boxes leave round the building and under the track bed.
            bool Air(Vector3 at)
            {
                var cell=Hoshikawa.World.StationCellAt(Hoshikawa.World.StationFrame(at));if(Solid(at))return false;
                for(int floor=B1;floor<=F2;floor++){float low=StationLevel(floor)+Hoshikawa.World.StationLevels[floor-B1][cell.X,cell.Y];if(Hoshikawa.World.StationCells[floor-B1][cell.X,cell.Y]!=Hoshikawa.World.Rock&&at.Y>low&&at.Y<low+Hoshikawa.World.Ceiling)return true;}
                // Outside the building the shed stands open from the ground to its roof, over the old cars' roofs too.
                return !Hoshikawa.World.StationBuilding.HasPoint(Hoshikawa.World.StationFrame(at))&&Hoshikawa.World.StationCells[F1-B1][cell.X,cell.Y]!=Hoshikawa.World.Rock&&at.Y>StationLevel(F1)+Hoshikawa.World.StationLevels[F1-B1][cell.X,cell.Y]&&at.Y<StationLevel(F1)+Hoshikawa.World.Storey+Hoshikawa.World.Ceiling;
            }
            var faces=new Dictionary<(int Axis,int Side,int Slot),List<(MeshInstance3D Box,float At,float[] Low,float[] High)>>();
            foreach(var n in all.Where(n=>Straight(n.GlobalBasis)))
            {
                var size=((BoxMesh)n.Mesh).Size;var b=n.GlobalBasis;var half=(b.X.Abs()*size.X+b.Y.Abs()*size.Y+b.Z.Abs()*size.Z)/2;var c=n.GlobalPosition;
                for(int axis=0;axis<3;axis++)foreach(int side in new[]{-1,1})
                {
                    int u=(axis+1)%3,v=(axis+2)%3;float at=c[axis]+side*half[axis];var key=(axis,side,(int)Math.Floor(at*100));
                    if(!faces.TryGetValue(key,out var list))faces[key]=list=new();
                    list.Add((n,at,new[]{c[u]-half[u],c[v]-half[v]},new[]{c[u]+half[u],c[v]+half[v]}));
                }
            }
            var shared=new List<string>();
            foreach(var ((axis,side,slot),list) in faces)
            {
                var next=faces.GetValueOrDefault((axis,side,slot+1))??new();int ua=(axis+1)%3,va=(axis+2)%3;
                for(int i=0;i<list.Count;i++)foreach(var b in list.Skip(i+1).Concat(next))
                {
                    var a=list[i];if(a.Box==b.Box||Math.Abs(a.At-b.At)>.002f||((BaseMaterial3D)a.Box.MaterialOverride).AlbedoColor.IsEqualApprox(((BaseMaterial3D)b.Box.MaterialOverride).AlbedoColor))continue;
                    float u0=Math.Max(a.Low[0],b.Low[0]),u1=Math.Min(a.High[0],b.High[0]),v0=Math.Max(a.Low[1],b.Low[1]),v1=Math.Min(a.High[1],b.High[1]);
                    if(u1-u0<=.005f||v1-v0<=.005f)continue;
                    // Sampled a cell apart, coarser over a very wide overlap, a room's air being perhaps only a part of it, and no further apart than the
                    // overlap is wide, so that a strip thinner than a cell is sampled too.
                    bool open=false;float grain=Math.Max(Hoshikawa.World.StationCell,MathF.Sqrt((u1-u0)*(v1-v0)/4000)),gu=Math.Min(grain,u1-u0),gv=Math.Min(grain,v1-v0);
                    for(float fu=u0+gu/2;fu<u1&&!open;fu+=gu)for(float fv=v0+gv/2;fv<v1&&!open;fv+=gv){var p=Vector3.Zero;p[axis]=a.At+side*.02f;p[ua]=fu;p[va]=fv;open=Air(p);}
                    if(open)shared.Add($"{a.Box.Name} and {b.Box.Name} face {"xyz"[axis]}{(side<0?'-':'+')} at {a.At:F3} over {u0:F2}..{u1:F2} by {v0:F2}..{v1:F2}");
                }
            }
            Check(shared.Count==0,$"no two straight boxes of different colours share a visible face in the station's {all.Length} boxes: {string.Join("; ",shared.Take(8))}");
            // Each stair's slab runs from its foot's floor to its top's with its upper face's ends on both surfaces, and neither floor has a lip where it meets them.
            var lips=new List<string>();
            foreach(var stair in Hoshikawa.World.StationStairs)
            {
                var flight=g.Station.GetNode<MeshInstance3D>(stair.Name);Vector3 summit=Hoshikawa.World.StationPoint(stair.Top,stair.Floor+1),foot=Hoshikawa.World.StationPoint(stair.Foot,stair.Floor),run=new Vector3(summit.X-foot.X,0,summit.Z-foot.Z).Normalized();
                var face=flight.GlobalPosition+flight.GlobalBasis.Y*.2f;var end=flight.GlobalBasis.Z*((BoxMesh)flight.Mesh).Size.Z/2;var (high,low)=face.Y+end.Y>face.Y-end.Y?(face+end,face-end):(face-end,face+end);
                if(high.DistanceTo(summit)>.002f||low.DistanceTo(foot)>.002f||Math.Abs(g.Floor(summit+run*.05f)-summit.Y)>.002f||Math.Abs(g.Floor(foot-run*.05f)-foot.Y)>.002f)
                    lips.Add($"{stair.Name} (top {high.DistanceTo(summit):F3} m off, {g.Floor(summit+run*.05f)-summit.Y:F3} over its floor; foot {low.DistanceTo(foot):F3} m off, {g.Floor(foot-run*.05f)-foot.Y:F3} over its floor)");
            }
            Check(lips.Count==0,$"each of the nine stairs meets the floors at its top and its foot flush, without a lip: {string.Join("; ",lips)}");
            // The two Starwells with a floor over or under them in reach are shadowed, so their light stays on its own floor; the others are not.
            Check(new[]{"Machine room","Lobby"}.All(place=>g.GetNode<OmniLight3D>("Save point light "+place).ShadowEnabled)&&new[]{"Platform 2","Forecourt","Hoshikawa"}.All(place=>!g.GetNode<OmniLight3D>("Save point light "+place).ShadowEnabled),"the Machine room's and the Lobby's Starwell lights cast shadows and stay on their floors; platform 2's and the outdoor ones cast none");
        }
        // The parcels counter, the second shortcut, is shut from the parcels room's side, and the parcels door leads back out.
        await Through((112,7),(107.4f,7));
        Check(g.Interaction()==("ladder",Localization.T("GATE")),"the parcels counter's gate stands shut in the parcels room's west wall");
        g.Interact();Check(!g.Opened.Contains("Parcels counter")&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&!await Head(StationPlan(new(100,7)),true,120),"and it will not open from the parcels room's side");
        await Through((112,8),(122,10),(124.3f,10));Check(g.Interaction()==("",Localization.T("PARCELS DOOR")),"the parcels door leads back out");
        g.Interact();await Frames(5);
        Check(!g.InsideStation&&g.World.Visible&&!g.Station.Visible&&g.Region==Hoshikawa.World.StationName&&g.Player.IsOnFloor()&&g.Interaction().Label==""
            &&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(bayLanding)<.5f,$"and through it she is back in the parcels bay, clear of the door {g.Player.GlobalPosition}");
        // A defeat inside before she has rested there brings her back to the last Starwell she rested at, the Forecourt's, outside.
        Place(g.Player,On(bayDoor));await Frames(5);await Tap(Key.E);await Frames(5);
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&!g.InsideStation&&g.World.Visible&&!g.Station.Visible&&g.Player.GlobalPosition.DistanceTo(On(forecourt+new Vector2(0,2)))<.5f&&g.ToastTitle=="BACK AT THE STARWELL"&&g.Camera.GlobalPosition.DistanceTo(g.Player.GlobalPosition)<12,
            "a defeat in the station before she rests in it brings her back out to the Forecourt's Starwell, the valley shown again and the camera with her");
        Aside();Place(g.Player,On(bayDoor));await Frames(5);await Tap(Key.E);await Frames(5);
        await Through((109,12),(109,18),(110.5f,21),(110.5f,23),(110.5f,28),(110.5f,33.5f));
        Check(Standing(B1),$"through the freight office and down the freight stair to B1's freight lift hall {Spot()}");
        // Two ways on to the Machine room. By the baggage tunnel the luggage cart rolls at her along B1's floor as she comes in from the hall.
        var cart=PartNamed("Luggage cart");g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;float astray=0;
        await Through((106,33.5f),(106,28),(102.6f,28));await WalkTo(new(cart.To.X,cart.To.Z),false);
        for(int i=0;i<400&&cart.Body.Visible;i++){await Frames(1);if(g.Sprung.Contains(cart.Name))astray=Math.Max(astray,Math.Abs(cart.Body.GlobalPosition.Y-StationLevel(B1)));}
        Check(g.Sprung.Contains(cart.Name)&&!cart.Body.Visible&&astray<.05f&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f,$"the luggage cart rolls down the baggage tunnel on B1's floor at her and strikes like a patrol ({hp-g.Player.Health:F0}, {astray:F2} m off the floor)");
        g.Player.Invulnerable=1e9f;
        await Through((75,28),(75,24),(75,20),(76,16));
        int machine=Array.FindIndex(Hoshikawa.World.SavePoints,s=>s.Place=="Machine room");var machineWell=Hoshikawa.World.SavePoints[machine].At;
        Place(g.Player,new(machineWell.X-2,StationLevel(B1)+.1f,machineWell.Y));await Frames(10);
        Check(machine==5&&Hoshikawa.World.SavePoints.Length==8&&Standing(B1)&&g.Interaction().Icon==Hud.StardustIcon&&g.GetNode<OmniLight3D>("Save point light Machine room").GlobalPosition.DistanceTo(new(machineWell.X,StationLevel(B1)+1.15f,machineWell.Y))<.01f,
            $"along the baggage tunnel to the Machine room, whose Starwell is lit on B1's floor {Spot()}");
        await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.RestedAt==machine&&cart.Body.Visible,"Mio rests at it, which puts the cart back");await Tap(Key.Escape);Aside();
        // The concourse lies over the Machine room: lock-on passes over the robots up there, out of her reach through the ceiling.
        var overhead=insideRobots.Count(e=>Hoshikawa.World.StationFloor(e.GlobalPosition)==F1&&e.GlobalPosition.DistanceTo(g.Player.GlobalPosition)<18);g.ToggleLock();
        Check(overhead>0&&(g.Locked==null||Hoshikawa.World.StationFloor(g.Locked.GlobalPosition)==B1),$"lock-on in the Machine room passes over the {overhead} robots on the concourse overhead");g.Locked=null;
        // Neither the Starwell nor the mall's trolley answers her on the floor above them.
        var trolley=PartNamed("Shopping trolley");
        Place(g.Player,Inside(Hoshikawa.World.MachineWell.X-2,Hoshikawa.World.MachineWell.Y,F1));await Frames(10);
        Check(Standing(F1)&&!g.AtSavePoint&&g.Interaction().Icon!=Hud.StardustIcon,$"over it on the concourse the Starwell does not answer her {Spot()}");
        Place(g.Player,Inside(trolley.To.X-Hoshikawa.World.StationAt.X,Hoshikawa.World.StationAt.Z-trolley.To.Z,F1));await Frames(20);
        Check(Standing(F1)&&!g.Sprung.Contains(trolley.Name),$"nor does the trolley in the mall below the food hall {Spot()}");
        // The other way, by the flooded pump room, where a drone keeps to B1's floor, not the concourse's over it.
        var pumpDrone=insideRobots.Single(e=>Hoshikawa.World.StationFrame(e.Home).DistanceTo(new(98,12))<.1f);
        Place(g.Player,Inside(80,11,B1));await Frames(5);pumpDrone.SetPhysicsProcess(true);await Frames(60);
        Check(Math.Abs(pumpDrone.GlobalPosition.Y-StationLevel(B1)-Enemy.Hover)<.15f,$"the pump room's drone hovers over B1's floor ({pumpDrone.GlobalPosition.Y-StationLevel(B1):F2} m)");
        pumpDrone.Execute();await Frames(40);
        Check(Math.Abs(pumpDrone.Model.GlobalPosition.Y-StationLevel(B1))<.05f,$"and shut down it drops onto it ({pumpDrone.Model.GlobalPosition.Y-StationLevel(B1):F2} m)");pumpDrone.Reset();Aside();
        Place(g.Player,Inside(80,11,B1));await Frames(5);
        await Through((85,10.8f),(95,10.8f),(100.5f,10.8f));await TakePouch(5);
        await Through((100.5f,5),(114,5),(114,8),(114,23),(114,26));
        Check(Standing(B1),$"the pump room's way runs through its water, along the gallery's east end and up the lift corridor to the freight lift hall {Spot()}");
        // West along the gallery from the Machine room to the steel plate, which will not go down from this side.
        var plate=PartNamed("Steel plate");Place(g.Player,Inside(76,11,B1));await Frames(5);
        await Through((76,8),(76,5),(67,5));
        Check(g.Interaction()==("ladder",Localization.T("PLATE")),"the steel plate stands across the cable gallery west of the Machine room");
        g.Interact();Check(!g.Opened.Contains(plate.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&!await Head(StationPlan(new(56,5)),true,120),"and it will not go down from the Machine room's side");
        // Round the underground mall: in at the north alley's east half, down the cross alleys to the south alley, where the trolley rolls at
        // her, west along it and back up to the north alley's west half and the gallery.
        await Through((70,3),(70,-6),(84,-6),(84,-19),(110,-19),(110,-32),(122,-32),(122,-27.4f));await TakePouch(6);
        await Through((122,-32),(110,-32),(102.6f,-32));await WalkTo(new(trolley.To.X,trolley.To.Z),false);astray=0;
        for(int i=0;i<400&&trolley.Body.Visible;i++){await Frames(1);if(g.Sprung.Contains(trolley.Name))astray=Math.Max(astray,Math.Abs(trolley.Body.GlobalPosition.Y-StationLevel(B1)));}
        Check(g.Sprung.Contains(trolley.Name)&&!trolley.Body.Visible&&astray<.05f,$"down to the mall's south alley, where the shopping trolley rolls at her along B1's floor ({astray:F2} m off it)");
        await Through((94,-32),(32,-32),(32,-19),(6,-19),(6,-6),(12,-6),(12,5));
        Check(Standing(B1),$"west along the south alley and up through the mall's west half to the cable gallery {Spot()}");
        await Through((40,5),(60,5));Check(g.Interaction()==("ladder",Localization.T("PLATE")),"along the gallery's spur east to the steel plate's west side");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(plate.Name)&&Down(plate),"pushed down from the west, the plate falls across the gallery, the first shortcut");
        await WalkTo(StationPlan(new(70,5)));Check(Standing(B1),$"and she walks over it to the Machine room's end of the gallery {Spot()}");
        // North through the boiler room, the archive's zigzag of stacks and the arcade, and up its stair to the waiting room.
        await Through((40,5),(12,5),(12,8),(12,12),(16,16),(21,16),(24,16),(24,30),(28,30),(28,11),(32,11),(32,14),(36,14),(37,12),(40,12),(40,13.5f),(40,21.5f),(40,23));
        Check(Standing(F1),$"through the boiler room, the archive's stacks and the arcade, and up its stair to the waiting room {Spot()}");
        // Over the concourse a drone keeps to 1F's floor, not B1's under it.
        await Through((44,23),(44,14),(54,8),(78,8));
        var concourseDrone=insideRobots.Single(e=>Hoshikawa.World.StationFrame(e.Home).DistanceTo(new(82,16))<.1f);concourseDrone.SetPhysicsProcess(true);await Frames(60);
        Check(Math.Abs(concourseDrone.GlobalPosition.Y-StationLevel(F1)-Enemy.Hover)<.15f,$"the concourse's drone hovers over 1F's floor ({concourseDrone.GlobalPosition.Y-StationLevel(F1):F2} m)");
        concourseDrone.Execute();await Frames(40);
        Check(Math.Abs(concourseDrone.Model.GlobalPosition.Y-StationLevel(F1))<.05f,"and shut down it drops onto it, not through to B1");concourseDrone.Reset();Aside();
        // The parcels counter opens from the concourse.
        var counter=PartNamed("Parcels counter");
        await Through((97,8),(102.6f,7));Check(g.Interaction()==("ladder",Localization.T("GATE")),"the parcels counter's gate at the concourse's east end");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(counter.Name)&&Down(counter),"from the concourse's side it swings open, the second shortcut");
        await WalkTo(StationPlan(new(109,7)));Check(Standing(F1)&&Hoshikawa.World.StationRoomAt(Hoshikawa.World.StationFrame(g.Player.GlobalPosition),F1)?.Name=="Parcels room",$"through to the parcels room {Spot()}");
        // South through the south hall, whose fire shutter to the entrance hall is shut from its side, the left luggage office, the food hall
        // and the entrance hall to the main doors.
        var doors=PartNamed("Main doors");
        await Through((100,8),(78,8),(66,3),(66,-6),(60,-8),(53,-8),(47.6f,-10));await TakePouch(7);
        // Seven pouches are all the prologue holds, and the vitals panel draws all ten remedies they carry, clear of one another and the H cap.
        await Frames(3);
        var tenAt=g.Hud.RemedyDrawAt;var tenSize=g.Hud.RemedyDrawSize;var tenCap=g.Hud.RemedyHcap;
        var tenRects=Enumerable.Range(0,Math.Min(tenAt.Count,tenSize.Count)).Select(i=>new Rect2(tenAt[i]-Vector2.One*tenSize[i]/2,Vector2.One*tenSize[i])).ToArray();
        Check(bag.Capacity("pouch")==7&&tenRects.Length==10&&tenRects.All(InPanel)&&tenRects.Zip(tenRects.Skip(1)).All(p=>p.Second.Position.X>=p.First.End.X-.001f)&&InPanel(tenCap)&&tenCap.Position.X>tenRects.Max(r=>r.End.X),
            $"seven pouches fill the bag, and the vitals panel draws all ten remedies and the H cap inside it and apart ({tenRects.Length} icons, cap {tenCap})");
        await Through((53,-8),(60,-8),(66,-6),(67,-20.6f));
        Check(g.Interaction()==("ladder",Localization.T("SHUTTER")),"the fire shutter closes the south hall's south end");
        g.Interact();Check(!g.Opened.Contains(doors.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&!await Head(StationPlan(new(67,-30)),true,120),"and it will not rise from the south hall's side");
        await Through((72,-6),(81,-6),(99,-6),(99,-13),(88,-15),(88,-19),(88,-22),(121,-22),(121,-30),(84,-30),(76,-30),(66,-32.8f));
        Check(Standing(F1)&&g.Interaction()==("ladder",Localization.T("SHUTTER"))&&g.Objective=="Open the station's main doors",$"round by the left luggage office and the food hall to the entrance hall and the main doors' shutters {Spot()}");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(doors.Name)&&doors.Body.Position.DistanceTo(doors.Rest.Origin+Vector3.Up*doors.Open)<.01f&&g.Objective=="Climb the grand stair"&&g.ObjectivePosition==Hoshikawa.World.StationPoint(Hoshikawa.World.GrandStairFoot,F1),
            "from the entrance hall the main doors' shutters roll up, the fire shutter with them, and the objective turns to the grand stair");
        await Through((66,-28),(66,-20),(66,-6),(66,3),(78,8),(98,8));await Frames(5);
        Check(g.ToastTitle!="TO BE CONTINUED"&&g.Objective=="Climb the grand stair",$"back through the fire shutter to the concourse, where the grand stair stands open {Spot()}");
        // A defeat now brings her back to the Machine room's Starwell, inside, the doors she opened still open.
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&Standing(B1)&&!g.World.Visible&&g.Station.Visible&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(machineWell+new Vector2(0,2))<.5f&&g.ToastTitle=="BACK AT THE STARWELL"
            &&new[]{plate,counter,doors}.All(p=>g.Opened.Contains(p.Name)),$"a defeat now brings her back to the Machine room's Starwell inside, the three shortcuts still open {Spot()}");
        Aside();Place(g.Player,Inside(66,-31.4f,F1));await Frames(5);await WalkTo(StationPlan(new(66,-33.6f)));
        Check(g.Interaction()==("",Localization.T("MAIN DOORS")),"the open main doors lead out");
        g.Interact();await Frames(5);
        var mainDoors=Hoshikawa.World.StationExits.Single(e=>e.Name=="MAIN DOORS");
        Check(!g.InsideStation&&g.World.Visible&&!g.Station.Visible&&g.Region==Hoshikawa.World.StationName&&g.Player.IsOnFloor()&&g.Interaction().Label==""
            &&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(mainDoors.Out)<.5f&&g.Objective=="Climb the grand stair"
            &&new Vector2(g.ObjectivePosition.X,g.ObjectivePosition.Z).DistanceTo(mainDoors.Door)<.01f,
            $"and through them she comes out onto the Forecourt, clear of the doors, the objective outside now marking them {g.Player.GlobalPosition}");
        Check(!g.World.StationDoorBar.Visible,"opened from inside, the main doors' bar is gone from the Forecourt's side");
        // Back in by the open main doors from the Forecourt's side.
        await WalkTo(mainDoors.Door+new Vector2(0,1.4f));
        Check(g.Interaction()==("",Localization.T("MAIN DOORS")),"from the Forecourt the open main doors lead in");
        await Tap(Key.E);await Frames(8);
        Check(Standing(F1)&&!g.World.Visible&&g.Station.Visible&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).DistanceTo(mainDoors.Landing)<.5f&&g.Objective=="Climb the grand stair",
            $"and through them she is back in the entrance hall {Spot()}");
        // Rested at the Machine room, a defeat out on the Forecourt brings her back in to it.
        Place(g.Player,Inside(66,-33.6f,F1));await Frames(5);await Tap(Key.E);await Frames(5);
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&g.RestedAt==machine&&Standing(B1)&&!g.World.Visible&&g.Station.Visible&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(machineWell+new Vector2(0,2))<.5f
            &&g.ToastTitle=="BACK AT THE STARWELL"&&g.Camera.GlobalPosition.DistanceTo(g.Player.GlobalPosition)<12,$"a defeat on the Forecourt brings her back in to the Machine room's Starwell, the camera with her {Spot()}");
        // Leg 2, in again at the main doors with the Machine room her Starwell. The department store's door, S7, is shut from the entrance
        // hall's side. Up the grand stair to the Lobby's Starwell on 2F, whose staff stair down to platform 1 ends at S6, shut from its side;
        // round 2F's east half by the dormitory, the canteen, the south balcony and the catwalk, the departure board's cell on its ledge, and
        // over the footbridge, fallen in at its north end, down to platform 1; through the fifth old car past the fallen canopy to S6, opened
        // from the platform, and over the staff crossing to Platform 2's Starwell, where the objective turns to the underpass stair.
        var s7=PartNamed("Department store door");var s6=PartNamed("Platform 1 shutter");
        int lobby=Array.FindIndex(Hoshikawa.World.SavePoints,s=>s.Place=="Lobby"),platform=Array.FindIndex(Hoshikawa.World.SavePoints,s=>s.Place=="Platform 2");
        Aside();Place(g.Player,Inside(66,-31.4f,F1));await Frames(5);
        await Through((62,-30),(55.6f,-30));
        Check(g.Interaction()==("ladder",Localization.T("GATE")),"the department store's door stands shut in the entrance hall's west wall");
        g.Interact();Check(!g.Opened.Contains(s7.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&!await Head(StationPlan(new(50,-30)),true,120),"and it will not open from the entrance hall's side");
        await Through((62,-30),(66,-28),(66,-20),(66,-6),(66,3),(78,8),(100,9));
        Check(Standing(F1)&&g.Objective=="Climb the grand stair"&&g.ObjectivePosition==Hoshikawa.World.StationPoint(Hoshikawa.World.GrandStairFoot,F1),$"to the grand stair's foot, which the objective marks {Spot()}");
        await Through((100,16),(100,23),(100,25),(101,27),(102.5f,29.4f));await Frames(5);
        Check(Standing(F2)&&g.Interaction().Icon==Hud.StardustIcon&&g.Objective=="Cross to platform 2"&&g.ObjectivePosition==Hoshikawa.World.StationPoint(Hoshikawa.World.PlatformWell,F1)
            &&g.GetNode<OmniLight3D>("Save point light Lobby").GlobalPosition.Y>StationLevel(F2),$"up the grand stair to 2F's Lobby and its Starwell, and the objective turns to platform 2 {Spot()}");
        await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.RestedAt==lobby,"Mio rests at the Lobby's Starwell");await Tap(Key.Escape);Aside();
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&Standing(F2)&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).DistanceTo(Hoshikawa.World.LobbyWell-new Vector2(0,2))<.5f&&g.ToastTitle=="BACK AT THE STARWELL",
            $"a defeat brings her back to it, on 2F {Spot()}");Aside();
        await Through((100.4f,25.8f),(98,25.8f),(98,28),(98,33.2f),(98,34));
        Check(Standing(F1)&&g.Interaction()==("ladder",Localization.T("SHUTTER")),$"down the Lobby's staff stair to S6's shutter onto platform 1 {Spot()}");
        g.Interact();Check(!g.Opened.Contains(s6.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&!await Head(StationPlan(new(98,37.6f)),true,120),"and it will not rise from the staff stair's side");
        await Through((98,33.2f),(98,26.5f),(98,25.8f),(100.4f,25.8f));
        await Through((104.6f,30.5f),(107,30.5f),(121,30.5f),(121,27),(121,24),(116,20),(112,15.5f),(112,10.5f),(112,7),(108,3.5f),(105,3.5f),(92,3.5f),(80,3.5f),(78,4.2f),(78,6),(78,15));
        Check(Standing(F2),$"east along the Lobby corridor, through the dormitory and the canteen, west along the south balcony and on to the catwalk over the concourse {Spot()}");
        while(g.Player.Inventory.Count("cell")>=g.Player.Inventory.Capacity("cell"))g.Player.Inventory.Take("cell");
        await Through((79.6f,15),(81.6f,15));await Frames(5);var boardCell=g.World.Pickups.Single(p=>p.Item=="cell"&&Hoshikawa.World.StationFrame(p.Node.GlobalPosition).DistanceTo(new(82.2f,15))<.3f).Node;
        Check(Standing(F2)&&g.Interaction().Icon=="resonance",$"off the catwalk on to the departure board's top, where a resonance cell lies {Spot()}");g.Interact();Check(!boardCell.Visible,"and she takes it");
        await Through((79.6f,15),(78,15),(78,20),(78,27.5f),(78,30.5f),(78.5f,33),(78.5f,39),(78.5f,50));
        Check(Standing(F2)&&!await Head(StationPlan(new(78.5f,57)),true,150),$"along the north corridor and out over the tracks on the footbridge, fallen in short of platform 2 {Spot()}");
        await Through((78.5f,39),(76.6f,39),(72,39),(67.4f,39),(66,40));
        Check(Standing(F1)&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).Y>36,$"down the footbridge's stair to platform 1 {Spot()}");
        await Through((66,41.3f));
        Check(!await Head(StationPlan(new(90,41.3f)),true,300)&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).X>82,$"where the fallen canopy blocks the platform east {Spot()}");
        await Through((82,42.4f),(82,44.5f),(97.5f,44.5f),(98,42.4f),(98,41),(98,37.6f));
        Check(Standing(F1)&&g.Interaction()==("ladder",Localization.T("SHUTTER")),$"through the fifth old car past it, back along the platform to S6 {Spot()}");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(s6.Name)&&s6.Body.Position.DistanceTo(s6.Rest.Origin+Vector3.Up*s6.Open)<.01f,"from platform 1 S6 rolls up, the shortcut back to the Lobby's Starwell");
        await Through((98,34),(98,37.6f));
        await Through((110,39),(122,39),(127,40.5f),(127,47),(127,53.5f),(122,55),(122,60),(100,60),(64,60),(56,60),(30,57),(17,55));await Frames(5);
        Check(Standing(F1)&&g.Interaction().Icon==Hud.StardustIcon&&g.Objective=="Take the underpass stair"&&g.ObjectivePosition==Hoshikawa.World.StationPoint(Hoshikawa.World.UnderpassMouth,F1),
            $"over the staff crossing and west along platform 2 to its Starwell, and the objective turns to the underpass stair {Spot()}");
        await Tap(Key.E);Check(g.Mode==GameMode.Rest&&g.RestedAt==platform,"Mio rests at Platform 2's Starwell");await Tap(Key.Escape);Aside();
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&Standing(F1)&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).DistanceTo(Hoshikawa.World.PlatformWell-new Vector2(0,2))<.5f&&g.ToastTitle=="BACK AT THE STARWELL",
            $"a defeat brings her back to it, on the platform {Spot()}");Aside();
        g.Reached.Remove("Lobby");Check(g.Objective=="Take the underpass stair"&&g.ObjectivePosition.DistanceTo(Hoshikawa.World.StationPoint(Hoshikawa.World.UnderpassMouth,F1))<.1f,
            "and it still points to the underpass stair had she passed the Lobby's Starwell by");g.Reached.Add("Lobby");
        // The platform route: off platform 2's west end on to the track bed, which she cannot climb back out of, west along it past the old
        // trolley, the old line's gate S5 shut across it, and up platform 1's west ramp; round the west wing's rooms and the hotel into the
        // department store, whose shelves tip across its aisles at her, to S7, opened from the store; then the east branch, down into the
        // derailed car at its west door and out of its east one, too high to climb back, to the footbridge stair.
        float trackBed=StationLevel(F1)-Hoshikawa.World.BedDepth;
        await Through((40,60),(20,55),(12,54),(12,50));await Frames(20);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-trackBed)<.3f&&!await Head(StationPlan(new(12,55)),true,120),$"off platform 2's west end she drops to the track bed and cannot climb back {Spot()}");
        await Through((2,48),(-2,46.6f),(-9.2f,46.6f),(-9.2f,44.5f));
        Check(Math.Abs(g.Player.GlobalPosition.Y-trackBed)<.3f&&!await Head(StationPlan(new(-13,44.5f)),true,120),$"west along the bed past the trolley, where S5 stays shut across the old line {Spot()}");
        await Through((-9.2f,40),(-5,39),(-2,39));Check(Standing(F1),$"up platform 1's west ramp {Spot()}");
        await Through((25,39),(25,35),(25,30),(17,28.5f),(9,28.5f),(9,21),(9,17),(25,17),(25,14),(25,9),(17,7.5f),(9,7.5f),(8,2),(8,-4),(8,-8),(18,-12),(18,-15.6f),(18,-18.6f));
        Check(Standing(F1)&&Hoshikawa.World.StationRoomAt(Hoshikawa.World.StationFrame(g.Player.GlobalPosition),F1)?.Name=="Department store",
            $"round the west wing by the platform office, the lockers, the crew room and the station master's office, through the hotel to the department store {Spot()}");
        var north=PartNamed("North aisle shelf");g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;
        await Through((30,-19));await WalkTo(StationPlan(new(34,-19)),false);for(int i=0;i<120&&north.Body.Visible;i++)await Frames(1);
        Check(g.Sprung.Contains(north.Name)&&!north.Body.Visible&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f,$"the north aisle's shelf tips across it on her, strikes like a patrol and breaks ({hp-g.Player.Health:F0})");
        g.Player.Invulnerable=1e9f;
        await Through((47,-19),(49,-19),(49,-25),(30,-25),(10,-25),(4.5f,-25),(4.5f,-31),(10,-31),(30,-31),(49,-31),(50.4f,-30));
        Check(g.Sprung.Contains("Middle aisle shelf")&&g.Sprung.Contains("South aisle shelf")&&g.Interaction()==("ladder",Localization.T("GATE")),$"along the other two aisles, whose shelves tip too, to S7 {Spot()}");
        g.Interact();await Frames(130);Check(g.Opened.Contains(s7.Name)&&Down(s7),"from the store S7 swings open, the shortcut back to the Forecourt");
        await Through((55.4f,-30),(57,-30));Check(Standing(F1)&&Hoshikawa.World.StationRoomAt(Hoshikawa.World.StationFrame(g.Player.GlobalPosition),F1)?.Name=="Entrance hall",$"through it to the entrance hall {Spot()}");
        Place(g.Player,Inside(20,39,F1));await Frames(5);
        await Through((40,41.3f),(43.2f,41.6f),(43.2f,44.4f),(58.8f,44.4f),(59.4f,43.2f),(59.4f,41.4f));await Frames(30);
        Check(Standing(F1)&&!await Head(StationPlan(new(59.4f,44.4f)),true,120),$"the east branch steps down into the derailed car at its west door, climbs it and drops out of its east door, too high to climb back {Spot()}");
        await Through((66,41.3f),(67.4f,39),(72,39),(76.4f,39),(77.5f,39));Check(Standing(F2),$"back up the footbridge stair {Spot()}");
        // Leg 3, from Platform 2's Starwell. S3, S12 and S4 do not open from the concourse, the waiting room or the platform, the sides they
        // are shortcuts back to.
        var s3=PartNamed("Staff gate");var s11=PartNamed("Plank bridge");var staffDoor=PartNamed("Staff door");var s12=PartNamed("Staff stair door");
        var s4=PartNamed(Hoshikawa.World.CabinStairName);var signalLever=PartNamed(Hoshikawa.World.LeverName);var cableDrum=PartNamed("Cable drum");
        var railGates=g.World.Parts.Where(p=>p.Kind=="rail").ToArray();var hallGates=g.World.Parts.Where(p=>p.Yard=="Holding hall").ToArray();var guards=insideRobots.Where(e=>e.Yard=="Holding hall").ToArray();
        var platformRobots=insideRobots.Where(e=>Hoshikawa.World.StationFloor(e.Home)==F1&&Hoshikawa.World.BossRoom.HasPoint(Hoshikawa.World.StationFrame(e.Home))).ToArray();
        string RoomHere()=>Hoshikawa.World.StationRoomAt(Hoshikawa.World.StationFrame(g.Player.GlobalPosition),Hoshikawa.World.StationFloor(g.Player.GlobalPosition))?.Name??"";
        foreach(var (shut,at,beyond) in new[]{(s3,new Vector2(82,24.2f),new Vector2(82,28.5f)),(s12,new Vector2(37.6f,20.5f),new Vector2(33.6f,20.5f))})
        {
            Place(g.Player,Inside(at.X,at.Y,F1));await Frames(5);
            Check(Standing(F1)&&g.Interaction()==("ladder",Localization.T("GATE")),$"{shut.Name} stands shut {Spot()}");
            g.Interact();Check(!g.Opened.Contains(shut.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE"&&!await Head(StationPlan(beyond),true,120),$"and it will not open from the side it leads back to {Spot()}");
        }
        Place(g.Player,Inside(14.6f,59.5f,F1));await Frames(5);
        Check(Standing(F1)&&g.Interaction().Label=="",$"S4, the signal cabin's stair, stands on end over the cabin's east door, out of reach from platform 2 {Spot()}");
        // Down the underpass stair to the underpass, where the cable drum rolls up it at her along B1's floor.
        Place(g.Player,Inside(17,55,F1));await Frames(5);
        await Through((31,56.5f),(61,60.2f),(61,59.4f),(61,52.2f));await Frames(5);
        Check(Standing(B1)&&RoomHere()=="Underpass"&&g.Objective=="Pull the signal cabin's lever"&&g.ObjectivePosition==Hoshikawa.World.StationPoint(Hoshikawa.World.LeverAt,F2),
            $"down the underpass stair from platform 2 to the underpass, and the objective turns to the signal cabin's lever {Spot()}");
        g.Player.Health=g.Player.MaxHealth;g.Player.Invulnerable=0;hp=g.Player.Health;astray=0;
        await WalkTo(new(cableDrum.To.X,cableDrum.To.Z),false);
        for(int i=0;i<400&&cableDrum.Body.Visible;i++){await Frames(1);if(g.Sprung.Contains(cableDrum.Name))astray=Math.Max(astray,Math.Abs(cableDrum.Body.GlobalPosition.Y-StationLevel(B1)));}
        Check(g.Sprung.Contains(cableDrum.Name)&&!cableDrum.Body.Visible&&astray<.05f&&Math.Abs(hp-g.Player.Health-Enemy.StrikeDamage/growth.Scale("def"))<.01f,
            $"the cable drum rolls up the underpass on B1's floor at her and strikes like a patrol ({hp-g.Player.Health:F0}, {astray:F2} m off the floor)");
        g.Player.Invulnerable=1e9f;
        // Up the paid side's stair to S3, the staff gate, which opens from the paid side: the shortcut back to the concourse.
        await Through((60.5f,40),(60.5f,35.6f),(60.5f,29),(60.5f,27.4f));
        Check(Standing(F1)&&RoomHere()=="Paid side",$"south along the underpass and up its stair to the paid side {Spot()}");
        await Through((74,27.4f),(82,27.4f));Check(g.Interaction()==("ladder",Localization.T("GATE")),"S3, the staff gate, from the paid side");
        g.Interact();await Frames(130);Check(g.Opened.Contains(s3.Name)&&Down(s3),"from the paid side S3 swings open");
        await WalkTo(StationPlan(new(82,23)));Check(Standing(F1)&&RoomHere()=="Concourse",$"the shortcut back to the concourse {Spot()}");
        // Up the west landing's stair to 2F's west half and along the staff corridor to its hole, whose plank, S11, will not cross from its
        // east side, and which a running jump falls short over, down into the platform office.
        await Through((82,27.4f),(74,31),(71.4f,31),(64,31),(58,30.5f));
        Check(Standing(F2)&&RoomHere()=="Staff corridor",$"up the west landing's stair to 2F's staff corridor {Spot()}");
        await Through((40,30.5f),(37.4f,29.4f));Check(g.Interaction()==("ladder",Localization.T("BRIDGE")),"the plank lies west across the corridor's hole");
        g.Interact();Check(!g.Opened.Contains(s11.Name)&&g.ToastTitle=="IT WILL NOT OPEN FROM THIS SIDE","and it will not be pushed across from the east");
        Place(g.Player,Inside(41,29.4f,F2));await Frames(5);g.CameraYaw=Mathf.Pi/2;Hold("run");Hold("forward");
        for(int i=0;i<120&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).X>36.9f;i++)await Frames(1);
        await Press("jump",2);float apex=0;for(int i=0;i<80;i++){await Frames(1);apex=Math.Max(apex,g.Player.GlobalPosition.Y-StationLevel(F2));}
        Release("forward");Release("run");await Frames(10);
        Check(apex>1&&Standing(F1)&&RoomHere()=="Platform office",$"the hole is too long for a running jump ({apex:F2} m up): she falls short, into the platform office below {Spot()}");
        // Round by the back corridor into the holding hall, whose gates drop behind her until its three guards are shut down.
        Place(g.Player,Inside(38,30.5f,F2));await Frames(5);
        await Through((38,27.6f),(38,20),(38,8.5f),(35,8.5f));
        Check(Standing(F2)&&hallGates.Length==2&&hallGates.All(Raised)&&guards.Length==3,$"down the back corridor to the holding hall, its gates raised over its two doors {Spot()}");
        await WalkTo(StationPlan(new(31,8.5f)));await Frames(30);
        Check(hallGates.All(Lowered)&&!await Head(StationPlan(new(37,8.5f)),true,120)&&!await Head(StationPlan(new(9.5f,16)),true,240)&&hallGates.All(Lowered),
            $"stepping into the holding hall drops both its gates behind her, shutting her in with its guards {Spot()}");
        foreach(var e in guards)e.Execute();await Frames(110);
        Check(g.Cleared.Contains("Holding hall")&&hallGates.All(Raised),"once they are shut down its gates lift");
        // Through lost and found, by Sota's brother's bag, and the dispatcher's office, whose rotten floor drops her into the platform office.
        await Through((20,8),(9.5f,11),(9.5f,16),(9.5f,21));
        Check(Standing(F2)&&RoomHere()=="Lost and found"&&Hoshikawa.World.StationRoomAt(Hoshikawa.World.BagAt,F2)?.Name=="Lost and found"&&g.Station.GetNodeOrNull<Node3D>("Sota's brother's bag")!=null,
            $"through the hall's north door to lost and found, where Sota's brother's bag was left {Spot()}");
        await Through((17,21.5f),(19.5f,21.5f));await WalkTo(StationPlan(new(21.8f,24)),false);await Frames(60);
        Check(g.Sprung.Contains("Dispatcher's rotten floor")&&Standing(F1)&&RoomHere()=="Platform office",$"the dispatcher's rotten floor gives way under her, down to the platform office {Spot()}");
        // West of the hole she pushes S11's plank across it, and from the plank raises the staff door, the way down the staff stair to S12.
        Place(g.Player,Inside(19.5f,21.5f,F2));await Frames(5);
        await Through((24.5f,21.5f),(25,27.5f),(25,30.5f),(21.6f,30.5f),(21.6f,29.4f));
        Check(Standing(F2)&&RoomHere()=="Staff corridor"&&g.Interaction()==("ladder",Localization.T("BRIDGE")),$"out of the dispatcher's office to the plank, west of the hole {Spot()}");
        var lip=g.Player.GlobalPosition;Place(g.Player,staffDoor.From+Vector3.Up*1.2f);var midair=g.Interaction();Place(g.Player,lip);await Frames(3);
        Check(midair.Label!=Localization.T("SHUTTER")&&g.Interaction()==("ladder",Localization.T("BRIDGE")),"a jump over the hole passes the staff door by until the plank is across");
        g.Interact();await Frames(130);
        Check(g.Opened.Contains(s11.Name)&&s11.Body.Position.DistanceTo(s11.Rest.Origin+Vector3.Right*s11.Open)<.01f,"pushed from the west, the plank slides across the hole, S11");
        await Through((29,29.4f),(33.6f,29.6f));
        Check(Standing(F2)&&g.Interaction()==("ladder",Localization.T("SHUTTER")),$"on the plank over the hole the staff door is within reach {Spot()}");
        g.Interact();await Frames(130);Check(g.Opened.Contains(staffDoor.Name)&&staffDoor.Body.Position.DistanceTo(staffDoor.Rest.Origin+Vector3.Up*staffDoor.Open)<.01f,"and from the plank it rolls up");
        await Through((34,28.6f),(34,27.6f),(34,22.4f),(34,21),(34.6f,20.5f));
        Check(Standing(F1)&&g.Interaction()==("ladder",Localization.T("GATE")),$"down the staff stair to S12's door {Spot()}");
        g.Interact();await Frames(130);Check(g.Opened.Contains(s12.Name)&&Down(s12),"which swings open from the stair's foot");
        await Through((37.4f,20.5f),(37.4f,23));Check(Standing(F1)&&RoomHere()=="Waiting room",$"S12, the shortcut down to the waiting room, beside the arcade stair's head {Spot()}");
        // Back up and west along the corridor to the west gallery, whose rotten plank she runs over before it gives way; walking, it drops her
        // to the track bed.
        await Through((37.4f,20.5f),(34.6f,20.5f),(34,21.2f),(34,27.6f),(34,29.4f),(25,29.4f),(10,30.5f),(4,30.5f),(4,33),(4,44));
        Check(Standing(F2)&&RoomHere()=="West gallery",$"back over the plank and north on to the west gallery {Spot()}");
        await WalkTo(StationPlan(new(4,51)));await Frames(70);
        Check(g.Sprung.Contains("Gallery rotten plank")&&Standing(F2)&&!PartNamed("Gallery rotten plank").Body.Visible,$"at a run she is over the gallery's rotten plank before it drops away behind her {Spot()}");
        g.Arm();Place(g.Player,Inside(4,46,F2));await Frames(5);await WalkTo(StationPlan(new(4,50)),false);await Frames(80);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-trackBed)<.3f,$"walking, she goes through it to the track bed below {Spot()}");
        g.Arm();Place(g.Player,Inside(2.72f,46,F2));await Frames(5);await WalkTo(StationPlan(new(2.72f,50)),false);await Frames(80);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-trackBed)<.3f,$"and along the gallery's wall, over the plank's end, just the same {Spot()}");
        g.Arm();Place(g.Player,Inside(4,50.4f,F2));await Frames(5);
        // The signal cabin: S4 stands on end in its east door until the lever is pulled.
        await Through((4,54));Check(Standing(F2)&&RoomHere()=="Signal cabin",$"into the signal cabin over platform 2's west end {Spot()}");
        await Through((6.6f,59.5f));
        Check(g.Interaction().Label==""&&!await Head(StationPlan(new(10,59.5f)),true,90)&&Standing(F2),$"its east door is shut by S4, stood on end, which does not answer her yet {Spot()}");
        await Through((3,57));Check(g.Interaction()==("repair",Localization.T("LEVER")),"the signal lever stands in its frame");
        g.Interact();await Frames(40);
        Check(g.LeverPulled&&Down(signalLever)&&g.ToastTitle=="THE DEPARTURE SIGNAL TURNS RED"&&g.World.SignalRed.Visible&&!g.World.SignalGreen.Visible
            &&platformRobots.Length==3&&platformRobots.All(e=>e.Gone&&!e.Visible&&!g.Targetable(e))&&g.Objective=="Go to the freight train"&&g.ObjectivePosition==Hoshikawa.World.StationPoint(Hoshikawa.World.TrainEnd,F1),
            "she pulls it: the departure signal turns red, platform 2's robots leave and the objective turns to the freight train");
        // The train waits for the rail gates: it starts only once track 2's west gate has swung open, short of which its head starts.
        var westGate=railGates.Single(p=>p.Name=="Track 2 west gate");var waiting=g.TrainShare==0&&!Down(westGate);
        for(int i=0;i<240&&g.TrainShare==0;i++)await Frames(1);var headX=Hoshikawa.World.StationFrame(Hoshikawa.World.TrainAt(g.TrainShare)).X+Hoshikawa.World.TrainCars.Max(c=>c.X1);
        Check(waiting&&g.TrainShare>0&&Down(westGate)&&headX<Hoshikawa.World.StationFrame(westGate.Body.GlobalPosition).X,
            $"the train waits while the rail gates swing and starts once track 2's west gate stands open, its head still short of it (x {headX:F1})");
        var coming=g.TrainShare;g.SetPaused(true);await Frames(30);var paused=g.TrainShare;g.SetPaused(false);await Frames(2);
        Check(coming>0&&coming<1&&paused==coming&&g.TrainShare>coming,$"the train comes on while she plays and waits while the game is paused ({coming:F3}, {paused:F3})");
        for(int i=0;i<(int)(Hoshikawa.World.TrainTime*60)+120&&g.TrainShare<1;i++)await Frames(1);await Frames(2);
        var train=g.World.Train;var head=Hoshikawa.World.TrainCars.Max(c=>c.X1);var last=Hoshikawa.World.TrainCars[^1];
        var roof=g.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(Hoshikawa.World.StationPoint((last.X0+last.X1)/2,Hoshikawa.World.TrainZ,F1)+Vector3.Up*4,Hoshikawa.World.StationPoint((last.X0+last.X1)/2,Hoshikawa.World.TrainZ,F1)+Vector3.Down*3,1));
        Check(g.TrainShare==1&&train.Visible&&train.CollisionLayer==1&&train.Position.DistanceTo(Hoshikawa.World.TrainAt(1))<.01f&&head<124&&last.Name=="Car 11"&&last.X0>=15&&last.X1<=24
            &&roof.Count>0&&roof["collider"].As<Node>()==train&&railGates.Length==3&&railGates.All(p=>g.Opened.Contains(p.Name)&&Down(p)),
            $"the rail gates swing open and the freight train runs in on track 2 to stand at the signal, its head at x {head} short of the staff crossing and car 11 by the Starwell, solid");
        // S4 now lets down from the cabin to platform 2; at car 11 the station ends, for now, once the main doors are open too.
        await Through((6.6f,59.5f));Check(g.Interaction()==("ladder",Localization.T("STAIR")),"S4 answers her now");
        g.Interact();await Frames(130);Check(g.Opened.Contains(s4.Name)&&Down(s4),"and lets down from the cabin's east door");
        await Through((8,59.5f),(10,59.5f),(14.8f,59.5f),(16,59.5f));Check(Standing(F1)&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).Y>52,$"down S4 to platform 2 {Spot()}");
        g.Opened.Remove("Main doors");await Through((20,54));await Frames(5);
        Check(g.ToastTitle!="TO BE CONTINUED"&&g.Objective=="Open the station's main doors",$"with the main doors still shut the train does not end it yet {Spot()}");
        g.Opened.Add("Main doors");await Frames(5);
        Check(g.ToastTitle=="TO BE CONTINUED"&&g.Objective=="Go to the freight train",$"once they are open, at car 11 the station ends for now {Spot()}");
        // A defeat, a rest and a way out and back in all keep what the lever did.
        bool Kept()=>g.LeverPulled&&g.TrainShare==1&&g.World.Train.Visible&&g.World.Train.CollisionLayer==1&&g.World.Train.Position.DistanceTo(Hoshikawa.World.TrainAt(1))<.01f&&g.World.SignalRed.Visible
            &&!g.World.SignalGreen.Visible&&platformRobots.All(e=>e.Gone&&!e.Visible)&&Down(s4)&&railGates.All(Down)&&new[]{s3,s11,staffDoor,s12,s4}.All(p=>g.Opened.Contains(p.Name))
            &&s11.Body.Position.DistanceTo(s11.Rest.Origin+Vector3.Right*s11.Open)<.01f&&staffDoor.Body.Position.DistanceTo(staffDoor.Rest.Origin+Vector3.Up*staffDoor.Open)<.01f&&Down(s3)&&Down(s12);
        g.Player.Health=1;g.Player.Invulnerable=0;g.Player.Stun=0;g.Player.ReceiveHit(g.Enemies[0],false);felled=g.Mode==GameMode.Defeated;g.Retry();await Frames(5);
        Check(felled&&Standing(F1)&&g.RestedAt==platform&&Kept(),$"a defeat brings her back to Platform 2's Starwell, the train still in, the signal red, platform 2's robots gone and leg 3's shortcuts open {Spot()}");
        Aside();await Tap(Key.E);Check(g.Mode==GameMode.Rest&&Kept(),"and so does a rest there");await Tap(Key.Escape);Aside();
        // Stopped, the train steps aside only someone on the track bed, not whoever is under it in the underpass.
        var beside=g.Player.GlobalPosition;Place(g.Player,Inside(60.5f,Hoshikawa.World.TrainZ,B1));g.Rest();var belowTrain=g.Player.GlobalPosition;g.Player.GlobalPosition=beside;g.LeaveRest();await Frames(5);
        Check(Hoshikawa.World.StationFloor(belowTrain)==B1&&Hoshikawa.World.StationFrame(belowTrain).DistanceTo(new(60.5f,Hoshikawa.World.TrainZ))<.1f&&Kept(),$"in the underpass under track 2 the stopped train leaves her where she stands {belowTrain}");
        var oldLine=Hoshikawa.World.StationExits.Single(e=>e.Name=="OLD LINE GATE");
        await Through((12,54),(12,50));await Frames(20);
        await Through((2,48),(-2,46.6f),(-9.2f,46.6f),(-9.2f,44.5f),(-12.8f,44.5f));
        Check(Math.Abs(g.Player.GlobalPosition.Y-trackBed)<.3f&&g.Interaction()==("",Localization.T("OLD LINE GATE")),$"along the bed through S5, open now, which leads out {Spot()}");
        g.Interact();await Frames(5);
        Check(!g.InsideStation&&g.World.Visible&&!g.Station.Visible&&g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(oldLine.Out)<.5f&&g.Region==Hoshikawa.World.StationName,
            $"through it she comes out on the old line, clear of its gate {g.Player.GlobalPosition}");
        var swung=g.World.S5Open.GlobalTransform*g.World.S5Open.GetAabb();var shutLeaf=g.World.S5Shut.GlobalTransform*g.World.S5Shut.GetAabb();
        Check(!g.World.S5Shut.Visible&&g.World.S5Open.IsVisibleInTree()&&swung.Position.X>shutLeaf.End.X-.01f&&swung.Position.Y<=Hoshikawa.World.Height(swung.End.X,swung.GetCenter().Z)
            &&Math.Abs(swung.End.Y-shutLeaf.End.Y)<.01f,
            "where its leaf stands swung back east along the cutting, level with the shut leaf's top and down to the ground");
        await WalkTo(oldLine.Door+(oldLine.Out-oldLine.Door).Normalized()*1.6f);
        Check(g.Interaction()==("",Localization.T("OLD LINE GATE")),"from the old line the open gate leads back in");
        await Tap(Key.E);await Frames(8);
        Check(g.InsideStation&&g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-trackBed)<.3f&&Hoshikawa.World.StationFrame(g.Player.GlobalPosition).DistanceTo(oldLine.Landing)<.5f&&Kept(),
            $"and through it she is back on the track bed, the lever's work still standing {Spot()}");
        // Rested at the Machine room again for the rest of the run, a rest which stands the shelves up again.
        Place(g.Player,new(machineWell.X-2,StationLevel(B1)+.1f,machineWell.Y));await Frames(10);await Tap(Key.E);
        Check(g.Mode==GameMode.Rest&&g.RestedAt==machine&&north.Body.Visible&&!g.Sprung.Contains(north.Name),"back at the Machine room's Starwell, whose rest stands the store's shelves up again");await Tap(Key.Escape);Aside();
        // Out once more by the main doors, for the old line.
        Aside();Place(g.Player,Inside(66,-33.6f,F1));await Frames(5);await Tap(Key.E);await Frames(5);
        Check(!g.InsideStation&&g.World.Visible&&g.Region==Hoshikawa.World.StationName,$"out again onto the Forecourt {g.Player.GlobalPosition}");
        foreach(var e in insideRobots)e.CollisionLayer=e.Dead?0u:4u;
        Place(g.Player,On(new Vector2(380,-149.5f)));await Frames(10);
        Check(g.Interaction()==("",Localization.T("STATION TUNNEL").ToUpperInvariant()),"and the station's end still leads back for the old line");
        await Tap(Key.E);await Frames(5);
        Check(g.Player.IsOnFloor()&&new Vector2(g.Player.GlobalPosition.X-mountainLanding.X,g.Player.GlobalPosition.Z-mountainLanding.Z).Length()<.5f&&g.Region==Hoshikawa.World.MazeName,
            $"she returns to the Signal yard to walk the old line {g.Player.GlobalPosition}");
        // The old line west of the yard: down onto the old track bed, over the girder bridge beside its rotten sleepers, along the ledge and
        // out onto the viaduct's last spans, to the cell near its broken end and a leap into the relay plaza.
        await Walk((93,-176),(88,-175.5f),(84.5f,-174),(80,-172.7f),(72,-172.7f),(68,-174),(61,-171.5f),(50,-170.5f),(40,-168.5f),(34,-168),(24,-168),(11.5f,-168));
        var viaductCell=g.World.Pickups.Single(p=>p.Item=="cell"&&p.Node.Position.X<30&&p.Node.Position.Y>10).Node;
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-13.55f)<.3f&&!g.Sprung.Contains("Girder bridge rotten plank")&&g.Interaction().Icon=="resonance"&&g.Region=="Old Relay Road",
            $"the old line runs west over the girder bridge and onto the viaduct, its resonance cell by its broken end {g.Player.GlobalPosition}");
        while(g.Player.Inventory.Count("cell")>=g.Player.Inventory.Capacity("cell"))g.Player.Inventory.Take("cell");
        g.Interact();Check(!viaductCell.Visible,"and she takes it");
        await WalkTo(new(3,-168));await Frames(60);
        Check(g.Player.IsOnFloor()&&Math.Abs(g.Player.GlobalPosition.Y-3)<.3f&&g.Region=="Old Relay Road",$"from the broken end she leaps down into the relay plaza {g.Player.GlobalPosition}");
        foreach(var e in mazeRobots)e.CollisionLayer=e.Dead?0u:4u;g.Player.Invulnerable=0;
        await TalkTo(renji,Vector3.Left*1.6f);Check(g.Script.SequenceEqual(Prologue.RenjiSeesOff),"Renji, staying at the plaza, sees them off");g.EndDialogue();
        // The scene's end, in play, saved the journey as it stands, in the test run's own file and not the player's.
        var journey=g.Snapshot();string journeyFile=Godot.FileAccess.GetFileAsString(g.SavePath);
        Check(g.SavePath=="user://test-save.json"&&g.ReadSave()?.ToJson()==journey.ToJson()&&journey.Quest==Quest.Beyond&&journey.Opened.Contains(Hoshikawa.World.LeverName)&&journey.Down.Length>=3&&journey.Taken.Length>0,
            $"the end of a scene in play saves the journey, the lever pulled, the patrols down and the pickups taken ({journey.Down.Length} down, {journey.Taken.Length} taken)");
        if(DisplayServer.GetName()!="headless"){g.SaveScreenshot("res://artifacts/mission-complete.png");await Frames(5);}
        var chaser=g.Enemies.First(e=>e.Kind==Enemy.Scout&&!e.Dead);chaser.SetPhysicsProcess(true);Place(g.Player,chaser.GlobalPosition+Vector3.Back*6);await Frames(30);
        Check(chaser.State=="PURSUE"&&g.Music.Current=="battle","a scout after Mio brings in the battle music");g.SetPaused(true);await Frames(2);
        Check(g.Mode==GameMode.Paused&&!chaser.Dead&&chaser.State=="PURSUE"&&g.Music.Current=="battle",
            $"Mio is still paused mid-fight immediately before Restart ({g.Mode}, scout {chaser.State}, music {g.Music.Current})");
        g.Restart();
        Check(g.QuestStage==0&&g.Enemies.All(e=>!e.Dead)&&g.Player.Health==100&&yui.Body.GlobalPosition.DistanceTo(new(Hoshikawa.World.YuiGate.X,yui.Body.GlobalPosition.Y,Hoshikawa.World.YuiGate.Z))<.01f
            &&sota.GlobalPosition.DistanceTo(sotaHome)<.01f&&renji.GlobalPosition.DistanceTo(new(-5.2f,renji.GlobalPosition.Y,11))<.01f&&g.Actor("Renji").Visual.Clip=="work"&&g.World.Rockfall.All(n=>n.Visible&&(n is not StaticBody3D b||b.CollisionLayer==1))&&g.World.RockfallSign.All(l=>l.Text==World.ClosedSign),
            "restart restores a fresh playable mission, Yui back at Mio's gate, Renji at his bench, Sota at home and the station road closed");chaser.SetPhysicsProcess(false);
        Check(g.World.StationDoorBar.Visible&&g.World.S5Shut.Visible&&!g.World.S5Open.Visible,"and the station's main doors are barred again outside and S5's leaf shut across the old line");
        Check(!g.LeverPulled&&Shut(signalLever)&&g.TrainShare==0&&!g.World.Train.Visible&&g.World.Train.CollisionLayer==0&&g.World.SignalGreen.Visible&&!g.World.SignalRed.Visible
            &&platformRobots.All(e=>!e.Gone)&&!g.Cleared.Contains("Holding hall"),
            "and the signal cabin's lever back, the freight train gone, the signal green, platform 2's robots back and the holding hall's guards to fight again");
        Check(g.Mode==GameMode.Dialogue&&g.Script.SequenceEqual(Prologue.Opening)&&g.Log.Count==1,"restarting the prologue replays its opening, with a fresh history");
        // Through the narration, the waking, out of the door and past Yui at the gate.
        void SkipOpening(){g.EndDialogue();g.EndDialogue();g.LeaveRoom();g.EndDialogue();}
        await Frames(1);Check(g.Music.Current=="valley","restarting from the pause menu mid-fight leaves the battle music behind with the fight");
        g.EndDialogue();g.EndDialogue();var skipped=g.Room!.GetNode<MeshInstance3D>("Blanket");
        Check(g.Mode==GameMode.Playing&&(float)skipped.Get("blend_shapes/sit")==0&&(float)skipped.Get("blend_shapes/folded")==1,"skipping the waking scene at its first line still leaves her cover folded");
        g.LeaveRoom();g.EndDialogue();
        // The ladder's body takes its new turn on the next physics step.
        await Frames(2);
        Check(g.Opened.Count==0&&Turned(ladder.Closed)&&Shut(s1)&&g.World.Pickups.All(p=>p.Node.Visible)&&bag.Held.Select(i=>i.Id).SequenceEqual(new[]{"remedy","terminal"})&&bag.Capacity("remedy")==3&&bag.Count("remedy")==3,
            "restart draws the ladder up again, shuts S1, puts the pouches, the key and cells back and Mio's items back to what she set out with");
        Check(!g.Sprung.Contains(humpWagon.Name)&&humpWagon.Body.Visible&&humpWagon.Body.Position.DistanceTo(humpWagon.Rest.Origin)<.01f,
            "restart puts the station's wagon back at the head of its run too");
        Check(s11.Body.Position.DistanceTo(s11.Rest.Origin)<.01f&&staffDoor.Body.Position.DistanceTo(staffDoor.Rest.Origin)<.01f&&new[]{s3,s12,s4}.Concat(railGates).All(Shut),
            "and leg 3's doors shut again, the plank back on its side of the hole, S4 stood on end and the rail gates shut");
        Place(g.Player,new(lever.X,Hoshikawa.World.Height(lever.X,lever.Y)+.1f,lever.Y));await Frames(10);g.Interact();await Frames(20);
        g.Restart();SkipOpening();await Frames(100);
        Check(g.Opened.Count==0&&Turned(ladder.Closed)&&Shut(s1),"a restart while the ladder is still swinging down leaves it drawn up and S1 shut");
        // Exercise recovery during real arrivals without unpausing or ending the fight in the restart regression above.
        async Task StartStationReveal()
        {
            g.QuestStage=Quest.Beyond;g.CameraPitch=-.45f;
            Place(g.Player,World.DoorPoint(mountainSideDoor)+Vector3.Up*.1f);await Frames(2);
            await Tap(Key.E);
            Check(g.Mode==GameMode.Playing&&g.Region==World.StationName&&g.RevealShare>.9f,
                $"the recovery probe enters the station through the tunnel with the reveal active ({g.Player.GlobalPosition}, share {g.RevealShare:F2})");
        }
        await StartStationReveal();g.Die();
        Check(g.Mode==GameMode.Defeated&&g.RevealShare>.9f,"the defeat leaves an active reveal for Retry to clear");
        g.Retry();await Frames(5);
        Check(g.ArrivalLift==0&&g.RevealShare==0&&Math.Abs(g.CameraPitch+.45f)<.001f,"an ordinary Retry while the reveal is active clears it and keeps the player's aim");
        await StartStationReveal();g.Restart();
        Check(g.ArrivalLift==0&&g.RevealShare==0&&Math.Abs(g.CameraPitch+.45f)<.001f,"Restart while the reveal is active clears it and keeps the player's aim");
        SkipOpening();
        // One save: the restarted prologue's first scenes to end in play have saved it over the journey. Closing the window saves play too,
        // but not a scene, whose last checkpoint stands until it ends.
        Check(g.ReadSave() is {Quest:Quest.Renji,RestedAt:null} fresh&&fresh.Heard.Contains("Intro")&&fresh.Opened.Length==0,"the restarted prologue saves over the journey, never rested, once its opening ends in play");
        g.Player.Growth.Stardust=77;g._Notification((int)Node.NotificationWMCloseRequest);bool closedInPlay=g.ReadSave()?.Stardust==77;
        g.Play(Prologue.RenjiSeesOff);g.Player.Growth.Stardust=78;g._Notification((int)Node.NotificationWMCloseRequest);bool closedInScene=g.ReadSave()?.Stardust==77;g.EndDialogue();
        Check(closedInPlay&&closedInScene&&g.ReadSave()?.Stardust==78,"closing the window saves play, a scene keeps the last checkpoint until it ends, and its end saves");
        // The title: a new journey alone without a save, and with one, Continue first, the new journey a row down.
        string[] TitleButtons(){g.Mode=GameMode.Title;g.Hud.RefreshMenu();return g.Hud.FindChildren("*","Button",true,false).OfType<Button>().Select(b=>b.Text).ToArray();}
        System.IO.File.Delete(ProjectSettings.GlobalizePath(g.SavePath));var bare=TitleButtons();await Frames(2);var bareFocus=Focused()?.Text;
        using(var file=Godot.FileAccess.Open(g.SavePath,Godot.FileAccess.ModeFlags.Write))file.StoreString(journeyFile);var saved=TitleButtons();await Frames(2);
        Check(bare.Contains("BEGIN JOURNEY     →")&&!bare.Contains("CONTINUE     →")&&bareFocus=="BEGIN JOURNEY     →"&&saved.Contains("CONTINUE     →")&&saved.Contains("New journey")&&!saved.Contains("BEGIN JOURNEY     →")&&Focused()?.Text=="CONTINUE     →",
            "the title offers Continue, focused, only once there is a save, and a new journey under it");
        Labelled("CONTINUE     →").EmitSignal(BaseButton.SignalName.Pressed);await Frames(5);
        Check(g.Mode==GameMode.Playing&&g.Snapshot().ToJson()==journey.ToJson(),"Continue lays the saved journey back down whole");
        Check(g.RestedAt==machine&&Standing(B1)&&!g.World.Visible&&g.Station.Visible&&new Vector2(g.Player.GlobalPosition.X,g.Player.GlobalPosition.Z).DistanceTo(machineWell+new Vector2(0,2))<.5f
            &&g.Player.Health==g.Player.MaxHealth&&!g.InRoom,$"and she continues at the Starwell she last rested at, the Machine room's, rested {Spot()}");
        Check(g.LeverPulled&&g.TrainShare==1&&g.World.Train.CollisionLayer==1&&g.World.SignalRed.Visible&&platformRobots.All(e=>e.Gone)&&g.Patrols.All(e=>e.Dead&&e.CollisionLayer==0)
            &&Turned(ladder.Open)&&!Shut(s1)&&railGates.All(r=>!Shut(r))&&!viaductCell.Visible&&g.World.Rockfall.All(n=>!n.Visible)&&g.World.RockfallSign.All(l=>l.Text==World.StationSign)&&!g.World.StationDoorBar.Visible,
            "the world stands as she left it: the train in, the signal red, platform 2's robots gone, the relay road's patrols down, the shortcuts open, the cell taken and the station road open");
        Check(g.Objective=="Go to the freight train"&&bag.Count("parcels_key")==1&&g.Player.Growth.Stardust==journey.Stardust,
            $"with the same objective, the parcels key in her bag and her stardust ({g.Objective})");
        g.Restart();SkipOpening();
        // The whole flow above also runs under --lang=ja and --lang=zh_TW. Here each language is also checked on its own: glyphs, fixed-width boxes,
        // line breaking, and the real language buttons.
        string startLanguage=Localization.Current;var sans=ThemeDB.FallbackFont;
        string Read(string path){using var file=Godot.FileAccess.Open(path,Godot.FileAccess.ModeFlags.Read);return file.GetAsText();}
        g.Mode=GameMode.Title;g.Hud.RefreshMenu();await Frames(3);
        foreach(var (code,name) in Localization.Languages.Skip(1))
        {
            Localization.Set(code);g.Hud.ApplyLanguage();await Frames(2);
            var ui=Localization.ParseStrings(Read($"res://assets/dialogue/ui.{code}.json"));var lines=Localization.ParseLines(Read($"res://assets/dialogue/{code}.json"),code);
            var serif=Localization.SerifFallbacks()[0];
            var glyphs=ui.Values.Concat(lines.Values).SelectMany(t=>t).Where(c=>c>' ').Distinct().ToArray();var lacking=glyphs.Where(c=>!sans.HasChar(c)||!serif.HasChar(c)).ToArray();
            Check(lacking.Length==0,$"{name}: the bundled sans and serif faces draw all {glyphs.Length} characters of its text {new string(lacking)}");
            var nameFace=Localization.NameFont(code)!;var lackingName=name.Where(c=>!nameFace.HasChar(c)).ToArray();
            Check(lackingName.Length==0,$"{name}: the face its language button is drawn in has every character of the button's own name {new string(lackingName)}");
            float Width(string english,int size,Font? face=null)=>(face??sans).GetStringSize(Localization.T(english),fontSize:size).X;
            var tight=new (string Text,int Size,float Room)[]{("BEGIN JOURNEY     →",17,288),("CONTINUE     →",17,288),("New journey",17,288),("Rise again",17,288),("Resume journey",17,278),("Rest and recover",17,278),("Restart prologue",17,278),
                ("Quit game",17,278),("Quit",17,78),("WASD  Move      SHIFT  Run      SPACE  Jump",13,334),("LMB / J  Attack     RMB / K  Guard & deflect",13,334),
                ("CTRL / ALT  Dodge     TAB  Lock     Q  Skill",13,334),("E  Interact    H  Remedy    I  Items    ESC  Pause",12,334),
                ("Items",17,278),("Settings",17,278),("Use",17,138),("Back",17,138),("Supplies",13,378),("Key items",13,378),("The train with no passengers",19,360),
                ("Head outside",17,340),("Speak to Renji at the workshop",17,340),("Clear the old relay road",17,340),("Restart the manual relay",17,340),("Return to Renji in Hoshikawa",17,340),
                ("Get ready to set out ({0}/4)",17,340),("Mend Renji's telephone",17,340),("Bring Renji his telephone",17,340),("Go home and rest",17,340),("Meet the others at the rockfall",17,340),("Take the station road east",17,340),
                ("Find the parcels key",17,340),("Reach the parcels door",17,340),("Open the station's main doors",17,340),("Climb the grand stair",17,340),
                ("Cross to platform 2",17,340),("Take the underpass stair",17,340),("Pull the signal cabin's lever",17,340),("Go to the freight train",17,340)};
            var overflow=tight.Where(t=>Width(t.Text,t.Size)>t.Room).Select(t=>t.Text).ToArray();
            Check(overflow.Length==0,$"{name}: every menu, control and panel string fits its fixed box {string.Join(" | ",overflow)}");
            var stats=Stats.All.Where(s=>Width(s.Short,17,serif)>120).Select(s=>s.Short).ToArray();
            Check(stats.Length==0,$"{name}: every stat's name fits its row on the save point's screen {string.Join(" | ",stats)}");
            var items=Items.All.Where(i=>Width(i.Name,26,serif)>236||g.Hud.Wrap(Localization.T(i.Text),358,15).Count>5||i.Price>0&&Width(i.Name,17)>300).Select(i=>i.Name).ToArray();
            Check(items.Length==0,$"{name}: every item's name fits beside its icon and its text in five lines {string.Join(" | ",items)}");
            var wide=ui.Keys.Where(k=>Width(k,14)>540).ToArray();Check(wide.Length==0,$"{name}: no string is wider than the toast panel {string.Join(" | ",wide)}");
            int Wrapped(string text,out bool badStart)
            {
                var paragraph=new TextParagraph {Width=1030};paragraph.AddString(text,sans,20,code);badStart=false;
                for(int i=1;i<paragraph.GetLineCount();i++)badStart|="、。，．）」』】！？…ー,.!?)".Contains(text[paragraph.GetLineRange(i).X]);
                return paragraph.GetLineCount();
            }
            var spill=lines.Where(l=>Wrapped(l.Value,out _)>4).Select(l=>l.Key).ToArray();Check(spill.Length==0,$"{name}: every dialogue line fits the text box in four lines or fewer {string.Join(" ",spill)}");
            var kinsoku=lines.Where(l=>{Wrapped(l.Value,out var bad);return bad;}).Select(l=>l.Key).ToArray();Check(kinsoku.Length==0,$"{name}: no line wraps onto a closing mark {string.Join(" ",kinsoku)}");
            var labels=ActorVisual.Descendants(g).OfType<Label3D>().Select(l=>l.Text).Where(t=>t.Any(char.IsAsciiLetter)).Distinct().ToArray();
            var untranslated=labels.Where(t=>!Localization.IsTranslated(t,code)).ToArray();
            Check(labels.Length>=25&&untranslated.Length==0,$"{name}: all {labels.Length} signs and name labels in the valley have a translation {string.Join(" | ",untranslated)}");
            Check(g.Hud.FindChildren("*","Button",true,false).OfType<Button>().Where(b=>Localization.Languages.All(l=>l.Name!=b.Text)).All(b=>b.Atr(b.Text)==Localization.T(b.Text)),$"{name}: the menu's buttons translate themselves");
        }
        foreach(var (code,name) in Localization.Languages)
        {
            g.Mode=GameMode.Title;g.Hud.RefreshMenu();await Frames(2);
            g.Hud.FindChildren("*","Button",true,false).OfType<Button>().Single(b=>b.Text==name).EmitSignal(BaseButton.SignalName.Pressed);await Frames(2);
            Check(Localization.Current==code&&TranslationServer.GetLocale()==code,$"the title screen's {name} button switches the game to it");
            foreach(var (mode,action) in new[]{(GameMode.Title,g.HasSave?"CONTINUE     →":"BEGIN JOURNEY     →"),(GameMode.Paused,"Resume journey")})
            {g.Mode=mode;g.Hud.RefreshMenu();await Frames(2);Check((g.Hud.GetViewport().GuiGetFocusOwner() as Button)?.Text==action,$"{name}: on the {mode} screen the main button, not a language button, holds focus, so Enter does what it says");}
            foreach(var mode in new[]{GameMode.Title,GameMode.Paused,GameMode.Defeated,GameMode.Inventory,GameMode.Settings,GameMode.Rest,GameMode.History,GameMode.Playing})
            {int drawn=g.Hud.Redraws;g.Mode=mode;g.Hud.RefreshMenu();await Frames(3);Check(g.Hud.Redraws>drawn,$"{name}: the HUD draws its {mode} screen");}
        }
        // The station's own words, through the real tunnel each way in every language: its prompt and its arrival toast, not only a glyph pass
        // over the tables. The toast key is the station's, translated in the language on screen, and the HUD draws it with nothing missing.
        foreach(var (code,name) in Localization.Languages)
        {
            Localization.Set(code);g.Hud.ApplyLanguage();await Frames(2);
            g.QuestStage=Quest.Beyond;Place(g.Player,World.DoorPoint(mountainSideDoor)+Vector3.Up*.1f);await Frames(3);
            string prompt=Localization.T("STATION TUNNEL");
            Check(g.Mode==GameMode.Playing&&g.Interaction()==("",prompt.ToUpperInvariant())&&(code=="en"||prompt!="STATION TUNNEL"),
                $"{name}: the tunnel's mouth prompts in its own words ({prompt})");
            await Tap(Key.E);await Frames(4);
            string arrived=Localization.T(Hoshikawa.World.StationToast);
            Check(g.Region==Hoshikawa.World.StationName&&g.ToastTitle==Hoshikawa.World.StationToast&&g.ToastTime>0&&(code=="en"||arrived!="HOSHIKAWA STATION"),
                $"{name}: her arrival on the station draws its name ({arrived})");
            Place(g.Player,World.DoorPoint(stationSideDoor)+Vector3.Up*.1f);await Frames(3);
            await Tap(Key.E);await Frames(4);
            Check(g.Region==Hoshikawa.World.MazeName,$"{name}: and the tunnel leads back to Tunnel Mountain ({g.Region})");
        }
        g.SetLanguage(startLanguage);g.Mode=GameMode.Playing;g.Hud.RefreshMenu();
        Check(Localization.Missing.Count==0,"every string the HUD drew had a translation: "+string.Join(" | ",Localization.Missing));
        GD.Print("Integration check completed: movement, terrain, dialogue, combat, patrols, pause, quest, restart and language.");
    }
}
