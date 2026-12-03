using Godot;
namespace Hoshikawa;
// What grows wild: the litter under the trees, ferns under them and along the cliffs' feet, long grass at the cliffs' feet and brows,
// flowers in clusters, dune grass, the woods on the ground nobody walks and crags on its cliffs. The plants are drawn like the grass
// (grass.gdshader, vertex colours, 32 m chunks, no colliders or shadows), the ferns from one painted frond, and all draw from generators
// of their own, so none moves a scatter stream.
public partial class World
{
    private ShaderMaterial groundMaterial=null!;
    private readonly List<(Vector2 At,float Radius,float Litter)> crowns=new();
    private readonly List<Vector3> feet=new(),brows=new();
    private readonly List<(Vector3 P,Vector3 N)> faces=new();
    private readonly List<(Vector2 At,int Petal)> flowers=new();
    private static readonly Color[] Petals={new("f3f0e4"),new("f2d566"),new("b3a3e0"),new("efb7c0")};
    // Where they grow: clear of both villages' yards, and not at the station.
    private static bool Wild(float x,float z)=>x<StationWest&&!(Math.Abs(x)<42&&z>-2&&z<76)&&!(Math.Abs(x)<30&&z>-284&&z<-230);
    // Each crown Tree() noted, painted into the ground's cover_map over the 1 m ground at 2 px a metre: its litter at the trunk, running
    // out at 2.2 crown radii under the cedars, so a stand's floors run together, and at 1.5 under the others. terrain.gdshader lays needles and leaf litter by it, and bare earth round the roots.
    private void Cover()
    {
        var area=FineAreas.Aggregate((a,b)=>a.Merge(b));const int per=2;int w=area.Size.X*per,h=area.Size.Y*per;var map=new byte[w*h];
        foreach(var (at,radius,litter) in crowns)
        {
            float r=radius*(litter<1?1.5f:2.2f)*per;var c=(at-(Vector2)area.Position)*per;
            for(int y=Math.Max(1,(int)(c.Y-r));y<=Math.Min(h-2,(int)(c.Y+r));y++)for(int x=Math.Max(1,(int)(c.X-r));x<=Math.Min(w-2,(int)(c.X+r));x++)
                map[y*w+x]=Math.Max(map[y*w+x],(byte)(255*litter*Math.Clamp(1.6f*(1-new Vector2(x+.5f,y+.5f).DistanceTo(c)/r),0,1)));
        }
        groundMaterial.SetShaderParameter("cover_map",ImageTexture.CreateFromImage(Image.CreateFromData(w,h,false,Image.Format.R8,map)));
        groundMaterial.SetShaderParameter("cover_rect",new Vector4(area.Position.X,area.Position.Y,area.Size.X,area.Size.Y));
    }
    // Where Carve() has floors to measure from beyond the play area: over Tunnel Mountain.
    private static bool Carved(float x,float z)=>x>HalfWidth&&z<RelaySouth+40&&z>MazeFine.Position.Y-60;
    // How wooded the ground nobody walks is, 0 to 1: the mountains beyond the play area from their cliffs' brows, clear of the sea, the beach
    // and the gorges' water, and the relay road's block and Tunnel Mountain from 8 m off any floor; not yet the station's side. Ground()
    // writes it into the terrain's colour, which paints the woods' floor, and Flora() stands the trees by it.
    public static float Forest(float x,float z)
    {
        if(x>=StationWest||Sea(x,z)>0||Sea(x-8,z)>0||Sea(x,z+8)>0)return 0;
        bool play=InPlay(x,z);if(play&&!(z<RelaySouth-4&&z>RelayNorth+4))return 0;
        float f=play?1:Mathf.SmoothStep(3,7,Beyond(x,z))*Mathf.SmoothStep(1.5f,3.5f,Shore(x,z));
        if(f>0&&(play||Carved(x,z))){var c=Carve(x,z);f*=Mathf.SmoothStep(6,10,play?c.Edge:c.Maze);}
        return f*(1-Mathf.SmoothStep(StationWest-20,StationWest,x));
    }
    // Cedar stands where it is over 0, broadleaf under: terrain.gdshader has the same waves.
    private static float Stands(float x,float z)=>Mathf.Sin(x*.045f+1.3f)*Mathf.Sin(z*.05f)+.5f*Mathf.Sin(x*.11f-z*.09f)+.3f*Mathf.Sin(x*.023f+z*.031f);
    private void Flora()
    {
        var r=new RandomNumberGenerator{Seed=9011};
        Vector3 At(Vector2 q)=>new(q.X,Height(q.X,q.Y),q.Y);
        float Gap(float x,float z)=>InPlay(x,z)?Math.Min(RoadGap(x,z),PathGap(x,z)):RoadGap(x,z);
        // The ground's steepest rise or fall half a metre off, as a slope.
        float Slope(Vector2 q){float y=Height(q.X,q.Y),most=0;for(int i=0;i<4;i++){var d=Vector2.FromAngle(i*Mathf.Pi/2)*.5f;most=Math.Max(most,Math.Abs(Height(q.X+d.X,q.Y+d.Y)-y));}return most*2;}
        bool Level(Vector2 q)=>Slope(q)<.5f;
        bool Open(Vector2 q)=>Wild(q.X,q.Y)&&Gap(q.X,q.Y)>3.3f&&Shore(q.X,q.Y)>=.34f&&Level(q);
        // The way to the highest (or lowest) ground 2 m off: into a cliff's foot, out to its brow.
        Vector2 Toward(Vector3 p,float sign)
        {
            Vector2 best=default;float most=0;
            for(int i=0;i<8;i++){var d=Vector2.FromAngle(i*Mathf.Tau/8);float h=sign*(Height(p.X+d.X*2,p.Z+d.Y*2)-p.Y);if(h>most){most=h;best=d;}}
            return best;
        }
        var ferns=new List<(Vector3 P,float Size)>();var clumps=new List<(Vector3 P,float H)>();var fringe=new List<(Vector3 P,float H)>();
        var bushes=new List<(Vector3 P,float Scale,float Yaw,string File)>();var woods=new List<(Vector3 P,float Scale,float Yaw,string File)>();var far=new List<(Vector3 P,float Size,bool Cedar)>();
        foreach(var p in feet)
        {
            float k=r.Randf(),a=r.Randf(),b=r.Randf(),c=r.Randf();if(k>.46f)continue;
            var q=new Vector2(p.X,p.Z)+Toward(p,1)*(k>.36f?.6f:.1f+.45f*a)+Vector2.FromAngle(c*Mathf.Tau)*.25f;if(Slope(q)>(k>.36f?1:1.3f)||k>.36f&&Gap(q.X,q.Y)<3||Cape(q.X,q.Y)>0)continue;
            if(k>.36f)bushes.Add((At(q),.45f+.4f*b,c*Mathf.Tau,a<.5f?"shrub_a":"shrub_b"));else if(k<.15f)ferns.Add((At(q),.5f+.45f*b));else clumps.Add((At(q),.4f+.5f*b));
        }
        foreach(var p in brows)
        {
            float k=r.Randf(),a=r.Randf(),b=r.Randf();if(k>.4f)continue;
            var q=new Vector2(p.X,p.Z)+Toward(p,-1)*(.4f+.5f*a);if(Level(q)&&(Cape(q.X,q.Y)<=0||p.Y>WaterLevel+5))fringe.Add((At(q),.35f+.45f*b));
        }
        // Ferns under the cedars, zelkovas and bamboo.
        foreach(var (at,radius,litter) in crowns)
        {
            if(litter<.8f||!Wild(at.X,at.Y))continue;
            for(int i=r.RandiRange(2,4)+(litter<1?0:3);i>0;i--)
            {
                var q=at+Vector2.FromAngle(r.Randf()*Mathf.Tau)*radius*r.RandfRange(.3f,1.7f);float size=r.RandfRange(.45f,.9f);
                if(Open(q))ferns.Add((At(q),size));
            }
            var by=at+Vector2.FromAngle(r.Randf()*Mathf.Tau)*r.RandfRange(.7f,1.3f);float scale=r.RandfRange(.4f,.65f),yaw=r.Randf()*Mathf.Tau;
            if(r.Randf()<.5f&&Open(by))bushes.Add((At(by),scale,yaw,r.Randf()<.5f?"shrub_a":"shrub_b"));
        }
        // Flowers where the spheres stood along the pass road and the forest valley, in drifts on the meadows and on Tunnel Mountain's floors.
        for(int i=0;i<700;i++)
        {
            var q=i<360?new Vector2(r.RandfRange(-62,62),r.RandfRange(-296,74)):new Vector2(r.RandfRange(MazeFine.Position.X,MazeFine.End.X),r.RandfRange(MazeFine.Position.Y,MazeFine.End.Y));
            int petal=r.RandiRange(0,3);bool floor=i<360?Math.Abs(q.X-RoadX(q.Y))>4:Carve(q.X,q.Y).Maze<-.4f;
            if(floor&&Open(q))flowers.Add((q,petal));
        }
        // Dune grass where the turf meets the sand.
        var dunes=new List<(Vector3 P,float H)>();
        bool Dune(Vector2 q)=>Math.Max(Sea(q.X-6,q.Y),Sea(q.X,q.Y+6))>.5f&&Shore(q.X,q.Y)>1&&Shore(q.X,q.Y)<2.8f&&Level(q);
        for(int i=0;i<3600;i++)
        {
            var q=i%2==0?new Vector2(r.RandfRange(-80,-56),r.RandfRange(-24,96)):new Vector2(r.RandfRange(-80,24),r.RandfRange(70,96));float h=r.RandfRange(.24f,.42f);
            if(Dune(q))dunes.Add((At(q),h));
        }
        // Woods on the ground nobody walks (Forest()), a tree to every 4 m, cedars in stands with broadleaf between them. Within 18 m of a
        // floor or of the play area's edge and 40 m of the 1 m ground, every other one is the tree's own model, clear of the bridges and
        // the viaduct; behind those, and on the far mountains, each is a few faces, which is all a crown among crowns shows.
        bool Spanned(Vector2 q)=>Math.Abs(q.Y+168)<9&&q.X>-HalfWidth&&q.X<112||Decks.Any(d=>(q-d.A-(d.B-d.A)*Math.Clamp((q-d.A).Dot(d.B-d.A)/(d.B-d.A).LengthSquared(),0,1)).Length()<12);
        const int pitch=4;var sites=new List<(Vector2 Q,float S,float Yaw,float Kind,int Variant,bool Odd)>();
        for(int cz=Far.Position.Y;cz<Far.End.Y;cz+=pitch)for(int cx=Far.Position.X;cx<StationWest;cx+=pitch)
            sites.Add((new(cx+r.RandfRange(0,pitch),cz+r.RandfRange(0,pitch)),r.RandfRange(.8f,1.45f),r.Randf()*Mathf.Tau,r.Randf(),r.RandiRange(0,2),((cx+cz)/pitch&1)!=0));
        var stood=sites.AsParallel().AsOrdered().Select(t=>
        {
            var q=t.Q;float slope=Forest(q.X,q.Y)<.5f?9:Slope(q);if(slope>1.2f)return ((Vector3 P,(bool Band,bool Level) Front)?)null;
            bool band=FineAreas.Min(f=>(q-q.Clamp(f.Position,f.End)).Length())<=40&&(InPlay(q.X,q.Y)?Carve(q.X,q.Y).Edge:Math.Min(Beyond(q.X,q.Y)-4,Carved(q.X,q.Y)?Carve(q.X,q.Y).Maze:99))<34;
            return (At(q),(band,slope<.8f));
        }).ToArray();
        for(int i=0;i<sites.Count;i++)
        {
            if(stood[i] is not var (p,front))continue;var (q,s,yaw,kind,variant,odd)=sites[i];bool cedar=Stands(q.X,q.Y)+(kind-.5f)*.6f>0;
            if(!front.Band)far.Add((p,s,cedar));
            else if(odd&&front.Level&&!Spanned(q))woods.Add((p,s,yaw,cedar?$"sugi_{(char)('a'+variant)}":$"keyaki_{(char)('a'+variant)}"));
        }
        // Crags on the cliffs nobody climbs, from 1.5 m outside any floor or the play area's edge and over Mio's head, clear of everything
        // built: sunk half into the face, a few to a stretch, they break its flat run and its brow's line.
        var built=ActorVisual.Descendants(this).OfType<MeshInstance3D>().Where(m=>m.Mesh is BoxMesh or CylinderMesh or SphereMesh||m.Mesh.ResourcePath.StartsWith("res://assets/models/")&&!m.Mesh.ResourcePath.Contains("/props/"))
            .Select(m=>(m.GlobalTransform*m.GetAabb()).Grow(1.5f)).Concat(Parts.SelectMany(t=>new[]{new Aabb(t.From,Vector3.Zero).Grow(5),new Aabb(t.To,Vector3.Zero).Grow(5)})).ToArray();
        var rocks=new List<(Transform3D At,int Kind)>();
        foreach(var (p,n) in faces)
        {
            float k=r.Randf(),a=r.Randf(),b=r.Randf(),c=r.Randf(),e=r.Randf(),more=r.Randf();if(k>.08f)continue;
            float off=InPlay(p.X,p.Z)?(p.Z<RelaySouth-4&&p.Z>RelayNorth+4?Carve(p.X,p.Z).Edge:0):Math.Min(Beyond(p.X,p.Z),Carved(p.X,p.Z)?Carve(p.X,p.Z).Maze:99);
            float size=.7f+1.5f*a*a,low=p.Y;for(int i=0;i<8;i++){var d=Vector2.FromAngle(i*Mathf.Tau/8)*3;low=Math.Min(low,Height(p.X+d.X,p.Z+d.Y));}
            var at=p-n*size*.5f;if(off<1.5f||p.Y-low<2+size||Cape(p.X,p.Z)>0||built.Any(box=>box.HasPoint(at)))continue;
            rocks.Add((new Transform3D(Basis.FromEuler(new(b*Mathf.Tau,c*Mathf.Tau,e*Mathf.Tau)).Scaled(new Vector3(1,.75f+.7f*e,1)*size),at),(int)(k*10000)%CragKinds));
            // Nearly half have a smaller one beside them along the face.
            var along=n.Cross(Vector3.Up);if(more>.45f||along.Length()<.2f)continue;
            var by=p+along.Normalized()*(size*(more<.22f?1.1f:-1.1f));by.Y=Height(by.X,by.Z);float small=size*(.45f+.3f*c);
            if(by.Y-low>=2+small)rocks.Add((new Transform3D(Basis.FromEuler(new(c*Mathf.Tau,e*Mathf.Tau,b*Mathf.Tau)).Scaled(new Vector3(1,.8f+.5f*b,1)*small),by-n*small*.5f),(int)(more*10000)%CragKinds));
        }
        // Round each cape boulders lie tumbled at its foot, on the sand and out into 2.5 m of water, each resting on the bed with its
        // top over the water, and four more trail off its tip as a reef: the Tripo boulder in the cliffs' own stone (Stone()), each
        // with a cylinder to stop Mio, since she can walk or wade up to the nearest.
        var surf=new RandomNumberGenerator{Seed=9037};var reef=new StaticBody3D{Name="Sea rocks"};AddChild(reef);var tumbled=new List<Transform3D>();
        void Awash(Vector2 q,float wide,float squash,float yaw,float lean)
        {
            float bed=Height(q.X,q.Y)-.15f*wide,tall=StoneTall*wide*squash;if(bed+tall<WaterLevel+.15f)return;
            tumbled.Add(new Transform3D(Basis.FromEuler(new(lean,yaw,lean*.6f)).Scaled(new(wide,wide*squash,wide)),new(q.X,bed,q.Y)));
            reef.AddChild(new CollisionShape3D{Shape=new CylinderShape3D{Radius=wide*.4f,Height=tall},Position=new(q.X,bed+tall/2,q.Y)});
        }
        foreach(var (root,tip,radius) in Capes)
        {
            var along=(tip-root).Normalized();var across=along.Orthogonal();float length=(tip-root).Length();
            for(int i=0;i<150;i++)
            {
                var q=root+along*surf.RandfRange(0,length+8)+across*surf.RandfRange(-radius-6,radius+6);float a=surf.Randf(),squash=surf.RandfRange(.8f,1.25f),yaw=surf.Randf()*Mathf.Tau,lean=surf.RandfRange(-.25f,.25f);
                float over=Height(q.X,q.Y)-WaterLevel;if(over>.7f||over<-2.5f||Cape(q.X,q.Y)>.3f||!Enumerable.Range(0,8).Any(k=>Vector2.FromAngle(k*Mathf.Tau/8)*3 is var d&&Cape(q.X+d.X,q.Y+d.Y)>.3f))continue;
                Awash(q,.7f+2.6f*a*a,squash,yaw,lean);
            }
            float off=0;while(off<12&&Height((tip+along*off).X,(tip+along*off).Y)>WaterLevel-.5f)off++;
            for(int i=0;i<4;i++)Awash(tip+along*(off+1+2.6f*i)+across*surf.RandfRange(-3,3),4.6f-.8f*i+surf.RandfRange(-.4f,.4f),surf.RandfRange(.9f,1.3f),surf.Randf()*Mathf.Tau,surf.RandfRange(-.2f,.2f));
        }
        var rocksAwash=new Node3D{Name="Rocks awash"};AddChild(rocksAwash);
        foreach(var cell in tumbled.GroupBy(t=>(Mathf.FloorToInt(t.Origin.X/64),Mathf.FloorToInt(t.Origin.Z/64))))
        {
            var list=cell.ToList();var origin=new Vector3(cell.Key.Item1*64+32,WaterLevel,cell.Key.Item2*64+32);
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=Stone(),InstanceCount=list.Count};
            for(int i=0;i<list.Count;i++)many.SetInstanceTransform(i,new Transform3D(list[i].Basis,list[i].Origin-origin));
            rocksAwash.AddChild(new MultiMeshInstance3D{Name=$"Rocks awash {cell.Key}",Multimesh=many,Position=origin,VisibilityRangeEnd=150,VisibilityRangeEndMargin=10});
        }
        var crags=new Node3D{Name="Crags"};AddChild(crags);
        foreach(var cell in rocks.GroupBy(t=>(t.Kind,Mathf.FloorToInt(t.At.Origin.X/64),Mathf.FloorToInt(t.At.Origin.Z/64))))
        {
            var list=cell.ToList();var origin=new Vector3(cell.Key.Item2*64+32,list.Average(t=>t.At.Origin.Y),cell.Key.Item3*64+32);
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=Crag(cell.Key.Kind),InstanceCount=list.Count};
            for(int i=0;i<list.Count;i++)many.SetInstanceTransform(i,new Transform3D(list[i].At.Basis,list[i].At.Origin-origin));
            crags.AddChild(new MultiMeshInstance3D{Name=$"Crags {cell.Key}",Multimesh=many,Position=origin,VisibilityRangeEnd=150,VisibilityRangeEndMargin=10});
        }
        Stand("Wild shrubs",bushes,90);Stand("Woods",woods,170,false);
        Plants("Far woods",far.Select(f=>f.P),9021,(st,look,origin,k)=>Distant(st,look,far[k].P-origin,far[k].Size,far[k].Cedar),64,0);
        var frond=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/shaders/frond.gdshader")};frond.SetShaderParameter("frond",GD.Load<Texture2D>("res://assets/art/terrain/frond.png"));
        Plants("Ferns",ferns.Select(f=>f.P),9017,(st,look,origin,k)=>Fern(st,look,ferns[k].P-origin,ferns[k].Size),material:frond);
        Plants("Flowers",flowers.Select(f=>At(f.At)),9019,(st,look,origin,k)=>
        {
            var (at,petal)=flowers[k];
            for(int i=look.RandiRange(6,13);i>0;i--)
            {
                var q=at+Vector2.FromAngle(look.Randf()*Mathf.Tau)*look.RandfRange(0,.7f);
                Bloom(st,look,At(q)-origin,look.RandfRange(.2f,.45f),Petals[look.Randf()<.8f?petal:look.RandiRange(0,3)]);
            }
        });
        Grass("Cliff foot grass",clumps,2,Level,8,.55f,new("36501f"),new("93a652"),.18f,9013);
        Grass("Cliff brow grass",fringe,2,Level,6,.75f,new("3a5122"),new("9aa85a"),.3f,9015);
        Grass("Dune grass",dunes,5,Dune,13,.7f,new("46562e"),new("8a9558"),.3f,9023,.38f);
    }
    // Plants in 32 m chunks like Grass(): `plant` draws the k-th of `spots` about its chunk's origin.
    private void Plants(string name,IEnumerable<Vector3> spots,ulong seed,Action<SurfaceTool,RandomNumberGenerator,Vector3,int> plant,int cell=32,float range=80,Material? material=null)
    {
        grassMaterial??=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/shaders/grass.gdshader")};
        var look=new RandomNumberGenerator{Seed=seed};var field=new Node3D{Name=name};AddChild(field);
        foreach(var chunk in spots.Select((p,k)=>(P:p,K:k)).GroupBy(t=>(Mathf.FloorToInt(t.P.X/cell),Mathf.FloorToInt(t.P.Z/cell))))
        {
            var origin=new Vector3((chunk.Key.Item1+.5f)*cell,chunk.Average(t=>t.P.Y),(chunk.Key.Item2+.5f)*cell);
            var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);
            foreach(var (_,k) in chunk)plant(st,look,origin,k);
            st.Index();var m=Mesh(field,$"{name} {chunk.Key}",st.Commit(),origin,material??grassMaterial);
            m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;m.VisibilityRangeEnd=range;m.VisibilityRangeEndMargin=8;
        }
    }
    // Trees and shrubs nobody can walk into: each model's own mesh, one MultiMesh per 64 m cell, with no colliders. The woods cast no shadows:
    // standing along every brow, theirs would lie over every trail under them.
    private readonly Dictionary<string,(Mesh Mesh,Transform3D At)> standMeshes=new();
    private void Stand(string name,List<(Vector3 P,float Scale,float Yaw,string File)> trees,float range,bool shadows=true)
    {
        var field=new Node3D{Name=name};AddChild(field);
        foreach(var cell in trees.GroupBy(t=>(t.File,Mathf.FloorToInt(t.P.X/64),Mathf.FloorToInt(t.P.Z/64))))
        {
            if(!standMeshes.TryGetValue(cell.Key.File,out var model))
            {
                var scene=GD.Load<PackedScene>($"res://assets/models/props/{cell.Key.File}.glb").Instantiate<Node3D>();var source=ActorVisual.Descendants(scene).OfType<MeshInstance3D>().Single();
                var mesh=(Mesh)source.Mesh.Duplicate();for(int i=0;i<mesh.GetSurfaceCount();i++)mesh.SurfaceSetMaterial(i,TreeMaterial(source.Mesh.SurfaceGetMaterial(i)?.ResourceName??""));
                standMeshes[cell.Key.File]=model=(mesh,source.Transform);scene.Free();
            }
            var list=cell.ToList();var origin=new Vector3(cell.Key.Item2*64+32,list.Average(t=>t.P.Y),cell.Key.Item3*64+32);
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=model.Mesh,InstanceCount=list.Count};
            for(int i=0;i<list.Count;i++)many.SetInstanceTransform(i,new Transform3D(Basis.FromEuler(new(0,list[i].Yaw,0)).Scaled(Vector3.One*list[i].Scale),list[i].P-origin)*model.At);
            field.AddChild(new MultiMeshInstance3D{Name=$"{name} {cell.Key}",Multimesh=many,Position=origin,VisibilityRangeEnd=range,VisibilityRangeEndMargin=10,CastShadow=shadows?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off});
        }
    }
    // A crag: a ball of 80 faces, lumpy, cut flat by seven planes, its normals half each face's own and half the ball's, so a face turned from the sun does not read as a hole, in the ground's own material as whole cliff (UV), dry and
    // clear of the roads (UV2), no cliff's foot, beach or wood (colour), so the cliff's rock runs on across it.
    // The Tripo boulder's shape, a metre across with its flat base at its origin, in the ground's own material as sea rock (colour
    // alpha 0), so the rocks at a cape's foot are the cape's own stone.
    private const float StoneTall=.76f;private ArrayMesh? stoneMesh;
    private ArrayMesh Stone()
    {
        if(stoneMesh is {} made)return made;
        var scene=GD.Load<PackedScene>("res://assets/models/boulder.glb").Instantiate<Node3D>();var source=ActorVisual.Descendants(scene).OfType<MeshInstance3D>().Single();
        var to=Transform3D.Identity;for(Node node=source;node is Node3D d;node=node.GetParent())to=d.Transform*to;
        var from=source.Mesh.SurfaceGetArrays(0);var v=((Vector3[])from[(int)Godot.Mesh.ArrayType.Vertex]).Select(q=>to*q).ToArray();
        var n=((Vector3[])from[(int)Godot.Mesh.ArrayType.Normal]).Select(q=>(to.Basis*q).Normalized()).ToArray();scene.Free();
        Vector3 low=v.Aggregate((a,b)=>a.Min(b)),high=v.Aggregate((a,b)=>a.Max(b)),foot=new((low.X+high.X)/2,low.Y,(low.Z+high.Z)/2);float wide=Math.Max(high.X-low.X,high.Z-low.Z);
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex]=v.Select(q=>(q-foot)/wide).ToArray();arrays[(int)Godot.Mesh.ArrayType.Normal]=n;arrays[(int)Godot.Mesh.ArrayType.Index]=from[(int)Godot.Mesh.ArrayType.Index];
        arrays[(int)Godot.Mesh.ArrayType.TexUV]=Enumerable.Repeat(Vector2.One,v.Length).ToArray();arrays[(int)Godot.Mesh.ArrayType.TexUV2]=Enumerable.Repeat(new Vector2(9,9),v.Length).ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Color]=Enumerable.Repeat(new Color(0,1,1,0),v.Length).ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,arrays);mesh.SurfaceSetMaterial(0,groundMaterial);
        return stoneMesh=mesh;
    }
    private const int CragKinds=5;private readonly ArrayMesh?[] cragMeshes=new ArrayMesh?[CragKinds];
    private ArrayMesh Crag(int kind)
    {
        if(cragMeshes[kind] is {} made)return made;
        var look=new RandomNumberGenerator{Seed=9031+(ulong)kind};float g=(1+Mathf.Sqrt(5))/2;
        var v=new Vector3[]{new(-1,g,0),new(1,g,0),new(-1,-g,0),new(1,-g,0),new(0,-1,g),new(0,1,g),new(0,-1,-g),new(0,1,-g),new(g,0,-1),new(g,0,1),new(-g,0,-1),new(-g,0,1)}.Select(q=>q.Normalized()).ToArray();
        int[] f={0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        var cuts=Enumerable.Range(0,7).Select(_=>(N:new Vector3(look.Randfn(),look.Randfn()*.7f,look.Randfn()).Normalized(),D:look.RandfRange(.45f,.8f))).ToArray();
        Vector3 wave=new(look.RandfRange(0,6),look.RandfRange(0,6),look.RandfRange(0,6));
        Vector3 Shape(Vector3 q)
        {
            q*=1+.14f*Mathf.Sin(q.X*4+wave.X)*Mathf.Sin(q.Y*3.3f+wave.Y)+.1f*Mathf.Sin(q.Z*5+wave.Z);
            foreach(var (n,d) in cuts)if(q.Dot(n)>d)q-=n*(q.Dot(n)-d);
            return q;
        }
        var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);
        void T(Vector3 a,Vector3 b,Vector3 c)
        {
            (a,b,c)=(Shape(a),Shape(b),Shape(c));var n=(b-a).Cross(c-a);if(n.Dot(a+b+c)>0){(b,c)=(c,b);n=-n;}
            foreach(var q in new[]{a,b,c}){st.SetNormal((q.Normalized()-n.Normalized()).Normalized());st.SetUV(Vector2.One);st.SetUV2(new(9,9));st.SetColor(new(0,1,1,1));st.AddVertex(q);}
        }
        for(int i=0;i<f.Length;i+=3){Vector3 a=v[f[i]],b=v[f[i+1]],c=v[f[i+2]],ab=(a+b).Normalized(),bc=(b+c).Normalized(),ca=(c+a).Normalized();T(a,ab,ca);T(b,bc,ab);T(c,ca,bc);T(ab,bc,ca);}
        var mesh=st.Commit();mesh.SurfaceSetMaterial(0,groundMaterial);return cragMeshes[kind]=mesh;
    }
    // A tree for the woods behind the first trees and on the far mountains, of a few faces with rounded normals: a cedar's stacked cones,
    // or a broadleaf crown of three lumps over a short trunk, each darker underneath.
    private static void Distant(SurfaceTool st,RandomNumberGenerator look,Vector3 p,float size,bool cedar)
    {
        float shade=look.RandfRange(.75f,1.1f),turn=look.Randf()*Mathf.Tau;const int sides=6;
        Color dark=(new Color(cedar?"0c1f0e":"12280e")*shade).SrgbToLinear(),lit=(new Color(cedar?"1f3d1c":"2c5420")*shade).SrgbToLinear(),bark=new Color("3a2a1d").SrgbToLinear();
        p+=new Vector3(look.RandfRange(-.3f,.3f),0,look.RandfRange(-.3f,.3f));
        void V(Vector3 at,Vector3 n,Color c){st.SetNormal(n);st.SetColor(new(c.R,c.G,c.B,0));st.AddVertex(p+at*size);}
        // A band between two rings about `c`, or a cone or cap where one has no radius; its normals lean out from the axis by `round`.
        void Ring(Vector3 c,float y0,float r0,float y1,float r1,Color c0,Color c1,float round)
        {
            for(int i=0;i<sides;i++)
            {
                float a=turn+i*Mathf.Tau/sides,b=turn+(i+1)*Mathf.Tau/sides;Vector3 da=new(Mathf.Cos(a),0,Mathf.Sin(a)),db=new(Mathf.Cos(b),0,Mathf.Sin(b));
                Vector3 N(Vector3 d,float y,float rr)=>(d*rr+Vector3.Up*((y-(y0+y1)/2)*round+Math.Max(r0,r1)*.5f)).Normalized();
                if(r0>0){V(c+da*r0+Vector3.Up*y0,N(da,y0,r0),c0);V(c+db*r0+Vector3.Up*y0,N(db,y0,r0),c0);V(c+db*r1+Vector3.Up*y1,N(db,y1,r1),c1);}
                if(r1>0){V(c+da*r0+Vector3.Up*y0,N(da,y0,r0),c0);V(c+db*r1+Vector3.Up*y1,N(db,y1,r1),c1);V(c+da*r1+Vector3.Up*y1,N(da,y1,r1),c1);}
            }
        }
        if(cedar)
        {
            Ring(default,-.5f,.3f,2.4f,.25f,bark,bark,0);
            float[] foot={1.6f,4,6.6f,8.6f},top={4.6f,7.2f,9.4f,11.5f},wide={2.2f,1.9f,1.4f,.9f};
            for(int i=0;i<4;i++){float w=wide[i]*look.RandfRange(.85f,1.15f);Ring(default,foot[i],w,top[i],i<3?w*.3f:0,dark.Lerp(lit,i*.12f),dark.Lerp(lit,.5f+i*.16f),.4f);}
        }
        else
        {
            Ring(default,-.5f,.35f,3.4f,.25f,bark,bark,0);
            for(int i=0;i<3;i++)
            {
                float a=turn+i*2.3f+look.RandfRange(-.4f,.4f),r=i==0?3:look.RandfRange(2,2.6f),h=r*.62f;var c=i==0?new Vector3(0,5.4f,0):new Vector3(Mathf.Cos(a)*1.9f,look.RandfRange(4,4.9f),Mathf.Sin(a)*1.9f);
                Color under=dark*look.RandfRange(.85f,1.1f),over=lit*look.RandfRange(.85f,1.15f);
                Ring(c,-h,0,-h*.5f,r*.87f,under,under.Lerp(over,.25f),1.4f);Ring(c,-h*.5f,r*.87f,h*.5f,r*.87f,under.Lerp(over,.25f),under.Lerp(over,.8f),1.4f);Ring(c,h*.5f,r*.87f,h,0,under.Lerp(over,.8f),over,1.4f);
            }
        }
    }
    // A fern: fronds arching out from one crown and a couple of young ones standing in it, each the painted frond (frond.gdshader) on a
    // strip bent along its stem and folded a little about it. FrondRect is the frond's box in the painting, as (u, v, width, height).
    private static readonly Rect2 FrondRect=new(102/1024f,5/1536f,818/1024f,1527/1536f);
    private static void Fern(SurfaceTool st,RandomNumberGenerator look,Vector3 p,float size)
    {
        float shade=look.RandfRange(.8f,1.15f),turn=look.Randf()*Mathf.Tau;int fronds=look.RandiRange(6,9);
        for(int f=0;f<fronds+2;f++)
        {
            bool young=f>=fronds;float a=turn+f*Mathf.Tau/fronds+look.RandfRange(-.3f,.3f),l=size*(young?look.RandfRange(.45f,.65f):look.RandfRange(.75f,1.15f)),rise=young?1:look.RandfRange(.45f,.95f);
            float half=l*FrondRect.Size.X/FrondRect.Size.Y*1024/1536/2,tone=shade*look.RandfRange(.9f,1.1f);
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var side=new Vector3(-dir.Z,0,dir.X);
            Vector3 Stem(float t)=>young?p+dir*(l*.45f*t)+Vector3.Up*(l*(1.2f*t-.4f*t*t)):p+dir*(l*t)+Vector3.Up*(l*rise*(1.5f*t-1.25f*t*t));
            void V(float t,float s)
            {
                var along=(Stem(t+.02f)-Stem(t-.02f)).Normalized();var n=side.Cross(along);if(n.Y<0)n=-n;float k=tone*Mathf.Lerp(.22f,.5f,t);
                st.SetNormal((n-side*(s*.3f)).Normalized());st.SetColor(new(k*.85f,k,k*.9f,t*.6f));st.SetUV(new(FrondRect.Position.X+(s*.5f+.5f)*FrondRect.Size.X,FrondRect.End.Y-t*FrondRect.Size.Y));
                st.AddVertex(Stem(t)+side*(s*half)+n*(half*.25f));
            }
            const int rows=5;
            for(int i=0;i<rows;i++){float t0=i/(float)rows,t1=(i+1f)/rows;V(t0,-1);V(t0,1);V(t1,1);V(t0,-1);V(t1,1);V(t1,-1);}
        }
    }
    // A flower: a stem, two leaves at its foot and a head of six petals round a yellow eye, tipped a little off level.
    private static void Bloom(SurfaceTool st,RandomNumberGenerator look,Vector3 p,float h,Color petal)
    {
        float a=look.Randf()*Mathf.Tau,size=look.RandfRange(.038f,.06f),shade=look.RandfRange(.85f,1.08f);
        var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var side=new Vector3(-dir.Z,0,dir.X);var top=p+Vector3.Up*h+dir*h*.2f;
        Color green=new Color("4d6b2c").SrgbToLinear(),leaf=new Color("7f9b48").SrgbToLinear(),eye=new Color(petal.G>petal.B+.2f?"c98a2a":"e6bd3c").SrgbToLinear(),rim=(petal*shade).SrgbToLinear();
        void V(Vector3 v,Color c,float sway){st.SetNormal(Vector3.Up);st.SetColor(new(c.R,c.G,c.B,sway));st.AddVertex(v);}
        V(p-side*.008f,green,0);V(p+side*.008f,green,0);V(top,leaf,.8f);
        foreach(float s in new[]{-1f,1f}){V(p,green,0);V(p+side*s*.03f+Vector3.Up*.05f,leaf,.1f);V(p+(dir*.4f+side*s)*.11f+Vector3.Up*.07f,leaf,.2f);}
        var axis=(Vector3.Up+dir*.45f).Normalized();var u=axis.Cross(side).Normalized();var v=axis.Cross(u);
        for(int i=0;i<6;i++)
        {
            float b=a+i*Mathf.Tau/6;
            V(top,eye,.8f);V(top+(u*Mathf.Cos(b-.36f)+v*Mathf.Sin(b-.36f))*size,rim,.8f);V(top+(u*Mathf.Cos(b+.36f)+v*Mathf.Sin(b+.36f))*size,rim,.8f);
        }
    }
}
