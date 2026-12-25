using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Selene.CityLab
{
    public sealed class CityLab : MonoBehaviour
    {
        public const int Seed = 1997;
        public const float Spacing = 56f, RoadWidth = 12f;
        public static CityLab Instance { get; private set; }
        public readonly List<DriveableCar> Cars = new List<DriveableCar>();
        public PlayerController Player { get; private set; }
        public Light Sun { get; private set; }
        public float Hour = 16.3f;
        public bool TimeRuns = true;
        GameObject world;
        Material asphalt, concrete, grass, curb, white, yellow, dark, glass, steel, leaf, trunk, lamp, water;
        Material[] facades, paint, outfits;
        System.Random random = new System.Random(Seed);
        Mesh cubeMesh, sphereMesh, cylinderMesh;
        public Material Dark => dark;
        public Material Glass => glass;
        public Material Steel => steel;
        public Material White => white;
        public Material Lamp => lamp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureCity()
        {
            if (FindFirstObjectByType<CityLab>() != null) return;
            new GameObject("SELENE CITY LAB").AddComponent<CityLab>();
        }
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 115;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 4;
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 4;
            BuildMaterials();
            SetupLighting();
            world = new GameObject("District - generated");
            BuildDistrict();
            SpawnCars();
            SpawnPedestrians();
            SpawnPlayer();
            Debug.Log("SELENE City Lab: city generated, FPS controller, " + Cars.Count + " cars.");
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.T)) Hour = Hour < 18 ? 23.2f : 8.3f;
            if (Input.GetKeyDown(KeyCode.Y)) TimeRuns = !TimeRuns;
            if (TimeRuns) Hour = Mathf.Repeat(Hour + Time.deltaTime / 90f, 24);
            ApplySun();
        }
        void SetupLighting()
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .0032f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Shader sky = Shader.Find("Skybox/Procedural");
            if (sky != null)
            {
                Material m = new Material(sky);
                m.SetFloat("_SunSize", .026f);
                m.SetFloat("_AtmosphereThickness", 1.15f);
                m.SetColor("_SkyTint", new Color(.53f,.65f,.75f));
                m.SetColor("_GroundColor", new Color(.37f,.37f,.35f));
                RenderSettings.skybox = m;
            }
            Sun = new GameObject("Sun - 24 hour solar cycle").AddComponent<Light>();
            Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowStrength = .94f;
            RenderSettings.sun = Sun;
            ApplySun();
        }
        void ApplySun()
        {
            float angle = (Hour - 6) * 15;
            float day = Mathf.Clamp01(Mathf.Sin(angle * Mathf.Deg2Rad) * 2.4f);
            float horizon = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)) * 3);
            Sun.transform.rotation = Quaternion.Euler(angle, 205, 0);
            Sun.intensity = day * 1.18f;
            Sun.color = Color.Lerp(new Color(1,.97f,.9f), new Color(1,.62f,.35f), horizon);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.025f,.045f,.095f), new Color(.59f,.69f,.82f), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.018f,.025f,.05f), new Color(.38f,.43f,.48f),day);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.01f,.018f,.025f), new Color(.24f,.22f,.19f),day);
            RenderSettings.fogColor = Color.Lerp(new Color(.025f,.041f,.075f), new Color(.63f,.73f,.84f),day);
            if (RenderSettings.skybox != null) RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(.12f,1.05f,day));
        }
        public Material Mat(string name, Color c, float metal=0, float smooth=.25f)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            var m = new Material(shader) {name=name, color=c};
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metal);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",smooth);
            m.enableInstancing = true;
            return m;
        }
        Material Textured(string name, Color color, int kind)
        {
            var m = Mat(name, Color.white, 0, kind==2?.4f:.18f);
            const int size=128;
            var t=new Texture2D(size,size,TextureFormat.RGBA32,true);
            t.name=name+" procedural PBR albedo"; t.wrapMode=TextureWrapMode.Repeat; t.filterMode=FilterMode.Trilinear; t.anisoLevel=8;
            var pixels=new Color[size*size];
            var r=new System.Random(Seed+kind*113+name.Length);
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float n=(float)r.NextDouble(); Color p=color*(.78f+n*.36f); p.a=1;
                if(kind==1 && (x%32<2 || y%32<2)) p=color*.55f;
                if(kind==2)
                {
                    bool window=x>30 && x<99 && y>24 && y<105;
                    bool frame=window&&(x<34||x>94||y<28||y>101||Mathf.Abs(x-64)<2);
                    if(window) p=frame?new Color(.23f,.25f,.27f):Color.Lerp(new Color(.055f,.1f,.15f),new Color(.35f,.48f,.57f),y/128f);
                    if(y<5 || x<3) p=color*.72f;
                }
                if(kind==3) p=color*(.55f+n*.65f);
                p.a=1;pixels[y*size+x]=p;
            }
            t.SetPixels(pixels);t.Apply(true,true);m.mainTexture=t;
            return m;
        }
        void BuildMaterials()
        {
            asphalt=Textured("Wet charcoal aggregate",new Color(.24f,.26f,.27f),0);
            concrete=Textured("Concrete paving slabs",new Color(.61f,.61f,.57f),1);
            grass=Textured("Lawn",new Color(.24f,.39f,.17f),3);
            curb=Mat("Granite curb",new Color(.64f,.65f,.63f));
            white=Mat("Road markings",new Color(.86f,.86f,.76f));
            yellow=Mat("Amber paint",new Color(.98f,.7f,.17f));
            dark=Mat("Rubber and trim",new Color(.065f,.074f,.082f),0,.12f);
            glass=Mat("Smoked architectural glass",new Color(.13f,.24f,.31f),.35f,.85f);
            steel=Mat("Brushed aluminium", new Color(.56f,.59f,.62f),.82f,.66f);
            leaf=Mat("Leaves",new Color(.20f,.39f,.18f));
            trunk=Mat("Tree bark",new Color(.25f,.18f,.12f));
            lamp=Mat("Headlamp and street luminaire",new Color(.95f,.93f,.77f),.15f,.7f);
            lamp.EnableKeyword("_EMISSION");lamp.SetColor("_EmissionColor",new Color(.85f,.72f,.42f));
            water=Mat("Fountain water",new Color(.13f,.35f,.44f),.16f,.84f);
            facades=new[]{
                Textured("Cream limestone facade",new Color(.69f,.64f,.55f),2),
                Textured("Dark contemporary tower",new Color(.39f,.45f,.48f),2),
                Textured("Terracotta apartment facade",new Color(.54f,.34f,.26f),2),
                Textured("Pale concrete building",new Color(.66f,.66f,.63f),2),
                Textured("Blue glass office",new Color(.32f,.42f,.51f),2)};
            paint=new[]{Mat("Pearl silver",new Color(.67f,.69f,.72f),.55f,.81f),Mat("Deep crimson",new Color(.48f,.035f,.055f),.48f,.8f),
                Mat("Navy metallic",new Color(.045f,.1f,.24f),.5f,.8f),Mat("Graphite",new Color(.13f,.15f,.16f),.52f,.8f),
                Mat("Taxi amber",new Color(.91f,.58f,.07f),.32f,.75f),Mat("Arctic white",new Color(.85f,.86f,.84f),.45f,.78f)};
            outfits=new[]{Mat("Olive jacket",new Color(.30f,.39f,.25f)),Mat("Rust jacket",new Color(.51f,.22f,.12f)),
                Mat("Blue denim",new Color(.20f,.30f,.42f)),Mat("Charcoal coat",new Color(.14f,.15f,.18f)),Mat("Sand sweater",new Color(.70f,.60f,.45f))};
            cubeMesh=PrimitiveMesh(PrimitiveType.Cube);
            sphereMesh=PrimitiveMesh(PrimitiveType.Sphere);
            cylinderMesh=PrimitiveMesh(PrimitiveType.Cylinder);
        }
        Mesh PrimitiveMesh(PrimitiveType type)
        {
            var temp=GameObject.CreatePrimitive(type); Mesh m=temp.GetComponent<MeshFilter>().sharedMesh; Destroy(temp);return m;
        }
        public GameObject Shape(string name,PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,Material material,bool collide=false)
        {
            GameObject g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=scale;
            var f=g.AddComponent<MeshFilter>();
            f.sharedMesh=type==PrimitiveType.Sphere?sphereMesh:type==PrimitiveType.Cylinder?cylinderMesh:cubeMesh;
            var ren=g.AddComponent<MeshRenderer>();ren.sharedMaterial=material;
            if(collide) g.AddComponent<BoxCollider>();
            return g;
        }
        public GameObject Box(string name,Transform p,Vector3 pos,Vector3 scale,Material m,bool collide=false)=>Shape(name,PrimitiveType.Cube,p,pos,scale,m,collide);
        GameObject Surface(string name,Vector3 pos,float w,float h,float tile,Material mat)
        {
            var mesh=new Mesh{name=name+" scaled UV"};
            mesh.vertices=new[]{new Vector3(-w/2,0,-h/2),new Vector3(-w/2,0,h/2),new Vector3(w/2,0,h/2),new Vector3(w/2,0,-h/2)};
            mesh.triangles=new[]{0,1,2,0,2,3};
            mesh.uv=new[]{Vector2.zero,new Vector2(0,h/tile),new Vector2(w/tile,h/tile),new Vector2(w/tile,0)};
            mesh.RecalculateNormals();
            var g=new GameObject(name);g.transform.SetParent(world.transform,false);g.transform.position=pos;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return g;
        }
        void BuildDistrict()
        {
            Box("Solid ground",world.transform,new Vector3(0,-.55f,0),new Vector3(270,1,270),asphalt,true);
            Surface("Asphalt surface",new Vector3(0,-.035f,0),250,250,6,asphalt);
            int half=2;
            for(int i=-half;i<=half;i++)
            {
                float a=i*Spacing;
                for(int s=-2;s<2;s++)
                {
                    float mid=(s+.5f)*Spacing;
                    for(int j=0;j<7;j++)
                    {
                        float pos=s*Spacing+8+j*6.6f;if(pos>s*Spacing+48)continue;
                        Box("Lane marking",world.transform,new Vector3(a,.005f,pos),new Vector3(.13f,.012f,2.1f),white);
                        Box("Lane marking",world.transform,new Vector3(pos,.005f,a),new Vector3(2.1f,.012f,.13f),white);
                    }
                    // Raised pedestrian crossing at each junction approach.
                    for(int j=0;j<7;j++)
                    {
                        float k=-4.5f+j*1.5f;
                        Box("Crosswalk",world.transform,new Vector3(a+k,.009f,mid-20.5f),new Vector3(.7f,.012f,2.2f),white);
                        Box("Crosswalk",world.transform,new Vector3(mid-20.5f,.009f,a+k),new Vector3(2.2f,.012f,.7f),white);
                    }
                }
            }
            for(int x=-2;x<2;x++) for(int z=-2;z<2;z++)
            {
                float cx=(x+.5f)*Spacing, cz=(z+.5f)*Spacing;
                var block=new GameObject("Block "+x+","+z);block.transform.SetParent(world.transform,false);block.transform.position=new Vector3(cx,0,cz);
                Box("Raised sidewalk and foundation",block.transform,new Vector3(0,.075f,0),new Vector3(44,.24f,44),concrete,true);
                Surface("Tiled sidewalk",new Vector3(cx,.198f,cz),43.9f,43.9f,3.8f,concrete);
                for(int side=-1;side<=1;side+=2)
                {
                    Box("Curb",block.transform,new Vector3(21.9f*side,.17f,0),new Vector3(.2f,.25f,44),curb);
                    Box("Curb",block.transform,new Vector3(0,.17f,21.9f*side),new Vector3(44,.25f,.2f),curb);
                    StreetLamp(block.transform,new Vector3(20*side,.2f,-16));
                    StreetLamp(block.transform,new Vector3(20*side,.2f,16));
                }
                bool park = (x==0&&z==0)||(x==-2&&z==1);
                if(park) Park(block.transform);
                else
                {
                    for(int bx=-1;bx<=1;bx+=2)for(int bz=-1;bz<=1;bz+=2)
                    {
                        float w=12+Range(0,4),d=12+Range(0,4),height=Range(7,29);
                        if(x==1&&z==-1)height+=Range(9,24);
                        BuildBuilding(block.transform,new Vector3(bx*9.5f,.2f,bz*9.5f),w,d,height,facades[random.Next(facades.Length)]);
                    }
                    for(int side=-1;side<=1;side+=2)
                    {
                        Tree(block.transform,new Vector3(side*18.6f,.2f,0));
                        Tree(block.transform,new Vector3(0,.2f,side*18.6f));
                    }
                }
            }
            // Prevent the small prototype from appearing to end in mid-air.
            for(int i=-3;i<=3;i++)
            {
                Tree(world.transform,new Vector3(i*35,0,122));
                Tree(world.transform,new Vector3(i*35,0,-122));
                Tree(world.transform,new Vector3(122,0,i*35));
                Tree(world.transform,new Vector3(-122,0,i*35));
            }
            for(int i=-1;i<=1;i+=2)
            {
                Box("District boundary",world.transform,new Vector3(i*128,1,0),new Vector3(1,2,258),dark,true);
                Box("District boundary",world.transform,new Vector3(0,1,i*128),new Vector3(258,2,1),dark,true);
            }
        }
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        void BuildBuilding(Transform parent,Vector3 origin,float w,float d,float h,Material facade)
        {
            var b=new GameObject("Mixed-use masonry "+Mathf.RoundToInt(h)+"m");b.transform.SetParent(parent,false);b.transform.localPosition=origin;
            Box("Building collision volume",b.transform,new Vector3(0,h/2,0),new Vector3(w,h,d),curb,true).GetComponent<MeshRenderer>().enabled=false;
            Box("Ground floor",b.transform,new Vector3(0,1.45f,0),new Vector3(w+.12f,2.9f,d+.12f),facades[3]);
            float height=h-2.9f;
            Facade(b.transform,new Vector3(0,2.9f+height/2,d/2+.011f),Quaternion.identity,w,height,facade);
            Facade(b.transform,new Vector3(0,2.9f+height/2,-d/2-.011f),Quaternion.Euler(0,180,0),w,height,facade);
            Facade(b.transform,new Vector3(w/2+.011f,2.9f+height/2,0),Quaternion.Euler(0,90,0),d,height,facade);
            Facade(b.transform,new Vector3(-w/2-.011f,2.9f+height/2,0),Quaternion.Euler(0,-90,0),d,height,facade);
            Box("Roof",b.transform,new Vector3(0,h,0),new Vector3(w+.35f,.35f,d+.35f),dark);
            Box("Roof mechanical unit",b.transform,new Vector3(0,h+.5f,0),new Vector3(w*.3f,.9f,d*.26f),steel);
            for(int s=-1;s<=1;s+=2)
            {
                Box("Storefront glazing",b.transform,new Vector3(0,1.45f,s*(d/2+.09f)),new Vector3(w*.64f,2.3f,.08f),glass);
                Box("Shop door frame",b.transform,new Vector3(0,1.1f,s*(d/2+.16f)),new Vector3(1.3f,2.2f,.09f),steel);
                Box("Door glazing",b.transform,new Vector3(0,1.15f,s*(d/2+.23f)),new Vector3(1.0f,1.95f,.06f),glass);
                Box("Canopy",b.transform,new Vector3(0,2.85f,s*(d/2+.45f)),new Vector3(w*.71f,.2f,1.0f),dark);
            }
        }
        void Facade(Transform parent,Vector3 pos,Quaternion rot,float w,float h,Material mat)
        {
            var mesh=new Mesh{name="Facade modular windows"};
            mesh.vertices=new[]{new Vector3(-w/2,-h/2,0),new Vector3(w/2,-h/2,0),new Vector3(w/2,h/2,0),new Vector3(-w/2,h/2,0)};
            mesh.triangles=new[]{0,1,2,0,2,3};
            float tw=Mathf.Max(1,Mathf.Round(w/3)),th=Mathf.Max(1,Mathf.Round(h/3));
            mesh.uv=new[]{Vector2.zero,new Vector2(tw,0),new Vector2(tw,th),new Vector2(0,th)};mesh.RecalculateNormals();
            var go=new GameObject("Window grid");go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=rot;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        void Tree(Transform parent,Vector3 p)
        {
            var root=new GameObject("Deciduous tree");root.transform.SetParent(parent,false);root.transform.localPosition=p;
            float h=Range(3.9f,6.3f);
            Shape("Trunk",PrimitiveType.Cylinder,root.transform,new Vector3(0,h*.36f,0),new Vector3(.24f,h*.36f,.24f),trunk,true);
            for(int i=0;i<5;i++)
            {
                float a=i*72*Mathf.Deg2Rad;
                Shape("Crown",PrimitiveType.Sphere,root.transform,new Vector3(Mathf.Cos(a)*.72f,h*.72f+Range(-.35f,.45f),Mathf.Sin(a)*.72f),new Vector3(2.35f,2.0f,2.35f),leaf);
            }
        }
        void StreetLamp(Transform parent,Vector3 p)
        {
            var root=new GameObject("Streetlight");root.transform.SetParent(parent,false);root.transform.localPosition=p;
            Shape("Pole",PrimitiveType.Cylinder,root.transform,new Vector3(0,2.7f,0),new Vector3(.13f,2.7f,.13f),steel);
            Box("Bracket",root.transform,new Vector3(-.5f,5.4f,0),new Vector3(1.1f,.12f,.12f),steel);
            Box("Luminaire",root.transform,new Vector3(-1,5.33f,0),new Vector3(.52f,.12f,.28f),lamp);
        }
        void Park(Transform parent)
        {
            Box("Park lawn",parent,new Vector3(0,.27f,0),new Vector3(34,.12f,34),grass);
            Box("Park walkway",parent,new Vector3(0,.35f,0),new Vector3(3.2f,.12f,34),concrete);
            Box("Park walkway",parent,new Vector3(0,.36f,0),new Vector3(34,.12f,3.2f),concrete);
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            {
                Tree(parent,new Vector3(12*x,.34f,12*z));Tree(parent,new Vector3(6*x,.34f,10*z));
                Box("Bench seat",parent,new Vector3(9*x,.85f,4*z),new Vector3(2.1f,.18f,.58f),trunk,true);
                Box("Bench back",parent,new Vector3(9*x,1.22f,4*z-.24f),new Vector3(2.1f,.61f,.15f),trunk);
            }
            Shape("Fountain stone rim",PrimitiveType.Cylinder,parent,new Vector3(0,.65f,0),new Vector3(5.2f,.35f,5.2f),curb,true);
            Shape("Fountain water surface",PrimitiveType.Cylinder,parent,new Vector3(0,1.012f,0),new Vector3(4.5f,.015f,4.5f),water);
            Shape("Fountain central pedestal",PrimitiveType.Cylinder,parent,new Vector3(0,1.35f,0),new Vector3(.8f,.42f,.8f),curb);
        }
        void SpawnCars()
        {
            string[] names={"Sedan","Sport coupe","SUV","Pickup","Taxi","Van"};
            Vector3[] sizes={new Vector3(1.82f,1.43f,4.65f),new Vector3(1.91f,1.26f,4.37f),new Vector3(1.97f,1.78f,4.9f),
                new Vector3(2.05f,1.85f,5.3f),new Vector3(1.82f,1.49f,4.7f),new Vector3(2.03f,2.25f,5.35f)};
            for(int i=0;i<names.Length;i++)
            {
                float z=11+i*7.0f;
                var c=DriveableCar.Create(this,names[i],new Vector3(4.4f,0.1f,z),Quaternion.identity,sizes[i],paint[i],i);
                Cars.Add(c);
            }
            // Moving traffic follows a clockwise loop in the road network.
            Vector3[] loop={new Vector3(-54,0,-54),new Vector3(-54,0,54),new Vector3(54,0,54),new Vector3(54,0,-54)};
            for(int i=0;i<4;i++)
            {
                var c=DriveableCar.Create(this,"Traffic "+names[i],Vector3.Lerp(loop[i],loop[(i+1)%4],.28f)+Vector3.up*.12f,
                    Quaternion.LookRotation(loop[(i+1)%4]-loop[i]),sizes[i],paint[(i+2)%paint.Length],i);
                c.SetTraffic(loop,(i+1)%4);Cars.Add(c);
            }
        }
        void SpawnPedestrians()
        {
            Material skin=Mat("Skin",new Color(.64f,.41f,.29f)), pants=Mat("Trousers",new Color(.14f,.19f,.24f)), hair=Mat("Hair",new Color(.12f,.075f,.045f));
            for(int bx=-2;bx<2;bx++) for(int bz=-2;bz<2;bz++)
            {
                float x=(bx+.5f)*Spacing,z=(bz+.5f)*Spacing;
                Vector3[] walk={new Vector3(x-20,.2f,z-20),new Vector3(x-20,.2f,z+20),new Vector3(x+20,.2f,z+20),new Vector3(x+20,.2f,z-20)};
                for(int j=0;j<2;j++)
                {
                    var g=new GameObject("Resident "+(bx+2)+"-"+(bz+2)+"-"+j);
                    g.transform.position=Vector3.Lerp(walk[j*2],walk[(j*2+1)%4],Range(.15f,.65f));
                    var p=g.AddComponent<Pedestrian>();
                    p.Initialize(this,walk,(j*2+1)%4,Range(.9f,1.65f),outfits[random.Next(outfits.Length)],pants,skin,hair);
                }
            }
        }
        void SpawnPlayer()
        {
            var old=Camera.main;if(old!=null)old.gameObject.SetActive(false);
            var g=new GameObject("Player - first person");g.transform.position=new Vector3(7.7f,.24f,8);
            Player=g.AddComponent<PlayerController>();Player.Initialize(this);
        }
    }
}