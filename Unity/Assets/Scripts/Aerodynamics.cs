using UnityEngine;
namespace Gridline {
public partial class World {
    // Interpolate in longitudinal distance. Limited slopes preserve the intake
    // shoulders and avoid overshooting thin edges on unevenly spaced stations.
    static float Tangent(float a,float b,float c,float h,float k){
        float left=(b-a)/h,right=(c-b)/k;
        return left*right<=0?0:2*left*right/(left+right);
    }
    static Vector4[] Fair(Vector4[] rows){
        int last=rows.Length-1;
        var output=new Vector4[last*4+1];
        for(int i=0;i<last;i++){
            var a=rows[Mathf.Max(i-1,0)];var b=rows[i];var c=rows[i+1];var d=rows[Mathf.Min(i+2,last)];
            float span=c.x-b.x;
            for(int j=0;j<4;j++){
                float t=j*.25f,u=1-t;
                var q=Vector4.Lerp(b,c,t);
                for(int k=1;k<4;k++){
                    float m=i==0?(c[k]-b[k])/span:Tangent(a[k],b[k],c[k],b.x-a.x,span);
                    float n=i+1==last?(c[k]-b[k])/span:Tangent(b[k],c[k],d[k],span,d.x-c.x);
                    q[k]=b[k]+(c[k]-b[k])*t*t*(3-2*t)+span*t*u*(m*u-n*t);
                }
                output[4*i+j]=q;
            }
        }
        output[4*last]=rows[last];return output;
    }
    void RearPlane(int layer){
        const int steps=36,ring=24;
        var verts=new Vector3[(steps+1)*ring];var indices=new int[steps*ring*6];
        int at=0;
        for(int i=0;i<=steps;i++){
            float s=i*2f/steps-1,tip=s*s*s*s;
            for(int j=0;j<ring;j++){
                float a=j*Mathf.PI*2/ring,t=.5f-.5f*Mathf.Cos(a);
                float z=(layer==0?-1.958f:-2.245f)-(layer==0?.332f:.19f)*t+.042f*tip;
                float y=(layer==0?.786f:.931f)+(layer==0?.108f:.171f)*t*t+
                    (layer==0?.108f:.035f)*tip+.009f*t+.026f*Mathf.Sin(a)*(1-.52f*t);
                int k=i*ring+j,b=i*ring+(j+1)%ring;
                verts[k]=new Vector3(.555f*s,y,z);
                if(i==0)continue;
                indices[at++]=k-ring;indices[at++]=k;indices[at++]=b;
                indices[at++]=k-ring;indices[at++]=b;indices[at++]=b-ring;
            }
        }
        var wing=new Mesh{name="Swan neck aerofoil",vertices=verts,triangles=indices};
        wing.RecalculateNormals();meshes.Add(wing);
        var go=Group(wing.name,shell).gameObject;
        go.AddComponent<MeshFilter>().sharedMesh=wing;
        go.AddComponent<MeshRenderer>().sharedMaterial=Paint(layer==0?"121723":"D71938");
    }
    void AeroHardware(){
        RearPlane(0);RearPlane(1);
        Body("Flap actuator","121723",0,new Vector4(-2.394f,1.088f,.018f,.032f),
            new Vector4(-2.21f,.983f,.031f,.043f),new Vector4(-2.032f,.917f,.022f,.019f));
        Link(new Vector3(0,.8f,-2.078f),new Vector3(0,.926f,-2.078f),.031f);
        for(int s=-1;s<=1;s+=2){
            Body("End fence","D71938",s*.556f,new Vector4(-2.473f,1.036f,.012f,.086f),
                new Vector4(-2.374f,.95f,.017f,.18f),new Vector4(-2.218f,.896f,.017f,.206f),
                new Vector4(-2.04f,.866f,.014f,.149f),new Vector4(-1.944f,.892f,.009f,.054f));
            Body("Outwash","121723",s*.962f,new Vector4(2.075f,.263f,.008f,.065f),
                new Vector4(2.219f,.238f,.016f,.14f),new Vector4(2.56f,.187f,.014f,.101f),
                new Vector4(2.749f,.134f,.009f,.046f));
            for(int j=0;j<5;j++)
                Part(shell,"FF2923",new Vector3(s*.554f,.77f+j*.031f,-2.366f-.018f*j),new Vector3(.026f,.02f,.025f));
            Link(new Vector3(s*.36f,.155f,-1.31f),new Vector3(s*.761f,.322f,-1.73f),.023f);
            Link(new Vector3(s*.331f,.16f,.93f),new Vector3(s*.853f,.214f,.685f),.014f);
        }
    }
}
}