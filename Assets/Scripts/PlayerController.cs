using UnityEngine;
namespace Selene.CityLab {
public sealed class PlayerController : MonoBehaviour
{
    CityLab lab; CharacterController cc; Camera view; Transform cam; DriveableCar active, nearby; float pitch, vertical, yaw; bool chase=true; float bob; Vector3 spawn;
    GUIStyle title, body;
    public void Initialize(CityLab city)
    {
        lab=city;spawn=transform.position;
        cc=gameObject.AddComponent<CharacterController>();cc.height=1.77f;cc.radius=.34f;cc.center=new Vector3(0,.89f,0);cc.stepOffset=.32f;cc.slopeLimit=50;cc.skinWidth=.06f;
        var g=new GameObject("Eyes");g.transform.SetParent(transform,false);g.transform.localPosition=new Vector3(0,1.64f,0);
        view=g.AddComponent<Camera>();view.tag="MainCamera";view.fieldOfView=73;view.nearClipPlane=.055f;view.farClipPlane=650;g.AddComponent<AudioListener>();cam=g.transform;
        Lock(true);
    }
    void Lock(bool locked){Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!locked;}
    void Update()
    {
        if(lab==null)return;
        if(Input.GetKeyDown(KeyCode.Escape)){Lock(false);return;}
        if(Cursor.lockState!=CursorLockMode.Locked){if(Input.GetMouseButtonDown(0))Lock(true);return;}
        if(Input.GetKeyDown(KeyCode.E))
        {
            if(active!=null) ExitVehicle();
            else {FindNearby();if(nearby!=null)EnterVehicle(nearby);}
        }
        if(active!=null)
        {
            if(Input.GetKeyDown(KeyCode.V)) chase=!chase;
            if(Input.GetKeyDown(KeyCode.R))active.ResetUpright();
            return;
        }
        if(Input.GetKeyDown(KeyCode.R)){cc.enabled=false;transform.position=spawn;cc.enabled=true;vertical=0;}
        yaw+=Input.GetAxisRaw("Mouse X")*2.15f;
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.15f,-84,84);
        transform.rotation=Quaternion.Euler(0,yaw,0);
        float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        float z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        Vector3 input=Vector3.ClampMagnitude(new Vector3(x,0,z),1);
        bool run=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        if(cc.isGrounded){vertical=-2;if(Input.GetKeyDown(KeyCode.Space))vertical=4.8f;}
        else vertical-=14.5f*Time.deltaTime;
        cc.Move((transform.TransformDirection(input)*(run?6.6f:3.3f)+Vector3.up*vertical)*Time.deltaTime);
        bob+=Time.deltaTime*(run?12:8)*input.magnitude;
        cam.localPosition=new Vector3(0,1.64f+(cc.isGrounded?Mathf.Sin(bob)*.027f*input.magnitude:0),0);
        cam.localRotation=Quaternion.Euler(pitch,0,0);
        FindNearby();
    }
    void LateUpdate()
    {
        if(active==null)return;
        Transform t=active.transform;
        if(chase)
        {
            Vector3 pivot=t.position+Vector3.up*1.7f,target=pivot-t.forward*6.3f+Vector3.up*2.0f;
            if(Physics.Linecast(pivot,target,out RaycastHit hit) && hit.collider.transform.root!=t)target=hit.point+hit.normal*.3f;
            cam.position=Vector3.Lerp(cam.position,target,1-Mathf.Exp(-Time.deltaTime*9));
            cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(t.position+Vector3.up*1.2f+t.forward*3-cam.position),1-Mathf.Exp(-Time.deltaTime*9));
        }else
        {
            cam.position=t.TransformPoint(new Vector3(-.32f,active.Height*.78f,.51f));cam.rotation=t.rotation;
        }
    }
    void FindNearby()
    {
        nearby=null;float best=3.0f;
        foreach(var c in lab.Cars)
        {
            if(c==null||c.SpeedKph>5)continue;
            float d=Vector3.Distance(transform.position,c.transform.position);
            if(d<best){best=d;nearby=c;}
        }
    }
    void EnterVehicle(DriveableCar c)
    {
        active=c;nearby=null;c.TakeControl(true);cc.enabled=false;chase=true;cam.SetParent(null,true);
    }
    void ExitVehicle()
    {
        if(active.SpeedKph>7)return;
        Vector3 left=active.transform.position-active.transform.right*(active.Width*.5f+.85f)+Vector3.up*.14f;
        Vector3 right=active.transform.position+active.transform.right*(active.Width*.5f+.85f)+Vector3.up*.14f;
        Vector3 exit=left;
        if(Physics.CheckCapsule(left+Vector3.up*.38f,left+Vector3.up*1.45f,.29f,~0,QueryTriggerInteraction.Ignore))exit=right;
        if(Physics.CheckCapsule(exit+Vector3.up*.38f,exit+Vector3.up*1.45f,.29f,~0,QueryTriggerInteraction.Ignore))return;
        yaw=active.transform.eulerAngles.y;pitch=0;active.TakeControl(false);active=null;
        transform.SetPositionAndRotation(exit,Quaternion.Euler(0,yaw,0));cc.enabled=true;vertical=0;
        cam.SetParent(transform,false);cam.localPosition=new Vector3(0,1.64f,0);cam.localRotation=Quaternion.identity;
    }
    void OnGUI()
    {
        if(lab==null)return;
        if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};
            body=new GUIStyle(GUI.skin.label){fontSize=14,normal={textColor=new Color(.9f,.93f,.96f)}};}
        GUI.color=new Color(.02f,.025f,.04f,.83f);GUI.DrawTexture(new Rect(17,17,342,112),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(29,23,330,31),"SELENE  /  CITY LAB",title);
        int h=Mathf.FloorToInt(lab.Hour),m=Mathf.FloorToInt((lab.Hour-h)*60);
        GUI.Label(new Rect(29,55,330,23),$"{h:00}:{m:00}  |  {lab.Cars.Count} vehicles  |  32 residents",body);
        GUI.Label(new Rect(29,79,330,25),active==null?"ON FOOT   /   LIVING DISTRICT":$"{active.DisplayName.ToUpperInvariant()}   /   {active.SpeedKph:0} km/h",body);
        string info=active!=null?"WASD drive | SPACE brake | V camera | E exit (stop)":
            nearby!=null?"E  Enter "+nearby.DisplayName:"WASD walk | SHIFT run | SPACE jump | E enter car";
        GUI.color=new Color(.02f,.025f,.04f,.85f);GUI.DrawTexture(new Rect(17,Screen.height-71,515,54),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(29,Screen.height-68,490,24),info,body);
        GUI.Label(new Rect(29,Screen.height-44,490,25),"T day/night  |  Y pause time  |  R reset  |  ESC release mouse",body);
        if(Cursor.lockState!=CursorLockMode.Locked){GUI.Box(new Rect(Screen.width/2-145,Screen.height/2-25,290,50),"Click to enter the city");}
        else GUI.Label(new Rect(Screen.width/2-5,Screen.height/2-11,20,20),"+",body);
    }
}}
