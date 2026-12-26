using UnityEngine;
namespace Gridline {
public partial class World {
    void NightCircuit(){
        // One shared window atlas. Bright floors vary across the facade.
        const int n=256;
        var rng=new System.Random(723);
        var atlas=new Texture2D(n,n,TextureFormat.RGBA32,true,true){anisoLevel=4};
        var px=new Color32[n*n];
        for(int row=0;row<32;row++)for(int col=0;col<16;col++){
            float power=rng.Next(4)==0?.013f:rng.Next(10,95)*.009f;
            var light=row%9==0?new Color(.1f,.85f,1):rng.Next(3)==0?new Color(1,.55f,.21f):new Color(.49f,.68f,1);
            for(int y=1;y<=5;y++)for(int x=1;x<=14;x++)
                px[(row*8+y)*n+col*16+x]=light*power*(x==7?.16f:y==5?1:.63f);
        }
        atlas.SetPixels32(px);atlas.Apply(true,true);textures.Add(atlas);
        var glass=Paint("42516B");
        glass.EnableKeyword("_EMISSION");glass.SetTexture("_EmissionMap",atlas);
        glass.SetColor("_EmissionColor",Color.white*2.25f);
        void Neon(string code,Color glow){
            var m=Paint(code);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",glow);
        }
        Neon("52E8F9",new Color(.08f,2.35f,3.4f));
        Neon("FF527B",new Color(3,.082f,.38f));
        Neon("EFF6FF",new Color(4.8f,5.2f,6));
        float w=(float)track.width;
        int spacing=Mathf.Max(1,Mathf.RoundToInt(32/(float)track.step));
        var batch=Group("Night race lighting",root.transform);
        for(int i=0,j=0;i<track.Count;i+=spacing,j++){
            if(Covered(i))continue;
            var pole=Group("Lighting rig",batch);
            pole.position=Point(i);
            pole.rotation=Quaternion.LookRotation(Point(i+1)-Point(i-1));
            int side=j%2==0?1:-1;
            string color=(j/4)%2==0?"52E8F9":"FF527B";
            for(int s=-1;s<=1;s+=2){
                float x=s*(w+3.47f);
                Part(pole,"343B45",new Vector3(x,4.33f,0),new Vector3(.134f,8.66f,.14f));
                Part(pole,"343B45",new Vector3(x-s*1.34f,8.6f,0),new Vector3(2.82f,.16f,.17f));
                Part(pole,"EFF6FF",new Vector3(x-s*2.38f,8.49f,0),new Vector3(1.85f,.16f,.7f));
                Part(pole,color,new Vector3(x,4.9f,-.09f),new Vector3(.068f,2.56f,.04f));
            }
            if(j%6==3){
                Part(pole,"172132",new Vector3(0,6.68f,0),new Vector3(2*w+7,1.21f,.53f));
                Part(pole,color,new Vector3(0,6.13f,-.28f),new Vector3(2*w+7,.064f,.064f));
                for(int s=-1;s<=1;s+=2)for(int k=0;k<5;k++)
                    Part(pole,k==0?"EFF6FF":color,new Vector3(s*(2.9f+k*.93f),6.75f,-.29f),new Vector3(.34f,.82f,.035f)).localRotation=Quaternion.Euler(0,0,s*26);
            }
            if(j%3==1&&i>60&&i<track.Count-60){
                Vector3 site=Point(i)+Right(i)*side*(w+39);
                if(Clear(site,i,24)){
                    float h=rng.Next(24,78);
                    Part(pole,"42516B",new Vector3(side*(w+39),h*.5f-2,0),new Vector3(19,h+4,24));
                    Part(pole,color,new Vector3(side*(w+39),h,0),new Vector3(19.25f,.44f,24.25f));
                }
            }
            if(j%12==11){MergeParts(batch);batch=Group("Night race lighting",root.transform);}
        }
        MergeParts(batch);
    }
}
}