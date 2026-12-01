using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>A mobile ice-well demonstrator. The caller owns interaction and mission progress.</summary>
    public sealed class IceDrill : MonoBehaviour
    {
        public Interactable ControlPanel { get; private set; }

        Transform carriage, spindle, water;
        Renderer beacon;
        bool drilling;
        const float ParkHeight = 1.51f, FeedTravel = .60f, BoreZ = .65f;
        static Material enamel, alloy, graphite, rubber, amber, display, ink, red, green, liquid, glass;

        /// <summary>Place the cart at a world-space ground position and heading, in metres.</summary>
        public static GameObject Build(Transform parent, Vector3 position, float yaw)
        {
            PrepareMaterials();
            var root = new GameObject("Ice drill cart");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var rig = root.AddComponent<IceDrill>();
            rig.MakeChassis();
            rig.MakeThermalLoop();
            rig.MakeMast();
            rig.MakeControls();
            rig.SetProgress(0);
            rig.StopDrilling();
            return root;
        }

        public void StartDrilling()
        {
            drilling = true;
            beacon.sharedMaterial = green;
        }

        public void StopDrilling()
        {
            drilling = false;
            beacon.sharedMaterial = red;
        }

        /// <summary>Feeds the carriage down the guides and fills the hose's inspection section.</summary>
        public void SetProgress(float progress)
        {
            float t = Mathf.Clamp01(progress);
            carriage.localPosition = new Vector3(0, ParkHeight - FeedTravel * t, BoreZ);
            water.localScale = new Vector3(1, t, 1);
        }

        void Update()
        {
            if (drilling) spindle.Rotate(Vector3.up, 270f * Time.deltaTime, Space.Self);
        }

        static void PrepareMaterials()
        {
            if (enamel) return;
            enamel = R.Lit(new Color(.88f,.89f,.88f), .43f, .16f);
            alloy = R.Lit(new Color(.62f,.65f,.67f), .59f, .7f);
            graphite = R.Lit(new Color(.22f,.25f,.26f), .38f, .52f);
            rubber = R.Lit(new Color(.087f,.099f,.10f), .24f);
            amber = R.Lit(new Color(.97f,.65f,.12f), .38f);
            display = R.Lit(new Color(.04f,.13f,.15f), .53f);
            ink = R.Emissive(new Color(.40f,.83f,.80f), new Color(.15f,.66f,.64f));
            red = R.Emissive(new Color(.76f,.07f,.035f), new Color(1.25f,.035f,.012f));
            green = R.Emissive(new Color(.10f,.88f,.34f), new Color(.04f,1.3f,.24f));
            liquid = R.Lit(new Color(.10f,.54f,.87f), .74f);
            glass = R.Lit(new Color(.77f,.90f,.92f,.21f), .8f);
            glass.SetFloat("_Surface", 1);
            glass.SetFloat("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        void MakeChassis()
        {
            var frame = new Parts();
            frame.Case(R.HullDark, new(0,.35f,-.19f), new(.72f,.21f,1.33f), .06f);
            frame.Case(enamel, new(0,.49f,-.19f), new(.86f,.15f,1.36f), .061f);
            frame.Case(R.Panel, new(0,.575f,-.18f), new(.81f,.04f,1.28f), .019f);
            frame.Case(graphite, new(0,.36f,-.855f), new(.92f,.09f,.095f), .025f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .31f;
                frame.Case(enamel, new(x,.45f,.63f), new(.19f,.14f,.56f), .042f);
                frame.Case(R.Orange, new(x,.45f,.857f), new(.195f,.085f,.075f), .018f);
                frame.Bar(graphite, new(side*.37f,.35f,-.7f), new(side*.37f,.35f,.69f), .092f,.09f);
                // A levelling shoe on each fork takes the drill load off the wheels.
                frame.Tube(alloy, new(x,.065f,.79f), new(x,.48f,.79f), .026f, 10);
                frame.Tube(graphite, new(x,.01f,.79f), new(x,.075f,.79f), .083f, 10);
                frame.Tube(R.Orange, new(x,.28f,.79f), new(x,.42f,.79f), .044f, 10);
                foreach (float z in new[]{-.585f,.505f})
                {
                    var hub = new Vector3(side * .46f,.234f,z);
                    var axis = Vector3.right * side;
                    Vector3 Ax(float d) => hub + axis * d;
                    frame.Tube(rubber, Ax(-.077f), Ax(.077f), .211f, 24);
                    frame.Cone(graphite, Ax(.077f), Ax(.091f), .172f, .15f, 20, capBase: false);
                    frame.Cone(enamel, Ax(.091f), Ax(.102f), .133f, .115f, 16, capBase: false);
                    frame.Tube(R.Orange, Ax(.101f), Ax(.119f), .062f, 12, capBase: false);
                    frame.Tube(alloy, Ax(.119f), Ax(.129f), .031f, 6, capBase: false);
                    for (int k=0; k<14; k++)
                    {
                        float a = k*360f/14;
                        Vector3 Radius(float angle, float r) =>
                            Quaternion.AngleAxis(angle, Vector3.right) * Vector3.up * r;
                        var ridge = hub + Radius(a, .225f);
                        frame.Bar(graphite, ridge, Ax(.076f) + Radius(a+8,.219f), .022f,.021f);
                        frame.Bar(graphite, ridge, Ax(-.076f) + Radius(a+8,.219f), .022f,.021f);
                        if (k%2==0)
                        {
                            var bolt=Radius(a,.097f);
                            frame.Tube(graphite, Ax(.101f)+bolt, Ax(.111f)+bolt, .012f, 6, capBase: false);
                        }
                    }
                }
            }
            frame.Make("Chassis, wheels and levelling jacks", transform);
            var body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0,.34f,-.15f);
            body.size = new Vector3(1.03f,.57f,1.47f);
        }

        void MakeThermalLoop()
        {
            var unit = new Parts();
            unit.Case(graphite, new(0,.63f,-.45f), new(.72f,.07f,.64f), .028f);
            unit.Case(enamel, new(0,.84f,-.46f), new(.73f,.40f,.64f), .06f);
            unit.Case(R.Orange, new(0,1.025f,-.46f), new(.72f,.055f,.62f), .024f);
            unit.Case(alloy, new(0,1.06f,-.46f), new(.68f,.04f,.58f), .018f);
            // Recessed heat-exchanger louvres and insulated coolant header.
            unit.Box(graphite, new(0,1.082f,-.47f), new(.46f,.012f,.38f));
            for (int i=0;i<9;i++)
                unit.Box(alloy, new(0,1.095f,-.638f+i*.042f), new(.435f,.027f,.015f), Quaternion.Euler(18,0,0));
            for (int side=-1;side<=1;side+=2)
            {
                float x=side*.369f;
                unit.Box(graphite, new(x,.86f,-.46f), new(.009f,.20f,.43f));
                for (int i=0;i<6;i++)
                    unit.Box(alloy,new(x+side*.008f,.784f+i*.03f,-.46f), new(.018f,.013f,.4f));
                foreach (float z in new[]{-.70f,-.22f})
                    unit.Tube(alloy,new(x,.957f,z),new(x+side*.009f,.957f,z),.012f,6);
            }
            // A finned pump motor and a scroll housing, mounted transversely ahead of the heater.
            var pump = new Vector3(-.04f,.74f,.105f);
            Vector3 PumpX(float x) => pump + Vector3.right*x;
            unit.Box(graphite, new(-.03f,.616f,.105f), new(.45f,.05f,.24f));
            unit.Tube(graphite, PumpX(-.21f), PumpX(.095f), .094f, 16);
            for (int i=0;i<6;i++)
                unit.Tube(alloy, PumpX(-.17f+.041f*i), PumpX(-.159f+.041f*i), .106f, 14);
            unit.Cone(enamel,PumpX(.094f),PumpX(.206f),.135f,.113f,18);
            unit.Tube(R.Orange,PumpX(.202f),PumpX(.23f),.09f,16);
            unit.Tube(alloy,PumpX(.23f),PumpX(.265f),.049f,8);

            Vector3 bottom = new(.443f,.665f,-.005f), top = new(.443f,.964f,-.34f);
            Vector3 axis=(top-bottom).normalized;
            unit.Hose(rubber,.031f,PumpX(.25f),new(.40f,.74f,.12f),new(.445f,.655f,.077f),bottom);
            unit.Hose(rubber,.031f,top,new(.444f,1.01f,-.404f),new(.413f,.997f,-.54f),new(.355f,.961f,-.54f));
            unit.Tube(alloy,bottom-axis*.021f,bottom+axis*.026f,.045f,8);
            unit.Tube(alloy,top-axis*.026f,top+axis*.021f,.045f,8);
            unit.Hose(rubber,.019f,new(-.31f,.84f,-.17f),new(-.39f,.78f,-.08f),
                new(-.35f,.63f,.14f),new(-.23f,.62f,.36f),new(-.19f,.82f,.52f));
            unit.Make("Heater, heat exchanger and circulation pump",transform);

            var sight = new Parts();
            sight.Tube(glass,bottom,top,.031f,16);
            sight.Make("Clear inspection hose",transform);
            var flow = new Parts();
            flow.Tube(liquid,Vector3.zero,Vector3.up*Vector3.Distance(bottom,top),.024f,16);
            water = flow.Make("Water column",transform);
            water.localPosition=bottom;
            water.localRotation=Quaternion.FromToRotation(Vector3.up,axis);
        }

        void MakeMast()
        {
            var mast = new Parts();
            for (int s=-1;s<=1;s+=2)
            {
                float x=s*.185f;
                mast.Bar(graphite,new(x,.53f,.45f),new(x,1.94f,.45f),.069f,.084f);
                mast.Tube(alloy,new(x,.52f,.526f),new(x,1.92f,.526f),.02f,12);
                mast.Bar(enamel,new(s*.31f,.53f,.22f),new(x,1.09f,.45f),.056f,.068f);
                mast.Case(enamel,new(x,.58f,.47f),new(.13f,.09f,.22f),.02f);
            }
            // An open lattice keeps the bore and moving tool visible through the mast.
            for (int i=0;i<5;i++)
            {
                float y=.65f+i*.226f;
                float x=i%2==0 ? -.16f : .16f;
                mast.Bar(alloy,new(x,y,.445f),new(-x,y+.226f,.445f),.031f,.033f);
            }
            mast.Case(enamel,new(0,1.92f,.49f),new(.49f,.135f,.235f),.035f);
            mast.Box(amber,new(0,1.92f,.61f),new(.32f,.064f,.008f));
            for(int i=0;i<7;i++)
                mast.Box(graphite,new(-.134f+i*.044f,1.92f,.616f),new(.020f,.062f,.005f),Quaternion.Euler(0,0,-21));
            mast.Tube(graphite,new(-.135f,1.975f,.48f),new(-.135f,2.018f,.48f),.045f,14);
            mast.Make("Feed mast, slide rails and safety markings",transform);
            var obstruction = gameObject.AddComponent<BoxCollider>();
            obstruction.center=new Vector3(0,1.21f,.47f);
            obstruction.size=new Vector3(.43f,1.45f,.13f);

            var sled=new Parts();
            sled.Case(enamel,new(0,.04f,-.09f),new(.45f,.24f,.235f),.04f);
            sled.Case(R.Orange,new(0,.065f,.01f),new(.30f,.245f,.22f),.043f);
            sled.Tube(graphite,new(0,-.16f,0),new(0,.10f,0),.097f,20);
            for(int i=0;i<4;i++)
                sled.Tube(alloy,new(0,-.135f+.025f*i,0),new(0,-.126f+.025f*i,0),.105f,16);
            sled.Cone(alloy,new(0,-.221f,0),new(0,-.162f,0),.042f,.082f,16);
            carriage=sled.Make("Feed carriage",transform);

            var cutter=new Parts();
            cutter.Tube(alloy,new(0,-.97f,0),new(0,-.21f,0),.032f,16);
            cutter.Tube(graphite,new(0,-.32f,0),new(0,-.23f,0),.047f,10);
            cutter.Flights(alloy,-.95f,-.34f,.032f,.092f,4.25f);
            cutter.Cone(graphite,new(0,-1.025f,0),new(0,-.946f,0),.005f,.043f,10);
            spindle=cutter.Make("Auger spindle",carriage);

            var lens=new Parts();
            lens.Cone(red,Vector3.zero,Vector3.up*.066f,.035f,.029f,16);
            var light=lens.Make("Status beacon",transform);
            light.localPosition=new Vector3(-.135f,2.018f,.48f);
            beacon=light.GetComponent<Renderer>();
        }

        void MakeControls()
        {
            var mount=new Parts();
            mount.Bar(graphite,new(.29f,.60f,-.69f),new(.34f,1.05f,-.79f),.055f,.055f);
            mount.Bar(alloy,new(.34f,1.05f,-.79f),new(.16f,1.09f,-.80f),.043f,.043f);
            mount.Make("Operator console bracket",transform);
            // Face the operator at the rear. Local +Y is the normal of the panel.
            var panel=new Parts();
            panel.Case(graphite,Vector3.zero,new(.40f,.064f,.235f),.025f);
            panel.Case(enamel,new(0,.031f,0),new(.385f,.027f,.22f),.012f);
            panel.Box(display,new(-.051f,.049f,.008f),new(.234f,.011f,.166f));
            panel.Box(ink,new(-.086f,.056f,.065f),new(.128f,.003f,.006f));
            for(int i=0;i<11;i++)
            {
                float h=.016f+.043f*Mathf.Abs(Mathf.Sin(.52f*i));
                panel.Box(ink,new(-.146f+.018f*i,.056f,-.042f+h*.5f),new(.010f,.003f,h));
            }
            panel.Tube(graphite,new(.128f,.046f,.044f),new(.128f,.063f,.044f),.032f,14);
            panel.Tube(R.Orange,new(.128f,.063f,.044f),new(.128f,.081f,.044f),.025f,14);
            for(int i=0;i<3;i++) panel.Box(graphite,new(.128f,.053f,-.012f-i*.023f),new(.060f,.012f,.013f));
            var face=panel.Make("Control panel",transform);
            face.localPosition=new Vector3(.15f,1.112f,-.79f);
            face.localRotation=Quaternion.Euler(-32,0,0);
            var hit=face.gameObject.AddComponent<BoxCollider>();
            hit.center=new Vector3(0,.025f,0);
            hit.size=new Vector3(.42f,.13f,.25f);
            ControlPanel=Interactable.Add(face.gameObject,"HOLD E: drill the ice with","the ICE DRILL",null,1.5f,false);
        }
        // Batch each assembly by material. Only the carriage, spindle, beacon and fluid change at runtime.
        sealed class Parts
        {
            readonly List<Vector3> positions = new(), normals = new();
            readonly List<Vector2> uv = new();
            readonly List<Material> materials = new();
            readonly List<List<int>> indices = new();

            List<int> Slot(Material m)
            {
                int index=materials.IndexOf(m);
                if(index>=0) return indices[index];
                materials.Add(m);
                var slot=new List<int>();
                indices.Add(slot);
                return slot;
            }

            void Vertex(Vector3 p, Vector3 normal, Vector2 tex)
            {
                positions.Add(p);
                normals.Add(normal);
                uv.Add(tex);
            }

            void Tri(Material m, Vector3 a, Vector3 b, Vector3 c)
            {
                int n=positions.Count;
                var cross=Vector3.Cross(b-a,c-a);
                // Unity's normalized property rounds small nonzero vectors to zero on the pilot tip.
                var normal=cross/cross.magnitude;
                Vertex(a,normal,Vector2.zero);
                Vertex(b,normal,Vector2.right);
                Vertex(c,normal,Vector2.up);
                var t=Slot(m);
                t.Add(n); t.Add(n+1); t.Add(n+2);
            }

            void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var normal=Vector3.Cross(b-a,d-a).normalized;
                Quad(m,a,b,c,d,normal,normal,normal,normal);
            }

            void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,
                Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd)
            {
                int n=positions.Count;
                var span=new Vector2((b-a).magnitude,(d-a).magnitude);
                Vertex(a,na,Vector2.zero); Vertex(b,nb,new Vector2(span.x,0));
                Vertex(c,nc,span); Vertex(d,nd,new Vector2(0,span.y));
                var t=Slot(m);
                t.Add(n); t.Add(n+1); t.Add(n+2);
                t.Add(n); t.Add(n+2); t.Add(n+3);
            }

            public void Box(Material m,Vector3 p,Vector3 size,Quaternion? rotation=null)
            {
                var q=rotation??Quaternion.identity;
                var x=q*Vector3.right*size.x*.5f;
                var y=q*Vector3.up*size.y*.5f;
                var z=q*Vector3.forward*size.z*.5f;
                void Face(Vector3 offset,Vector3 u,Vector3 v) =>
                    Quad(m,p+offset-u-v,p+offset+u-v,p+offset+u+v,p+offset-u+v);
                Face(x,y,z); Face(-x,z,y); Face(y,z,x); Face(-y,x,z); Face(z,x,y); Face(-z,y,x);
            }

            public void Bar(Material m,Vector3 a,Vector3 b,float width,float depth) =>
                Box(m,(a+b)*.5f,new Vector3(width,(b-a).magnitude,depth),Quaternion.FromToRotation(Vector3.up,b-a));

            // Octagonal sheet-metal enclosure with bevels around the lid and the base.
            public void Case(Material m,Vector3 centre,Vector3 size,float bevel)
            {
                float height=size.y*.5f, lip=Mathf.Min(bevel*.42f,height*.48f);
                Vector3[] Ring(float inset,float y)
                {
                    float x=size.x*.5f-inset, z=size.z*.5f-inset;
                    float k=Mathf.Min(bevel,Mathf.Min(x,z)*.74f);
                    return new Vector3[] {
                        new(-x+k,y,-z),new(-x,y,-z+k),new(-x,y,z-k),new(-x+k,y,z),
                        new(x-k,y,z),new(x,y,z-k),new(x,y,-z+k),new(x-k,y,-z)
                    };
                }
                var rings=new[]{Ring(lip,-height),Ring(0,-height+lip),Ring(0,height-lip),Ring(lip,height)};
                for(int j=0;j<8;j++)
                {
                    int k=(j+1)%8;
                    for(int i=0;i<3;i++)
                        Quad(m,centre+rings[i][j],centre+rings[i][k],centre+rings[i+1][k],centre+rings[i+1][j]);
                    Tri(m,centre-Vector3.up*height,centre+rings[0][k],centre+rings[0][j]);
                    Tri(m,centre+Vector3.up*height,centre+rings[3][j],centre+rings[3][k]);
                }
            }

            public void Tube(Material m,Vector3 a,Vector3 b,float radius,int sides,bool capBase=true) =>
                Cone(m,a,b,radius,radius,sides,capBase);

            static Vector3 Radial(float angle) => new(Mathf.Sin(angle),0,Mathf.Cos(angle));

            public void Cone(Material m,Vector3 a,Vector3 b,float lower,float upper,int sides,bool capBase=true)
            {
                var up=(b-a).normalized;
                var rot=Quaternion.FromToRotation(Vector3.up,up);
                float slope=(lower-upper)/(b-a).magnitude;
                for(int i=0;i<sides;i++)
                {
                    var r=rot*Radial(i*2*Mathf.PI/sides);
                    var s=rot*Radial(((i+1)%sides)*2*Mathf.PI/sides);
                    var p=a+r*lower; var q=a+s*lower;
                    var t=b+r*upper; var u=b+s*upper;
                    var n=(r+up*slope).normalized; var nn=(s+up*slope).normalized;
                    Quad(m,p,q,u,t,n,nn,nn,n);
                    // A fan anchored at the rim closes the polygon with sides - 2 triangles.
                    if (i > 0 && i < sides-1)
                    {
                        if (capBase) Tri(m,a+rot*Vector3.forward*lower,q,p);
                        Tri(m,b+rot*Vector3.forward*upper,t,u);
                    }
                }
            }

            public void Hose(Material m,float radius,params Vector3[] knots)
            {
                const int subdivisions=4, sides=8;
                int count=(knots.Length-1)*subdivisions+1;
                var points=new Vector3[count];
                for(int i=0;i<count-1;i++)
                {
                    int k=i/subdivisions;
                    float t=(i%subdivisions)/(float)subdivisions;
                    var a=knots[Mathf.Max(k-1,0)]; var b=knots[k];
                    var c=knots[k+1]; var d=knots[Mathf.Min(k+2,knots.Length-1)];
                    points[i]=.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
                }
                points[count-1]=knots[knots.Length-1];
                var previous=new Vector3[sides];
                Vector3 lateral=Vector3.up;
                for(int i=0;i<count;i++)
                {
                    var tangent=(points[Mathf.Min(i+1,count-1)]-points[Mathf.Max(i-1,0)]).normalized;
                    lateral=Vector3.ProjectOnPlane(lateral,tangent).normalized;
                    var ring=new Vector3[sides];
                    for(int j=0;j<sides;j++) ring[j]=Quaternion.AngleAxis(360f*j/sides,tangent)*lateral;
                    if(i>0)
                        for(int j=0;j<sides;j++)
                        {
                            int k=(j+1)%sides;
                            Quad(m,points[i-1]+radius*previous[j],points[i-1]+radius*previous[k],
                                points[i]+radius*ring[k],points[i]+radius*ring[j],previous[j],previous[k],ring[k],ring[j]);
                        }
                    previous=ring;
                }
            }

            public void Flights(Material m,float bottom,float top,float bore,float outer,float turns)
            {
                int steps=Mathf.CeilToInt(turns*18);
                Vector3 Edge(int i,float r,float dy)
                {
                    float t=i/(float)steps;
                    return Radial(t*turns*2*Mathf.PI)*r+Vector3.up*(Mathf.Lerp(bottom,top,t)+dy);
                }
                for(int i=0;i<steps;i++)
                {
                    int j=i+1;
                    var a=Edge(i,bore,0); var b=Edge(i,outer,.008f);
                    var c=Edge(j,outer,.008f); var d=Edge(j,bore,0);
                    var thickness=Vector3.up*.009f;
                    Quad(m,a,b,c,d); Quad(m,d-thickness,c-thickness,b-thickness,a-thickness);
                    Quad(m,b-thickness,c-thickness,c,b);
                    if(i==0) Quad(m,a-thickness,b-thickness,b,a);
                    if(j==steps) Quad(m,c-thickness,d-thickness,d,c);
                }
            }

            public Transform Make(string name,Transform parent)
            {
                var mesh=new Mesh { name=name, subMeshCount=materials.Count };
                mesh.SetVertices(positions);
                mesh.SetNormals(normals);
                mesh.SetUVs(0,uv);
                for(int i=0;i<indices.Count;i++) mesh.SetTriangles(indices[i],i);
                mesh.RecalculateTangents();
                var obj=ProcMesh.MeshObj(name,mesh,materials[0],parent);
                obj.GetComponent<Renderer>().sharedMaterials=materials.ToArray();
                return obj.transform;
            }
        }
    }
}
