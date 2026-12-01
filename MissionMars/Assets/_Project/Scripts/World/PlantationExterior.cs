using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>A buried barrel-vault greenhouse with an exposed pressure door at the +Z end.</summary>
    internal static class PlantationExterior
    {
        const float HalfLength = 6.9f;
        const float CabinRadius = 2.8f;
        const float Cover = 1.5f;
        const float Radius = CabinRadius + Cover;
        const float Course = .41f;

        public static void Build(Transform root)
        {
            if (FromModel(root)) return; // the finished GLB model (Assets/Paid/Resources/Paid/PlantationExterior.glb)
            BuildInCode(root);
        }

        /// <summary>The plantation from the GLB file. Its parts have names: "Airlock door", "Airlock light",
        /// "Plantation power socket" (with "Cable receptacle" and "SocketLamp"), "Rover tread impressions".</summary>
        static bool FromModel(Transform root)
        {
            var prefab = R.Model("P_PlantationExterior"); if (!prefab) return false;
            var inst = Object.Instantiate(prefab, root, false); inst.name = "PlantationExteriorModel";
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            Transform door = null, socket = null, plug = null, lamp = null, socketLamp = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Airlock door")) door = t;
                else if (t.name.StartsWith("Plantation power socket")) socket = t;
                else if (t.name.StartsWith("Cable receptacle")) plug = t;
                else if (t.name.StartsWith("Airlock light")) lamp = t;
                else if (t.name == "SocketLamp") socketLamp = t;
            }
            // solid: you cannot walk or drive through the soil, the bags or the airlock (the tyre tracks on the ground stay flat)
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                if (!mf.name.StartsWith("Rover tread")) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (!door) return false;
            MarsWorld.GreenhouseDoor = Interactable.Add(door.gameObject, "Go into", "PLANTATION (grow food)", null);
            MarsWorld.GreenhouseDoor.Range = 5f;
            MarsWorld.GreenhouseDoorPanel = null;
            var stand = door.position + root.forward * 2.6f;
            MarsWorld.GreenhouseOutside = MarsWorld.G(stand.x, stand.z, .1f);
            MarsWorld.GreenhouseOutsideYaw = root.eulerAngles.y;
            if (lamp)
            {
                var l = lamp.GetComponent<Light>(); if (!l) l = lamp.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 7f; l.intensity = 2.2f;
                l.color = new Color(1f, .9f, .75f); l.shadows = LightShadows.None;
            }
            if (socket)
            {
                MarsWorld.FarmSocket = Interactable.Add(socket.gameObject, "Plug the cable into", "the PLANTATION POWER SOCKET", null);
                MarsWorld.FarmSocket.Range = 3.5f;
                MarsWorld.FarmSocketPoint = plug ? plug.position : socket.position + Vector3.up;
                if (socketLamp)
                {   // red until a cable is plugged in (MarsWorld.SocketOn turns it green)
                    socketLamp.SetParent(socket, true);
                    foreach (var r in socketLamp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = R.Emissive(Color.black, new Color(3f, .4f, .2f));
                }
            }
            return true;
        }

        static void BuildInCode(Transform root)
        {
            var soil =R.LitTex("plantation_soil_diff", "plantation_soil_nor", new Color(1f,.74f,.58f), .36f,.09f);
            var fabric = R.LitTex("plantation_bag_diff", null, new Color(.89f,.80f,.70f), 1.25f,.18f);
            var metal = R.Lit(new Color(.56f,.59f,.58f),.43f,.57f);
            var enamel = R.Lit(new Color(.83f,.83f,.77f),.36f,.18f);
            var seal = R.Lit(new Color(.16f,.18f,.18f),.29f,.23f);

            CoverHabitat(root, soil);
            RetainingWalls(root, fabric);
            Entrance(root, metal, enamel, seal);
            Services(root, metal, enamel, seal);
            Tracks(root, R.LitTex("plantation_bag_diff", null, new Color(.66f,.48f,.37f), 1,.08f));
        }

        static float Grade(Transform root, float x, float z)
        {
            var p = root.TransformPoint(new Vector3(x,0,z));
            return MarsTerrain.H(p.x,p.z) - root.position.y;
        }

        static void CoverHabitat(Transform root, Material soil)
        {
            const int arches = 21, segments = 24;
            var mesh = new Surface();
            var rings = new int[segments+1,arches+1];
            for (int k=0;k<=segments;k++)
            {
                float z = Mathf.Lerp(-HalfLength,HalfLength,k/(float)segments);
                for (int j=0;j<=arches;j++)
                {
                    float a = Mathf.PI*j/arches;
                    float grit = .18f*(Mathf.PerlinNoise(j*.53f+7,k*.41f)-.5f);
                    float r = Radius + grit;
                    float x = r*Mathf.Cos(a);
                    float y = Grade(root,x,z) + (r+.20f)*Mathf.Sin(a)-.18f;
                    rings[k,j] = mesh.Point(new Vector3(x,y,z),new Vector2(a*Radius,z));
                }
            }
            for (int k=0;k<segments;k++)
                for (int j=0;j<arches;j++)
                    mesh.Quad(rings[k,j],rings[k,j+1],rings[k+1,j+1],rings[k+1,j]);
            foreach (int k in new[]{0,segments})
            {
                var centre = new Vector3(0,Grade(root,0,k==0?-HalfLength:HalfLength)-.18f,k==0?-HalfLength:HalfLength);
                for (int j=0;j<arches;j++)
                {
                    Vector3 a=mesh.vertices[rings[k,j]], b=mesh.vertices[rings[k,j+1]];
                    int mid=mesh.Point(centre,new Vector2(centre.x,centre.y));
                    int ia=mesh.Point(a,new Vector2(a.x,a.y)), ib=mesh.Point(b,new Vector2(b.x,b.y));
                    if(k==0) mesh.Tri(mid,ib,ia); else mesh.Tri(mid,ia,ib);
                }
            }
            var mantle = mesh.Make("Loose soil over pressure vault",root,soil);
            mantle.AddComponent<MeshCollider>().sharedMesh=mantle.GetComponent<MeshFilter>().sharedMesh;
        }

        static void RetainingWalls(Transform root,Material fabric)
        {
            var sacks=new Surface();
            var seams=new Surface();
            var random=new System.Random(153);
            // Alternate half-length starters so the vertical joints never align.
            void CourseOfBags(float from,float to,int row,System.Action<float,float> place)
            {
                const float pitch=1.54f;
                int count=Mathf.Max(1,Mathf.RoundToInt((to-from)/pitch));
                float step=(to-from)/count;
                float start=from;
                for(int n=0;n<=count;n++)
                {
                    float end=Mathf.Min(to,from+(n+(row%2==0?1f:.5f))*step);
                    if(end-start>.08f) place((start+end)*.5f,end-start);
                    start=end;
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int row=0;row<5;row++)
                {
                    float h=(row+.5f)*Course-.10f;
                    float x=side*(Mathf.Sqrt(Radius*Radius-h*h)+.16f);
                    CourseOfBags(-HalfLength,HalfLength,row,(z,length)=>{
                        var p=new Vector3(x,Grade(root,x,z)+h,z);
                        Bag(sacks,seams,p,length,90,side,random);
                    });
                }
                // The two front piers leave a clear opening right up to the airlock lintel.
                for(int row=0;row<9;row++)
                {
                    float h=(row+.5f)*Course-.10f;
                    float width=Mathf.Sqrt(Radius*Radius-h*h)+.22f;
                    float z=side*(HalfLength+.12f-row*.018f);
                    void Place(float x,float length) =>
                        Bag(sacks,seams,new Vector3(x,Grade(root,x,z)+h,z),length,0,side,random);
                    if(side==1 && row<=6)
                    {
                        CourseOfBags(-width,-1.39f,row,Place);
                        CourseOfBags(1.39f,width,row,Place);
                    }
                    else CourseOfBags(-width,width,row,Place);
                }
            }
            var wall=sacks.Make("Staggered regolith bags",root,fabric);
            seams.Make("Folded bag seams",root,R.Lit(new Color(.41f,.28f,.20f),.14f));
            // Continuous low collision faces keep the rover and astronaut out of the retaining courses.
            for(int side=-1;side<=1;side+=2)
            {
                Solid(wall.transform,new Vector3(side*4.27f,.78f,0),new Vector3(.79f,2.10f,13.85f));
                Solid(wall.transform,new Vector3(side*2.77f,.88f,HalfLength+.13f),new Vector3(2.74f,2.14f,.79f));
            }
            Solid(wall.transform,new Vector3(0,.9f,-HalfLength-.13f),new Vector3(8.1f,2.2f,.79f));
        }

        static void Bag(Surface mesh,Surface seams,Vector3 centre,float length,float yaw,int outward,System.Random random)
        {
            float drift=(float)random.NextDouble()-.5f;
            var rotation=Quaternion.Euler(drift*1.5f,yaw+drift*2.4f,drift*1.9f);
            const int sides=8;
            int first=mesh.vertices.Count;
            float tex=(float)random.NextDouble()*8;
            for(int ring=0;ring<4;ring++)
            {
                bool lip=ring==0||ring==3;
                float along=ring==0?-1: ring==1?-.73f:ring==2?.72f:1;
                for(int j=0;j<sides;j++)
                {
                    float a=(j+.5f)*2*Mathf.PI/sides;
                    float c=Mathf.Cos(a),s=Mathf.Sin(a);
                    float y=Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.63f)*(.245f+drift*.016f)*(lip?.49f:1);
                    float z=Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.64f)*.437f*(lip?.79f:ring==2?1:.96f);
                    var v=new Vector3(along*(length*.5f-.014f)+y*drift*.07f,y,z);
                    mesh.Point(centre+rotation*v,new Vector2(tex+v.x,.43f*a));
                }
            }
            for(int ring=0;ring<3;ring++)
                for(int j=0;j<sides;j++)
                {
                    int k=(j+1)%sides, left=first+ring*sides, right=left+sides;
                    mesh.Quad(left+j,left+k,right+k,right+j);
                }
            // A raised folded hem follows the sag of the outward face and pinches at both ends.
            Vector3 Hem(int ring,float offset)
            {
                int at=first+ring*sides;
                var top=mesh.vertices[at+(outward>0?1:6)];
                var low=mesh.vertices[at+(outward>0?2:5)];
                float t=(ring==0 || ring==3 ? .46f : .62f)+offset;
                return Vector3.Lerp(top,low,t)+rotation*Vector3.forward*(outward*.006f);
            }
            for(int ring=0;ring<3;ring++)
            {
                int a=outward>0?ring:ring+1, b=outward>0?ring+1:ring;
                seams.Face(Hem(a,.025f),Hem(b,.025f),Hem(b,-.025f),Hem(a,-.025f));
            }
            for(int j=1;j<sides-1;j++)
            {
                mesh.Tri(first,first+j+1,first+j);
                int end=first+3*sides;
                mesh.Tri(end,end+j,end+j+1);
            }
        }

        static void Solid(Transform root,Vector3 centre,Vector3 size)
        {
            var collider=root.gameObject.AddComponent<BoxCollider>();
            collider.center=centre; collider.size=size;
        }

        static GameObject Box(Transform parent,string name,Vector3 centre,Vector3 size,Material mat,bool solid=false)
            => ProcMesh.Prim(PrimitiveType.Cube,name,parent,centre,size,mat,null,solid);

        static void Entrance(Transform root,Material steel,Material enamel,Material seal)
        {
            var lockRoot=new GameObject("Pressure airlock").transform;
            lockRoot.SetParent(root,false);
            lockRoot.localPosition=new Vector3(0,Grade(root,0,7.55f),7.55f);
            // A stepped octagonal collar surrounds the recessed pressure hatch.
            var bezel=new Surface();
            Vector2[] corners={new(-1,-.02f),new(1,-.02f),new(1.22f,.22f),new(1.22f,2.24f),
                new(.94f,2.55f),new(-.94f,2.55f),new(-1.22f,2.24f),new(-1.22f,.22f)};
            int[] outside=new int[8], lip=new int[8], inside=new int[8];
            for(int i=0;i<8;i++)
            {
                var p=corners[i]; var uv=p;
                outside[i]=bezel.Point(new Vector3(p.x*1.20f,(p.y-1.25f)*1.15f+1.25f,-.90f),uv);
                lip[i]=bezel.Point(new Vector3(p.x*1.15f,(p.y-1.25f)*1.11f+1.25f,.20f),uv);
                inside[i]=bezel.Point(new Vector3(p.x,(p.y-1.25f)*.96f+1.25f,.15f),uv);
            }
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                bezel.Quad(outside[i],outside[j],lip[j],lip[i]);
                bezel.Quad(lip[i],lip[j],inside[j],inside[i]);
            }
            bezel.Make("Pressed metal entrance collar",lockRoot,steel);
            // The backing is slightly wider than the bevel, sealing the tunnel visually at the doorway.
            Box(lockRoot,"Airlock bulkhead",new Vector3(0,1.31f,-.15f),new Vector3(2.79f,2.83f,.39f),seal,true);
            var hatch=Box(lockRoot,"Airlock door",new Vector3(0,1.21f,.084f),new Vector3(2.13f,2.35f,.09f),enamel,true);
            MarsWorld.GreenhouseDoor=Interactable.Add(hatch,"Go into","PLANTATION (grow food)",null);
            MarsWorld.GreenhouseDoor.Range=5f;
            MarsWorld.GreenhouseDoorPanel=null;
            var stand=lockRoot.TransformPoint(new Vector3(0,0,2.55f));
            MarsWorld.GreenhouseOutside=MarsWorld.G(stand.x,stand.z,.1f);
            MarsWorld.GreenhouseOutsideYaw=lockRoot.eulerAngles.y;

            Box(lockRoot,"Door gasket",new Vector3(.29f,1.20f,.134f),new Vector3(.027f,2.28f,.012f),seal);
            Box(lockRoot,"Inspection port rim",new Vector3(-.33f,1.71f,.145f),new Vector3(.82f,.40f,.055f),steel);
            Box(lockRoot,"Inspection port",new Vector3(-.33f,1.71f,.18f),new Vector3(.71f,.29f,.025f),R.Lit(new Color(.105f,.20f,.23f),.76f,.33f));
            Box(lockRoot,"Lift handle",new Vector3(.79f,1.04f,.198f),new Vector3(.066f,.34f,.095f),R.Orange);
            Box(lockRoot,"Plantation sign",new Vector3(0,2.86f,.245f),new Vector3(2.59f,.43f,.15f),seal);
            Lettering(lockRoot,enamel);
            var lamp=R.Emissive(new Color(.96f,.91f,.76f),new Color(2.1f,1.72f,1.16f));
            Box(lockRoot,"Lamp guard",new Vector3(1.24f,2.08f,.22f),new Vector3(.22f,.37f,.20f),steel);
            Box(lockRoot,"Work lamp",new Vector3(1.24f,2.08f,.329f),new Vector3(.135f,.245f,.028f),lamp);
            var light=new GameObject("Airlock light").AddComponent<Light>();
            light.transform.SetParent(lockRoot,false); light.transform.localPosition=new Vector3(1.20f,2.01f,.52f);
            light.type=LightType.Point; light.color=new Color(1,.84f,.63f); light.intensity=1.1f; light.range=5; light.shadows=LightShadows.None;
        }

        // Stroked lettering lives on the sign itself and needs no font atlas.
        static void Lettering(Transform root,Material enamel)
        {
            // A 2 by 4 grid. Each pair is one pen position and '/' lifts the pen.
            var letters=new Dictionary<char,string> {
                {'P',"0004141202"},{'L',"040010"},{'A',"00041410/0212"},{'N',"00041014"},
                {'T',"0414"},{'I',"0004"},{'O',"0004141000"}
            };
            const string text="PLANTATION";
            var strokes=new Surface();
            for(int i=0;i<text.Length;i++)
            {
                Vector3 At(float x,float y)=>new Vector3(((text.Length-1)*.5f-i)*.222f-(x-.5f)*.135f,2.86f+(y-2)*.063f,.325f);
                void Stroke(Vector3 a,Vector3 b)
                {
                    Vector3 d=(b-a).normalized, side=new Vector3(-d.y,d.x,0)*.0105f;
                    a-=d*.008f; b+=d*.008f;
                    strokes.Face(a-side,b-side,b+side,a+side);
                }
                foreach(string path in letters[text[i]].Split('/'))
                    for(int j=2;j<path.Length;j+=2)
                        Stroke(At(path[j-2]-'0',path[j-1]-'0'),At(path[j]-'0',path[j+1]-'0'));
                if(text[i]=='T') Stroke(At(.5f,4),At(.5f,0));
            }
            strokes.Make("PLANTATION",root,enamel);
        }
        static void Services(Transform root,Material metal,Material enamel,Material seal)
        {
            // The intake projects through the blanket and discharges under a dust hood.
            var vent=new Surface();
            float y=Grade(root,-1.42f,-4.6f)+4.08f;
            var basePoint=new Vector3(-1.42f,y-.32f,-4.6f);
            vent.Pipe(basePoint,basePoint+Vector3.up*.96f,.15f,14);
            vent.Pipe(basePoint+Vector3.up*.53f,basePoint+Vector3.up*.59f,.205f,14);
            vent.Pipe(basePoint+Vector3.up*.94f,basePoint+Vector3.up*1.01f,.32f,16);
            for(int i=0;i<3;i++)
                vent.Pipe(basePoint+Vector3.up*(.69f+.085f*i),basePoint+Vector3.up*(.72f+.085f*i),.22f,16);
            vent.Make("Shielded air vent",root,metal);

            var pipe=new Surface();
            float grade=Grade(root,-4.9f,3f);
            var inlet=new Vector3(-4.9f,grade-.15f,4.2f);
            var bend=inlet+Vector3.up*.84f;
            pipe.Pipe(inlet,bend,.092f,12);
            pipe.Pipe(bend,bend+new Vector3(0,.14f,-.16f),.092f,12);
            var run=bend+new Vector3(0,.14f,-.16f);
            var elbow=run+Vector3.back*2.15f;
            pipe.Pipe(run,elbow,.092f,12);
            pipe.Pipe(elbow,elbow+Vector3.right*.81f,.092f,12);
            pipe.Make("Water supply line",root,R.Lit(new Color(.25f,.39f,.43f),.39f,.44f));
            var collars=new Surface();
            foreach(float z in new[]{-.35f,-1.65f})
            {
                var at=run+Vector3.forward*z;
                collars.Pipe(at-Vector3.forward*.03f,at+Vector3.forward*.03f,.12f,12);
                Box(root,"Pipe saddle",at-Vector3.up*.43f,new Vector3(.085f,.81f,.09f),metal);
            }
            collars.Make("Water line couplings",root,metal);

            var post=new GameObject("Plantation power socket").transform;
            post.SetParent(root,false);
            post.localPosition=new Vector3(2.36f,Grade(root,2.36f,9.17f),9.17f);
            Box(post,"Socket footing",new Vector3(0,.09f,0),new Vector3(.46f,.20f,.44f),metal,true);
            Box(post,"Post",new Vector3(0,.47f,0),new Vector3(.14f,.78f,.16f),seal,true);
            Box(post,"Power junction",new Vector3(0,.94f,0),new Vector3(.52f,.53f,.29f),enamel,true);
            Box(post,"Rain lip",new Vector3(0,1.22f,.036f),new Vector3(.58f,.057f,.38f),metal);
            var connector=new Surface();
            connector.Pipe(new Vector3(0,.95f,.14f),new Vector3(0,.95f,.21f),.135f,12);
            connector.Make("Cable receptacle",post,R.Orange);
            var socketFace=new Surface();
            socketFace.Pipe(new Vector3(0,.95f,.205f),new Vector3(0,.95f,.219f),.090f,12);
            socketFace.Make("Socket contacts",post,seal);
            Box(post,"SocketLamp",new Vector3(0,1.135f,.15f),new Vector3(.16f,.036f,.034f),
                R.Emissive(Color.black,new Color(2.1f,.25f,.08f)));
            MarsWorld.FarmSocket=Interactable.Add(post.gameObject,"Plug the cable into","the PLANTATION POWER SOCKET",null);
            MarsWorld.FarmSocket.Range=3.5f;
            MarsWorld.FarmSocketPoint=post.TransformPoint(new Vector3(0,.95f,.24f));
        }

        static void Tracks(Transform root,Material dust)
        {
            var trail=new Surface();
            for(int i=0;i<29;i++)
            {
                float t=i/28f;
                float x=-2.22f-2.8f*t*t, z=8.8f+7.1f*t;
                Vector2 forward=new Vector2(-5.6f*t,7.1f).normalized;
                Vector2 right=new Vector2(forward.y,-forward.x);
                foreach(int side in new[]{-1,1})
                {
                    Vector2 at=new Vector2(x,z)+right*(side*.70f);
                    Vector3 V(float across,float ahead)
                    {
                        var p=at+right*across+forward*ahead;
                        return new Vector3(p.x,Grade(root,p.x,p.y)+.022f,p.y);
                    }
                    // Paired chevrons follow the ground, including the slight turn into the work area.
                    trail.Face(V(-.16f,.031f),V(-.16f,.09f),V(0,.025f),V(0,-.04f));
                    trail.Face(V(0,-.04f),V(0,.025f),V(.16f,.09f),V(.16f,.031f));
                }
            }
            trail.Make("Rover tread impressions",root,dust);
        }

        sealed class Surface
        {
            public readonly List<Vector3> vertices=new();
            readonly List<Vector2> uv=new();
            readonly List<int> triangles=new();

            public int Point(Vector3 p,Vector2 tex)
            {
                vertices.Add(p); uv.Add(tex);
                return vertices.Count-1;
            }

            public void Tri(int a,int b,int c)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }

            public void Quad(int a,int b,int c,int d)
            {
                Tri(a,b,c); Tri(a,c,d);
            }

            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int first=Point(a,new Vector2(a.x,a.z));
                Point(b,new Vector2(b.x,b.z)); Point(c,new Vector2(c.x,c.z)); Point(d,new Vector2(d.x,d.z));
                Quad(first,first+1,first+2,first+3);
            }

            public void Pipe(Vector3 a,Vector3 b,float radius,int sides)
            {
                var rot=Quaternion.FromToRotation(Vector3.up,b-a);
                int start=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    float angle=i*2*Mathf.PI/sides;
                    var radial=rot*new Vector3(Mathf.Sin(angle)*radius,0,Mathf.Cos(angle)*radius);
                    Point(a+radial,new Vector2(i/(float)sides,0));
                    Point(b+radial,new Vector2(i/(float)sides,1));
                }
                int lo=Point(a,Vector2.zero), hi=Point(b,Vector2.one);
                for(int i=0;i<sides;i++)
                {
                    int j=start+2*i, k=start+2*((i+1)%sides);
                    Quad(j,k,k+1,j+1);
                    Tri(lo,k,j); Tri(hi,j+1,k+1);
                }
            }

            public GameObject Make(string name,Transform root,Material mat)
            {
                var mesh=new Mesh {name=name};
                mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return ProcMesh.MeshObj(name,mesh,mat,root);
            }
        }
    }
}
