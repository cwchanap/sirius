using Godot;
namespace Hoshikawa;
// What grows wild: the litter under the trees, ferns under them and along the cliffs' feet, long grass at the cliffs' feet and brows, and
// flowers in clusters. The plants are drawn like the grass (grass.gdshader, vertex colours, 32 m chunks, no colliders or shadows) and
// draw from generators of their own, so none moves a scatter stream.
public partial class World
{
    private ShaderMaterial groundMaterial=null!;
    private readonly List<(Vector2 At,float Radius,float Litter)> crowns=new();
    private readonly List<Vector3> feet=new(),brows=new();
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
            var q=new Vector2(p.X,p.Z)+Toward(p,1)*(k>.36f?.6f:.1f+.45f*a)+Vector2.FromAngle(c*Mathf.Tau)*.25f;if(Slope(q)>(k>.36f?1:1.3f)||k>.36f&&Gap(q.X,q.Y)<3)continue;
            if(k>.36f)bushes.Add((At(q),.45f+.4f*b,c*Mathf.Tau,a<.5f?"shrub_a":"shrub_b"));else if(k<.15f)ferns.Add((At(q),.5f+.45f*b));else clumps.Add((At(q),.4f+.5f*b));
        }
        foreach(var p in brows)
        {
            float k=r.Randf(),a=r.Randf(),b=r.Randf();if(k>.4f)continue;
            var q=new Vector2(p.X,p.Z)+Toward(p,-1)*(.4f+.5f*a);if(Level(q))fringe.Add((At(q),.35f+.45f*b));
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
            var q=i%2==0?new Vector2(r.RandfRange(-80,-56),r.RandfRange(-24,96)):new Vector2(r.RandfRange(-80,24),r.RandfRange(70,96));float h=r.RandfRange(.18f,.34f);
            if(Dune(q))dunes.Add((At(q),h));
        }
        // Woods on the mountains nobody walks: the trees' own models from 8 m off any floor, clear of the bridges and the viaduct, in woods
        // and clearings; from 40 m beyond the 1 m ground, cedars and zelkovas of a few faces each.
        float Wood(float x,float z)=>Mathf.Sin(x*.045f+1.3f)*Mathf.Sin(z*.05f)+.5f*Mathf.Sin(x*.11f-z*.09f)+.3f*Mathf.Sin(x*.023f+z*.031f);
        bool Spanned(Vector2 q)=>Math.Abs(q.Y+168)<9&&q.X>-HalfWidth&&q.X<112||Decks.Any(d=>(q-d.A-(d.B-d.A)*Math.Clamp((q-d.A).Dot(d.B-d.A)/(d.B-d.A).LengthSquared(),0,1)).Length()<12);
        bool Land(Vector2 q)=>q.X<StationWest&&Sea(q.X,q.Y)==0&&Sea(q.X-8,q.Y)==0&&Sea(q.X,q.Y+8)==0&&Shore(q.X,q.Y)>=(InPlay(q.X,q.Y)?.34f:1.5f)&&Level(q)&&Wood(q.X,q.Y)>-.35f;
        for(int cz=Far.Position.Y;cz<Far.End.Y;cz+=6)for(int cx=Far.Position.X;cx<StationWest;cx+=6)
        {
            var q=new Vector2(cx+r.RandfRange(0,6),cz+r.RandfRange(0,6));float s=r.RandfRange(.8f,1.45f),yaw=r.Randf()*Mathf.Tau,kind=r.Randf();int variant=r.RandiRange(0,2);
            if(!Land(q))continue;
            if(FineAreas.Min(f=>(q-q.Clamp(f.Position,f.End)).Length())>40){far.Add((At(q),s,kind<.7f));continue;}
            var c=Carve(q.X,q.Y);
            if(c.Maze<8||Spanned(q)||(InPlay(q.X,q.Y)?!(q.Y<RelaySouth-4&&q.Y>RelayNorth+4&&c.Edge>8):Beyond(q.X,q.Y)<5)||kind>.8f)continue;
            woods.Add((At(q),s,yaw,kind<.55f?$"sugi_{(char)('a'+variant)}":$"keyaki_{(char)('a'+variant)}"));
        }
        Stand("Wild shrubs",bushes,90);Stand("Woods",woods,170);
        Plants("Far woods",far.Select(f=>f.P),9021,(st,look,origin,k)=>Distant(st,look,far[k].P-origin,far[k].Size,far[k].Cedar),64,0);
        Plants("Ferns",ferns.Select(f=>f.P),9017,(st,look,origin,k)=>Fern(st,look,ferns[k].P-origin,ferns[k].Size));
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
        Grass("Dune grass",dunes,4,Dune,9,.5f,new("46562e"),new("7f8e50"),.15f,9023);
    }
    // Plants in 32 m chunks like Grass(): `plant` draws the k-th of `spots` about its chunk's origin.
    private void Plants(string name,IEnumerable<Vector3> spots,ulong seed,Action<SurfaceTool,RandomNumberGenerator,Vector3,int> plant,int cell=32,float range=80)
    {
        grassMaterial??=new ShaderMaterial{Shader=GD.Load<Shader>("res://assets/shaders/grass.gdshader")};
        var look=new RandomNumberGenerator{Seed=seed};var field=new Node3D{Name=name};AddChild(field);
        foreach(var chunk in spots.Select((p,k)=>(P:p,K:k)).GroupBy(t=>(Mathf.FloorToInt(t.P.X/cell),Mathf.FloorToInt(t.P.Z/cell))))
        {
            var origin=new Vector3((chunk.Key.Item1+.5f)*cell,chunk.Average(t=>t.P.Y),(chunk.Key.Item2+.5f)*cell);
            var st=new SurfaceTool();st.Begin(Godot.Mesh.PrimitiveType.Triangles);
            foreach(var (_,k) in chunk)plant(st,look,origin,k);
            st.Index();var m=Mesh(field,$"{name} {chunk.Key}",st.Commit(),origin,grassMaterial);
            m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;m.VisibilityRangeEnd=range;m.VisibilityRangeEndMargin=8;
        }
    }
    // Trees and shrubs nobody can walk into: each model's own mesh, one MultiMesh per 64 m cell, with no colliders.
    private readonly Dictionary<string,(Mesh Mesh,Transform3D At)> standMeshes=new();
    private void Stand(string name,List<(Vector3 P,float Scale,float Yaw,string File)> trees,float range)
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
            field.AddChild(new MultiMeshInstance3D{Name=$"{name} {cell.Key}",Multimesh=many,Position=origin,VisibilityRangeEnd=range,VisibilityRangeEndMargin=10});
        }
    }
    // A tree for the far mountains, of a few faces: a cedar's stacked cones or a zelkova's rounded crown on a trunk.
    private static void Distant(SurfaceTool st,RandomNumberGenerator look,Vector3 p,float size,bool cedar)
    {
        float shade=look.RandfRange(.75f,1.1f),turn=look.Randf()*Mathf.Tau;const int sides=6;
        Color dark=(new Color(cedar?"132a14":"1f3a18")*shade).SrgbToLinear(),lit=(new Color(cedar?"2a4a22":"3f6a2a")*shade).SrgbToLinear(),bark=new Color("4a3524").SrgbToLinear();
        void Ring(float y0,float r0,float y1,float r1,Color c0,Color c1)
        {
            for(int i=0;i<sides;i++)
            {
                float a=turn+i*Mathf.Tau/sides,b=turn+(i+1)*Mathf.Tau/sides;Vector3 da=new(Mathf.Cos(a),0,Mathf.Sin(a)),db=new(Mathf.Cos(b),0,Mathf.Sin(b));
                float tilt=(r0-r1)/Math.Max(.01f,y1-y0);Vector3 na=(da+Vector3.Up*tilt).Normalized(),nb=(db+Vector3.Up*tilt).Normalized();
                void V(Vector3 d,Vector3 n,float y,float rr,Color c){st.SetNormal(n);st.SetColor(new(c.R,c.G,c.B,0));st.AddVertex(p+d*rr*size+Vector3.Up*y*size);}
                V(da,na,y0,r0,c0);V(db,nb,y0,r0,c0);V(db,nb,y1,r1,c1);
                if(r1>0){V(da,na,y0,r0,c0);V(db,nb,y1,r1,c1);V(da,na,y1,r1,c1);}
            }
        }
        if(cedar){Ring(-.5f,.3f,3,.25f,bark,bark);Ring(2,2.3f,5,1.4f,dark,dark.Lerp(lit,.4f));Ring(4.4f,1.9f,8,.9f,dark,dark.Lerp(lit,.7f));Ring(7.2f,1.3f,11,0,dark.Lerp(lit,.4f),lit);}
        else{Ring(-.5f,.35f,3.2f,.3f,bark,bark);Ring(2.6f,2.2f,4.6f,3.7f,dark,dark.Lerp(lit,.5f));Ring(4.6f,3.7f,6.6f,2.9f,dark.Lerp(lit,.5f),lit);Ring(6.6f,2.9f,8,0,lit,lit);}
    }
    // A fern: fronds arching out from one crown, each a row of pinnae either side of its stem, longest a third of the way out.
    private static void Fern(SurfaceTool st,RandomNumberGenerator look,Vector3 p,float size)
    {
        float shade=look.RandfRange(.8f,1.12f),turn=look.Randf()*Mathf.Tau;int fronds=look.RandiRange(5,7);
        Color root=(new Color("223a1b")*shade).SrgbToLinear(),tip=(new Color("5c8a3c")*shade).SrgbToLinear();
        for(int f=0;f<fronds;f++)
        {
            float a=turn+f*Mathf.Tau/fronds+look.RandfRange(-.3f,.3f),l=size*look.RandfRange(.7f,1.1f),rise=look.RandfRange(.5f,.95f);
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var side=new Vector3(-dir.Z,0,dir.X);var n=(Vector3.Up+dir*.3f).Normalized();
            Vector3 Stem(float t)=>p+dir*(l*t)+Vector3.Up*(l*rise*(1.5f*t-1.25f*t*t));
            void V(Vector3 v,float t,float lift){var c=root.Lerp(tip,Math.Min(1,t+lift));st.SetNormal(n);st.SetColor(new(c.R,c.G,c.B,t*.6f));st.AddVertex(v);}
            const int rows=9;
            for(int i=0;i<rows;i++)
            {
                float t0=.08f+.9f*i/rows,t1=.08f+.9f*(i+1)/rows,tm=(t0+t1)/2,w=l*(.04f+.2f*Mathf.Pow(1-tm,.7f)*Mathf.SmoothStep(0,.3f,tm));
                foreach(float s in new[]{-1f,1f}){V(Stem(t0),t0,0);V(Stem(t1),t1,0);V(Stem(tm+.05f)+side*(s*w)-Vector3.Up*(w*.3f),tm,.3f);}
            }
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
