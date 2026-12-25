using UnityEngine;
namespace Selene.CityLab {
public sealed class DriveableCar : MonoBehaviour
{
    public string DisplayName {get;private set;}
    public float Width {get;private set;}
    public float Height {get;private set;}
    public float SpeedKph => rb==null?0:rb.linearVelocity.magnitude*3.6f;
    Rigidbody rb; Transform[] wheel=new Transform[4]; Transform[] wheelPivot=new Transform[4];
    bool player,traffic;Vector3[] route;int next;float length,steerInput,gas,brake,spin;Vector3 spawn;Quaternion spawnRot;
    public static DriveableCar Create(CityLab lab,string name,Vector3 pos,Quaternion rot,Vector3 dimensions,Material paint,int style)
    {
        var g=new GameObject("Vehicle - "+name);g.transform.SetPositionAndRotation(pos,rot);
        var car=g.AddComponent<DriveableCar>();car.Setup(lab,name,dimensions,paint,style);return car;
    }
    void Setup(CityLab lab,string name,Vector3 d,Material paint,int style)
    {
        DisplayName=name;Width=d.x;Height=d.y;length=d.z;spawn=transform.position;spawnRot=transform.rotation;
        rb=gameObject.AddComponent<Rigidbody>();rb.mass=style==2||style==3||style==5?1850:1350;rb.centerOfMass=new Vector3(0,.38f,0);
        rb.linearDamping=.12f;rb.angularDamping=3.0f;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        var box=gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,Height*.49f,0);box.size=new Vector3(Width*.92f,Height*.78f,length*.96f);
        Material trim=lab.Dark,glass=lab.Glass,steel=lab.Steel;
        // A rounded, tapered shell built from several cross-sections instead of a cube car.
        Shell("Lower body",paint,new[]{-length*.5f,-length*.37f,0,length*.37f,length*.5f},new[]{.82f,.99f,1f,.98f,.81f},new[]{.49f,.65f,.69f,.64f,.48f},.23f);
        float cabinH=Height*.91f;
        if(style==5)
        {
            Shell("Van upper body",paint,new[]{-length*.47f,-length*.36f,length*.24f,length*.40f},new[]{.83f,.95f,.94f,.75f},new[]{cabinH,cabinH,cabinH,cabinH*.80f},.66f);
            lab.Box("Van windscreen",transform,new Vector3(0,Height*.75f,length*.365f),new Vector3(Width*.80f,Height*.31f,.08f),glass).transform.localRotation=Quaternion.Euler(-14,0,0);
        }
        else
        {
            float rear=style==3?-.15f:-length*.24f;
            Shell("Cabin glazing",glass,new[]{rear,-length*.16f,length*.12f,length*.26f},new[]{.70f,.80f,.76f,.62f},new[]{.72f,cabinH,cabinH,.72f},.65f);
            lab.Box("Roof",transform,new Vector3(0,cabinH-.02f,-length*.02f),new Vector3(Width*.72f,.07f,length*.26f),paint);
        }
        if(style==3)lab.Box("Pickup cargo bed",transform,new Vector3(0,.72f,-length*.33f),new Vector3(Width*.68f,.08f,length*.3f),trim);
        else if(style==4)lab.Box("Taxi roof sign",transform,new Vector3(0,cabinH+.15f,0),new Vector3(.52f,.24f,.26f),lab.Lamp);
        for(int s=-1;s<=1;s+=2)
        {
            lab.Box("Headlight",transform,new Vector3(s*Width*.30f,.61f,length*.493f),new Vector3(Width*.26f,.13f,.08f),lab.Lamp);
            lab.Box("Taillight",transform,new Vector3(s*Width*.30f,.61f,-length*.493f),new Vector3(Width*.23f,.13f,.07f),lab.Mat("Ruby tail lens",new Color(.72f,.035f,.025f),.1f,.7f));
            lab.Box("Door handle",transform,new Vector3(s*Width*.5f,.76f,-length*.08f),new Vector3(.06f,.06f,.23f),steel);
            lab.Box("Mirror",transform,new Vector3(s*Width*.53f,.95f,length*.16f),new Vector3(.23f,.14f,.2f),trim);
            for(int z=0;z<2;z++)
            {
                int i=(s<0?0:2)+z;var pivot=new GameObject("Steering wheel pivot");pivot.transform.SetParent(transform,false);
                pivot.transform.localPosition=new Vector3(s*Width*.48f,.34f,(z==0?1:-1)*length*.32f);wheelPivot[i]=pivot.transform;
                var axle=new GameObject("Wheel rolling visual");axle.transform.SetParent(pivot.transform,false);wheel[i]=axle.transform;
                var tire=lab.Shape("Tire",PrimitiveType.Cylinder,axle.transform,Vector3.zero,new Vector3(.70f,.13f,.70f),trim);tire.transform.localRotation=Quaternion.Euler(0,0,90);
                var rim=lab.Shape("Wheel rim",PrimitiveType.Cylinder,axle.transform,new Vector3(s*.14f,0,0),new Vector3(.48f,.025f,.48f),steel);rim.transform.localRotation=Quaternion.Euler(0,0,90);
            }
        }
        lab.Box("Front grille",transform,new Vector3(0,.42f,length*.503f),new Vector3(Width*.52f,.15f,.035f),trim);
        lab.Box("License plate",transform,new Vector3(0,.36f,-length*.505f),new Vector3(.39f,.14f,.035f),lab.White);
    }
    void Shell(string name,Material material,float[] z,float[] widths,float[] heights,float bottom)
    {
        int n=z.Length;var v=new Vector3[n*8];var idx=new System.Collections.Generic.List<int>();
        // ring order each section: chamfered rectangle in XY plane
        for(int i=0;i<n;i++)
        {
            float x=Width*.5f*widths[i],top=heights[i],ch=Mathf.Min(.10f,(top-bottom)*.24f);
            Vector2[] ring={new Vector2(-x+ch,bottom),new Vector2(x-ch,bottom),new Vector2(x,bottom+ch),new Vector2(x,top-ch),
                new Vector2(x-ch,top),new Vector2(-x+ch,top),new Vector2(-x,top-ch),new Vector2(-x,bottom+ch)};
            for(int j=0;j<8;j++)v[i*8+j]=new Vector3(ring[j].x,ring[j].y,z[i]);
        }
        for(int i=0;i<n-1;i++)for(int j=0;j<8;j++)
        {int a=i*8+j,b=i*8+(j+1)%8,c=(i+1)*8+j,e=(i+1)*8+(j+1)%8;idx.Add(a);idx.Add(b);idx.Add(c);idx.Add(b);idx.Add(e);idx.Add(c);}
        for(int j=1;j<7;j++){idx.Add(0);idx.Add(j+1);idx.Add(j);idx.Add((n-1)*8);idx.Add((n-1)*8+j);idx.Add((n-1)*8+j+1);}
        var mesh=new Mesh{name=name};mesh.vertices=v;mesh.triangles=idx.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        var go=new GameObject(name);go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    public void SetTraffic(Vector3[] points,int index){traffic=true;route=points;next=index;}
    public void TakeControl(bool value){player=value;traffic=false;gas=steerInput=0;brake=1;}
    public void ResetUpright(){rb.position=spawn;rb.rotation=spawnRot;rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
    void Update()
    {
        if(player)
        {
            gas=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            steerInput=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            brake=Input.GetKey(KeyCode.Space)?1:0;
        }
        spin+=Vector3.Dot(rb.linearVelocity,transform.forward)*Time.deltaTime*165f;
        for(int i=0;i<4;i++)
        {
            wheel[i].localRotation=Quaternion.Euler(spin,0,0);
            wheelPivot[i].localRotation=Quaternion.Euler(0,i%2==0?steerInput*29:0,0);
        }
    }
    void FixedUpdate()
    {
        bool ground=Physics.Raycast(transform.position+Vector3.up*.45f,Vector3.down,.9f,~0,QueryTriggerInteraction.Ignore);
        if(traffic&&route!=null)
        {
            Vector3 delta=route[next]-transform.position;delta.y=0;
            if(delta.sqrMagnitude<16f){next=(next+1)%route.Length;delta=route[next]-transform.position;delta.y=0;}
            float angle=Vector3.SignedAngle(transform.forward,delta,Vector3.up);steerInput=Mathf.Clamp(angle/27,-1,1);
            gas=SpeedKph<27? .65f:0;brake=0;
            if(Physics.SphereCast(transform.position+Vector3.up*.6f+transform.forward*(length*.54f),.60f,transform.forward,out var hit,4f) && hit.collider.transform.root!=transform){gas=0;brake=1;}
        }
        else if(!player){gas=0;steerInput=0;brake=1;}
        if(!ground)return;
        Vector3 velocity=rb.linearVelocity;float front=Vector3.Dot(velocity,transform.forward);
        float lateral=Vector3.Dot(velocity,transform.right);
        rb.AddForce(-transform.right*lateral*rb.mass*5.4f,ForceMode.Force);
        float speedLimit=gas>=0?21:6;
        if(Mathf.Abs(front)<speedLimit||Mathf.Sign(gas)!=Mathf.Sign(front))rb.AddForce(transform.forward*gas*rb.mass*4.4f,ForceMode.Force);
        if(brake>0)rb.AddForce(-new Vector3(velocity.x,0,velocity.z)*rb.mass*5.8f,ForceMode.Force);
        else rb.AddForce(-transform.forward*front*rb.mass*.12f,ForceMode.Force);
        float turn=steerInput*Mathf.Clamp(front/4,-1,1)*75f*Time.fixedDeltaTime*(1-Mathf.Clamp01(Mathf.Abs(front)/35)*.5f);
        rb.MoveRotation(rb.rotation*Quaternion.Euler(0,turn,0));
    }
}}
