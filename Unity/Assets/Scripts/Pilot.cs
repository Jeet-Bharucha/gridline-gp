using UnityEngine;
namespace Gridline {
public partial class World {
    const string Skin="C38C69",Hair="301E1A",Panel="D6D9DD",Suit="313F55",Boot="151B28";
    Transform portrait,maskHead;
    Transform[] cuts=new Transform[3],faces=new Transform[3];
    int faceId,hairId,skinId,dyeId,trimId;
    bool helmetOn;
    static readonly string[] complexions={"F0C2A0","D99A74","B77A51","965D40","70422F","482D23"};
    static readonly string[] dyes={"221B18","54301F","A76A37","D5B476","6C3024","97948C"};
    // Closed horizontal cross sections. Each row is height, half width, half depth, fore/aft offset.
    Transform Tailor(Transform parent,string mat,float side,params Vector4[] rows){
        if(rows.Length>=4)rows=Fair(rows);
        const int n=36;
        var v=new Vector3[n*rows.Length];var uv=new Vector2[v.Length];
        var tri=new int[(rows.Length-1)*n*6+(n-2)*6];int k=0;
        for(int j=0;j<rows.Length;j++)for(int i=0;i<n;i++){
            var row=rows[j];float a=i*(2*Mathf.PI/n);
            int p=j*n+i,b=j*n+(i+1)%n;
            v[p]=new Vector3(side+Mathf.Sin(a)*row.y,row.x,row.w+Mathf.Cos(a)*row.z);
            if(mat==Suit){
                // Crease bands collect around elbows, waist, cuffs and knees.
                float h=row.x;
                float zone=h<0?Mathf.Abs(h+.29f):Mathf.Min(Mathf.Abs(h-.47f),Mathf.Abs(h-1.07f));
                float fold=.0042f*Mathf.Exp(-zone*zone*58)*Mathf.Sin(h*125+2*Mathf.Sin(a*3+h*12));
                v[p]+=new Vector3(Mathf.Sin(a)*fold,0,Mathf.Cos(a)*fold);
            }
            if(mat==Skin&&row.x>1.53f&&row.z>.035f){
                // Blend cheekbones, temples and chin into the face contour.
                float x=Mathf.Abs(v[p].x),y=row.x;
                float mound(float cx,float cy,float w,float h){
                    float dx=(x-cx)/w,dy=(y-cy)/h;
                    return Mathf.Exp(-dx*dx-dy*dy);
                }
                v[p].z+=Mathf.Max(0,Mathf.Cos(a))*(
                    (.008f+.001f*faceShape)*mound(.049f,1.623f,.027f,.026f)
                    -.004f*mound(.031f,1.65f,.018f,.013f)
                    +.005f*mound(.009f,1.55f,.026f,.019f));
            }
            uv[p]=new Vector2(.5f-.5f*Mathf.Cos(a),row.x);
            if(j==0)continue;
            tri[k++]=p-n;tri[k++]=b-n;tri[k++]=p;
            tri[k++]=p;tri[k++]=b-n;tri[k++]=b;
        }
        for(int i=1;i<n-1;i++){
            int z=v.Length-n;
            tri[k++]=0;tri[k++]=i+1;tri[k++]=i;
            tri[k++]=z;tri[k++]=z+i;tri[k++]=z+i+1;
        }
        var mesh=new Mesh{name="Tailored section",vertices=v,triangles=tri,uv=uv};
        mesh.RecalculateNormals();meshes.Add(mesh);
        var t=Group("Contour",parent);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(mat);
        return t;
    }
    void Oval(Transform g,string mat,float x,float y,float z,float w,float h,float depth,float roll=0){
        Part(g,mat,new Vector3(x,y,z),new Vector3(w,h,depth),PrimitiveType.Sphere).localRotation=Quaternion.Euler(0,0,roll);
    }
    int faceShape;
    void Head(Transform g,int shape){
        faceShape=shape;
        float jaw=.058f+shape*.005f;
        Tailor(g,Skin,0,new Vector4(1.531f,.024f,.037f,.046f),new Vector4(1.546f,jaw*.76f,.066f,.028f),
            new Vector4(1.576f,jaw,.082f,.012f),new Vector4(1.606f,.071f,.093f,.001f),
            new Vector4(1.637f,.078f,.095f,-.003f),new Vector4(1.655f,.078f,.094f,-.006f),
            new Vector4(1.678f,.079f,.101f,-.007f),new Vector4(1.72f,.077f,.092f,-.009f),
            new Vector4(1.752f,.059f,.07f,-.013f),new Vector4(1.771f,.021f,.026f,-.017f));
        Tailor(g,Skin,0,new Vector4(1.606f,.009f,.008f,.096f),new Vector4(1.615f,.015f,.016f,.101f),
            new Vector4(1.624f,.012f,.018f,.1f),new Vector4(1.659f,.008f,.009f,.089f),new Vector4(1.678f,.011f,.004f,.09f));
        for(int s=-1;s<=1;s+=2){
            Oval(g,Skin,.078f*s,1.623f,.001f,.022f,.057f,.031f,-s*8);
            Oval(g,"573629",.009f*s,1.611f,.111f,.005f,.003f,.005f);
            float x=(.03f+.001f*shape)*s;
            Oval(g,"48322B",x,1.654f,.082f,.036f,.014f,.011f,4*s);
            Oval(g,"CFC4B5",x,1.653f,.083f,.031f,.010f,.011f,4*s);
            Oval(g,"352B24",x,1.653f,.088f,.011f,.011f,.004f);
            Oval(g,"120F11",x,1.653f,.090f,.006f,.007f,.002f);
            Oval(g,"F6F3E7",x+.002f,1.655f,.091f,.002f,.002f,.001f);
            Oval(g,Hair,.029f*s,1.669f,.087f,.037f,.007f,.008f,s*(7-shape*3));
            Oval(g,Hair,.051f*s,1.669f,.074f,.022f,.005f,.007f,-s*12);
            Oval(g,"9C554B",.011f*s,1.581f,.094f,.025f,.006f,.006f,-s*5);
        }
        Oval(g,"AC6457",0,1.576f,.094f,.038f,.008f,.006f);
        Oval(g,"552D2B",0,1.58f,.097f,.043f,.002f,.002f);
        MergeParts(g);
    }
    // Neutral textile and skin detail, tinted by the driver's palette.
    void TailoringMaps(){
        foreach(string id in new[]{Suit,Skin,Hair,Boot}){
            var tex=new Texture2D(256,256,TextureFormat.RGBA32,true){anisoLevel=4};
            var px=new Color32[256*256];
            var rng=new System.Random(900);
            for(int y=0;y<256;y++)for(int x=0;x<256;x++){
                float u=x/256f,v=y/256f;
                float grain=(float)rng.NextDouble();
                float a;
                if(id==Suit){
                    float seam=Mathf.Abs(Mathf.Sin(25.13274f*u));
                    a=.9f+.065f*grain-(((x+y)&3)==0?.09f:0);
                    if(seam<.07f)a*=.65f;
                    if(seam>.07f&&seam<.105f&&(y%4)<2)a=1;
                    a-=.08f*Mathf.Sin(138.23f*v+3*Mathf.Sin(18.85f*u));
                }else if(id==Hair)a=.65f+.22f*Mathf.PerlinNoise(150*u,5*v)+.12f*grain;
                else if(id==Boot)a=.68f+.27f*grain;
                else a=.935f+.045f*grain+.02f*Mathf.Sin(u*31.416f+v*12.566f);
                px[y*256+x]=new Color(a,a,a,1);
            }
            tex.SetPixels32(px);tex.Apply(true,true);textures.Add(tex);
            var m=Paint(id);m.mainTexture=tex;m.SetFloat("_Smoothness",id==Skin?.33f:id==Boot?.39f:.18f);
        }
    }
    void Pilot(){
        TailoringMaps();
        model=Group("Race suit",bay);
        Tailor(model,Suit,0,new Vector4(.79f,.14f,.103f,0),new Vector4(.87f,.178f,.126f,0),
            new Vector4(.995f,.154f,.104f,0),new Vector4(1.06f,.148f,.102f,0),new Vector4(1.21f,.182f,.12f,.005f),
            new Vector4(1.32f,.203f,.137f,.005f),new Vector4(1.394f,.219f,.113f,0),
            new Vector4(1.432f,.176f,.099f,0),new Vector4(1.47f,.082f,.076f,0));
        Tailor(model,Skin,0,new Vector4(1.43f,.069f,.065f,0),new Vector4(1.596f,.057f,.054f,0));
        Tailor(model,Boot,0,new Vector4(1.452f,.1f,.089f,0),new Vector4(1.493f,.081f,.08f,0));
        Tailor(model,Boot,0,new Vector4(.99f,.16f,.11f,0),new Vector4(1.05f,.157f,.11f,0));
        for(int s=-1;s<=1;s+=2){
            float x=.098f*s;
            Tailor(model,Suit,x,new Vector4(.096f,.061f,.068f,0),new Vector4(.18f,.058f,.07f,0),
                new Vector4(.31f,.077f,.087f,-.012f),new Vector4(.44f,.071f,.076f,.01f),
                new Vector4(.486f,.074f,.082f,.018f),new Vector4(.53f,.078f,.081f,.008f),
                new Vector4(.724f,.098f,.11f,0),new Vector4(.849f,.094f,.118f,0),new Vector4(.926f,.076f,.096f,0));
            Tailor(model,Boot,x,new Vector4(.008f,.067f,.145f,.069f),new Vector4(.058f,.069f,.147f,.071f),
                new Vector4(.094f,.061f,.108f,.031f),new Vector4(.18f,.063f,.07f,0));
            Oval(model,Panel,x,.066f,.174f,.114f,.026f,.062f);
            Oval(model,Boot,x,.475f,.089f,.109f,.134f,.03f);
            Oval(model,Panel,.175f*s,.695f,.022f,.024f,.344f,.067f);
            Oval(model,Panel,.113f*s,1.385f,.087f,.159f,.05f,.039f,-s*14);
            Oval(model,Boot,.145f*s,1.169f,.056f,.049f,.274f,.057f,-s*9);
            for(int j=0;j<3;j++)Part(model,Panel,new Vector3(.083f*s,1.292f-j*.022f,.125f-j*.003f),
                new Vector3(.072f-.012f*j,.012f,.007f)).localRotation=Quaternion.Euler(0,s*30,0);
        }
        Part(model,Boot,new Vector3(0,1.223f,.125f),new Vector3(.009f,.357f,.01f)).localRotation=Quaternion.Euler(6,0,0);
        // Collar piping, belt hardware, and the stitched placket.
        Tailor(model,Panel,0,new Vector4(1.478f,.09f,.085f,0),new Vector4(1.486f,.087f,.083f,0));
        Part(model,"858E96",new Vector3(0,1.02f,.112f),new Vector3(.059f,.037f,.009f));
        Part(model,Boot,new Vector3(0,1.02f,.118f),new Vector3(.039f,.022f,.005f));
        for(int i=0;i<16;i++){
            float h=1.06f+i*.015f;
            float z=Mathf.Lerp(.102f,.142f,(h-1.06f)/.26f);
            Part(model,"858E96",new Vector3(0,h,z+.003f),new Vector3(.005f,.005f,.004f));
        }
        MergeParts(model);
        Wordmarks(model,true);
        var sleeves=Group("Sleeves",model);
        for(int s=-1;s<=1;s+=2){
            var arm=Tailor(sleeves,Suit,0,new Vector4(-.54f,.043f,.046f,.122f),new Vector4(-.38f,.062f,.065f,.049f),
                new Vector4(-.31f,.057f,.061f,0),new Vector4(-.268f,.062f,.066f,-.01f),new Vector4(-.14f,.073f,.078f,0),
                new Vector4(0,.078f,.083f,0),new Vector4(.051f,.059f,.063f,0),new Vector4(.071f,.023f,.023f,0));
            arm.localPosition=new Vector3(s*.205f,1.35f,0);arm.localRotation=Quaternion.Euler(0,0,s*6);
            Oval(sleeves,Panel,.221f*s,1.34f,0,.148f,.048f,.174f);
            Oval(sleeves,Boot,.263f*s,.8f,.126f,.107f,.152f,.11f);
            for(int j=0;j<4;j++)Oval(sleeves,Boot,.258f*s,.73f,.092f+j*.022f,.048f,.098f,.023f,-8*s);
            Oval(sleeves,Panel,.259f*s,.849f,.103f,.116f,.023f,.125f);
        }
        MergeParts(sleeves);
        portrait=Group("Portrait",model);
        for(int j=0;j<3;j++){
            Head(faces[j]=Group("Face",portrait),j);
            Transform h=cuts[j]=Group("Hair",portrait);
            Oval(h,Hair,0,1.698f,-.039f,.169f,.171f,.159f);
            Oval(h,Hair,0,1.739f,-.002f,.164f,.097f+j*.018f,.197f);
            for(int s=-1;s<=1;s+=2)Oval(h,Hair,.073f*s,1.69f,.014f,.024f,.089f,.097f);
            if(j>0)for(int k=-6;k<=6;k++){
                float y=1.748f+.012f*Mathf.Cos(k*.38f);
                Oval(h,Hair,.011f*k,y,.056f-.00085f*k*k,.034f,j==1?.091f:.064f,.107f,j==1?-32:10*k);
                if(j==2)Oval(h,Hair,.011f*k,y-.021f+.01f*Mathf.Sin(k*4),.08f-.001f*k*k,.042f,.056f,.049f);
            }
            MergeParts(h);
        }
        maskHead=Group("Race helmet",model);
        Oval(maskHead,"FCDD37",0,1.655f,.012f,.273f,.306f,.323f);
        Oval(maskHead,"182A44",0,1.665f,.094f,.269f,.113f,.186f);
        Oval(maskHead,Panel,0,1.713f,.086f,.271f,.026f,.176f);
        Tailor(maskHead,"FCDD37",0,new Vector4(1.514f,.104f,.122f,.034f),
            new Vector4(1.54f,.12f,.146f,.041f),new Vector4(1.591f,.131f,.147f,.043f),
            new Vector4(1.612f,.128f,.133f,.041f));
        for(int side=-1;side<=1;side+=2){
            Disc(maskHead,Boot,side*.134f,.038f,.004f).localPosition=new Vector3(side*.134f,1.66f,.066f);
            Disc(maskHead,"A7B1BB",side*.14f,.019f,.002f).localPosition=new Vector3(side*.14f,1.66f,.066f);
            for(int j=0;j<3;j++)Oval(maskHead,Boot,side*(.018f+j*.013f),1.571f,.19f-.002f*j,.007f,.023f,.009f,-12*side);
        }
        MergeParts(maskHead);
        Identity(faceId,skinId,hairId,dyeId,trimId,helmetOn);
    }
    public void Identity(int face,int tone,int style,int dye,int accent,bool visor){
        faceId=face;hairId=style;skinId=tone;dyeId=dye;trimId=accent;helmetOn=visor;
        ColorUtility.TryParseHtmlString("#"+complexions[tone],out var skin);
        ColorUtility.TryParseHtmlString("#"+dyes[dye],out var hair);
        Paint(Skin).color=skin;Paint(Hair).color=hair;Paint(Panel).color=Shade(accent);
        if(model==null)return;
        for(int j=0;j<3;j++){faces[j].gameObject.SetActive(j==faceId);cuts[j].gameObject.SetActive(j==hairId);}
        portrait.gameObject.SetActive(!visor);maskHead.gameObject.SetActive(visor);
    }
}
}
