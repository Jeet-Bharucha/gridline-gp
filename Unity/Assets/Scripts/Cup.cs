using UnityEngine;
namespace Gridline {
public partial class World {
    readonly Transform[] cups=new Transform[3],paper=new Transform[168];
    readonly Transform[,,] arms=new Transform[3,2,3];
    static readonly string[] metals={"FFBA32","CEEBFC","CA7543"};
    int winners;
    void Awards(int j,Transform body,string suit){
        var cup=cups[j]=Group("Trophy",body);
        string metal=metals[j];
        var m=Paint(metal);m.SetFloat("_Metallic",.68f);m.SetFloat("_Smoothness",.79f);
        Part(cup,"0F1924",Vector3.down*.219f,new Vector3(.23f,.041f,.23f),PrimitiveType.Cylinder);
        Part(cup,metal,Vector3.down*.132f,new Vector3(.068f,.09f,.068f),PrimitiveType.Cylinder);
        Part(cup,metal,Vector3.up*.024f,new Vector3(.297f,.262f,.297f),PrimitiveType.Sphere);
        Part(cup,metal,Vector3.up*.115f,new Vector3(.304f,.08f,.304f),PrimitiveType.Cylinder);
        Part(cup,"56351D",Vector3.up*.196f,new Vector3(.273f,.002f,.273f),PrimitiveType.Cylinder);
        for(int n=0;n<2;n++){
            int s=n*2-1;
            Part(cup,metal,new Vector3(s*.18f,.014f,0),new Vector3(.18f,.034f,.035f));
            Part(cup,metal,new Vector3(s*.18f,.145f,0),new Vector3(.18f,.034f,.035f));
            Part(cup,metal,new Vector3(s*.25f,.08f,0),new Vector3(.038f,.15f,.038f));
            arms[j,n,0]=Part(body,suit,Vector3.zero,Vector3.one,PrimitiveType.Cylinder);
            arms[j,n,1]=Part(body,suit,Vector3.zero,Vector3.one,PrimitiveType.Cylinder);
            arms[j,n,2]=Part(body,"151B28",Vector3.zero,Vector3.one*.14f,PrimitiveType.Sphere);
        }
        MergeParts(cup);
    }
    void Limb(Transform bone,Vector3 a,Vector3 b){
        bone.localPosition=(a+b)*.5f;
        bone.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        bone.localScale=new Vector3(.145f,(b-a).magnitude*.5f,.145f);
    }
    void CelebrationMotion(Camera lens,float t){
        float close=Mathf.SmoothStep(0,1,(t-.7f)/2.5f)*(1-Mathf.SmoothStep(0,1,(t-4)/2.2f));
        lens.fieldOfView=35;
        lens.transform.position=presentation.position+new Vector3(Mathf.Sin(t*.57f)*1.15f,2.16f+close*.86f,-8.45f+close*3.4f);
        lens.transform.LookAt(presentation.position+Vector3.up*(1.79f+close*.86f));
        for(int j=0;j<winners;j++){
            float u=t-1.5f-j*.35f;
            float lift=Mathf.SmoothStep(0,1,u/1.36f);
            var body=champions[j];
            body.localRotation=Quaternion.Euler(0,Mathf.Sin(t*2+j)*7,Mathf.Sin(t*4+j)*lift*3);
            var p=body.localPosition;
            p.y=1.16f-j*.32f+lift*.085f*Mathf.Abs(Mathf.Sin(u*4));
            body.localPosition=p;
            Vector3 center=new Vector3(0,1.05f+lift*.99f,-.44f+.245f*lift-.155f*Mathf.Sin(lift*Mathf.PI));
            cups[j].localPosition=center;
            for(int n=0;n<2;n++){
                int s=2*n-1;
                Vector3 shoulder=new Vector3(.242f*s,1.28f,0),hand=center+new Vector3(.25f*s,.064f,0);
                Vector3 mid=(shoulder+hand)*.5f;
                Vector3 elbow=mid+new Vector3(s*.21f,-.235f*(1-lift),.068f);
                Limb(arms[j,n,0],shoulder,elbow);Limb(arms[j,n,1],elbow,hand);arms[j,n,2].localPosition=hand;
            }
        }
        for(int i=0;i<paper.Length;i++){
            var bit=paper[i];
            float a=t-2.42f-(i%7)*.07f-(i%3)*1.62f;
            bool active=a>=0&&a<3;
            if(bit.gameObject.activeSelf!=active)bit.gameObject.SetActive(active);
            if(!active)continue;
            float side=i%2==0?1:-1;
            bit.localPosition=new Vector3(side*(3.4f-(.64f+i%13*.195f)*a)+.17f*Mathf.Sin(i+a*8),
                .35f+(5.1f+i%17*.19f)*a-3.55f*a*a,-1.17f+(i%9)*.24f);
            bit.localRotation=Quaternion.Euler(232*a+i*67,126*a,430*a+i*13);
        }
    }
}
}
