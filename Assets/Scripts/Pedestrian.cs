using UnityEngine;
namespace Selene.CityLab {
public sealed class Pedestrian : MonoBehaviour
{
    Vector3[] route;int next;float speed,phase;Transform[] arms=new Transform[2],legs=new Transform[2];CharacterController cc;
    public void Initialize(CityLab lab,Vector3[] points,int index,float walkingSpeed,Material jacket,Material pants,Material skin,Material hair)
    {
        route=points;next=index;speed=walkingSpeed;phase=transform.position.x*.43f;
        cc=gameObject.AddComponent<CharacterController>();cc.height=1.72f;cc.radius=.25f;cc.center=new Vector3(0,.87f,0);cc.stepOffset=.2f;
        lab.Shape("Torso",PrimitiveType.Sphere,transform,new Vector3(0,1.21f,0),new Vector3(.45f,.61f,.28f),jacket);
        lab.Shape("Pelvis",PrimitiveType.Sphere,transform,new Vector3(0,.94f,0),new Vector3(.37f,.25f,.25f),pants);
        lab.Shape("Head",PrimitiveType.Sphere,transform,new Vector3(0,1.62f,.015f),new Vector3(.24f,.28f,.24f),skin);
        lab.Shape("Hair",PrimitiveType.Sphere,transform,new Vector3(0,1.70f,0),new Vector3(.245f,.12f,.24f),hair);
        for(int i=0;i<2;i++)
        {
            float side=i==0?-1:1;
            var a=new GameObject("Shoulder");a.transform.SetParent(transform,false);a.transform.localPosition=new Vector3(side*.265f,1.43f,0);arms[i]=a.transform;
            lab.Shape("Sleeve",PrimitiveType.Sphere,a.transform,new Vector3(0,-.16f,0),new Vector3(.13f,.35f,.14f),jacket);
            lab.Shape("Hand",PrimitiveType.Sphere,a.transform,new Vector3(0,-.36f,0),new Vector3(.11f,.15f,.11f),skin);
            var leg=new GameObject("Hip");leg.transform.SetParent(transform,false);leg.transform.localPosition=new Vector3(side*.105f,.87f,0);legs[i]=leg.transform;
            lab.Shape("Trouser leg",PrimitiveType.Sphere,leg.transform,new Vector3(0,-.36f,0),new Vector3(.18f,.75f,.19f),pants);
            lab.Box("Shoe",leg.transform,new Vector3(0,-.76f,.045f),new Vector3(.17f,.14f,.31f),hair);
        }
    }
    void Update()
    {
        if(route==null)return;
        Vector3 d=route[next]-transform.position;d.y=0;
        if(d.sqrMagnitude<.55f){next=(next+1)%route.Length;return;}
        bool near=CityLab.Instance!=null&&CityLab.Instance.Player!=null&&Vector3.Distance(transform.position,CityLab.Instance.Player.transform.position)<.65f;
        float actual=near?0:speed;
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),Time.deltaTime*7);
        cc.Move((d.normalized*actual+Vector3.down*2)*Time.deltaTime);
        phase+=Time.deltaTime*actual*6;
        for(int i=0;i<2;i++){float swing=actual>0?Mathf.Sin(phase+i*Mathf.PI)*25:0;
            legs[i].localRotation=Quaternion.Euler(swing,0,0);arms[i].localRotation=Quaternion.Euler(-swing*.65f,0,0);}
    }
}}
