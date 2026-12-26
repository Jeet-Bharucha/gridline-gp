using UnityEngine;
using System.Collections.Generic;

namespace Gridline {
public partial class World {
    readonly List<Texture2D> textures=new List<Texture2D>();
    Material sky;
    Texture2D Pattern(string type){
        const int n=512;
        var random=new System.Random(331);
        var pixels=new Color32[n*n];
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat,anisoLevel=6};
        float[] streaks=new float[n];
        for(int i=0;i<n;i++)streaks[i]=(float)random.NextDouble();
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=x/(float)n,v=y/(float)n;
            float rough=(float)random.NextDouble();
            float broad=Mathf.PerlinNoise(u*8,v*8);
            float f=.65f+.18f*broad+.17f*rough;
            if(type=="56763B"){
                f=.53f+.35f*broad+.23f*rough+.07f*Mathf.Sin(6.283f*u);
                pixels[y*n+x]=new Color(f*.94f,f,f*.8f,1);continue;
            }
            if(type=="343942"){
                float groove=Mathf.Abs(Mathf.Abs(u-.5f)-.057f);
                f=.675f+.23f*broad+.19f*rough+.038f*streaks[x]+.043f*Mathf.PerlinNoise(u*81,v*7);
                f-=Mathf.Clamp01(1-groove*46)*(.15f+.13f*streaks[x]);
                if(rough>.986f)f*=.57f;
                if(y==164 && x>224)f*=.61f;
            }else if(type=="121723")f=.65f+(((x/3+y/3)%2==0)?.11f:.3f);
            else if(type=="A7B1BB")f=y<18||y>491?.42f:y>214&&y<274?.68f:.92f;
            else if(type=="42516B")f=(x%64<9||y%42<12)?.34f:.6f+.4f*streaks[x/64];
            pixels[y*n+x]=new Color(f,f,f,1);
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);textures.Add(tex);return tex;
    }
    void AddLighting(bool night,bool dusk){
        var shader=Resources.Load<Shader>("GridlineSky");
        if(shader!=null){
            sky=new Material(shader);
            sky.SetColor("_Zenith",night?new Color(.01f,.02f,.085f):dusk?new Color(.18f,.18f,.4f):new Color(.07f,.32f,.66f));
            sky.SetColor("_Horizon",RenderSettings.fogColor);
            sky.SetFloat("_Night",night?1:0);
            RenderSettings.skybox=sky;
        }
        if(!night && !dusk)return;
        if(night)NightCircuit();
        for(int i=0;i<track.Count;i+=26){
            if(night)break;
            if(Covered(i))continue;
            var pole=Group("Track lighting",root.transform);
            int side=(i/26)%2==0?1:-1;
            pole.position=Point(i)+Right(i)*side*((float)track.width+4);
            pole.rotation=Quaternion.LookRotation(Point(i+1)-Point(i-1));
            Part(pole,"343B45",Vector3.up*5,new Vector3(.16f,10,.16f));
            Part(pole,"FFFAE8",new Vector3(-side*.9f,10,0),new Vector3(2.4f,.29f,1));
        }
        for(int i=0;i<3;i++){
            var light=Group("Floodlight",root.transform).gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.range=29;light.intensity=100;light.color=new Color(.76f,.86f,1);
            lights.Add(light);
        }
    }
    readonly List<Light> lights=new List<Light>();
    void Scenery(){
        var rng=new System.Random(83);
        float w=(float)track.width;
        string[] colors={"B5233C","273D64","E7E7DE","E99534","354457","72879B"};
        for(int i=0;i<track.Count;i+=8){
            if(Covered(i))continue;
            bool start=i<54||i>track.Count-54;
            int side=i%16==0?1:-1;
            int n=track.Wrap(i-8);
            bool braking=System.Math.Abs(track.bend[i])>.014 && System.Math.Abs(track.bend[n])<.008;
            if(braking){
                for(int j=1;j<=3;j++){
                    int k=track.Wrap(i-Mathf.RoundToInt(j*50/(float)track.step));
                    int outside=track.bend[i]>0?-1:1;
                    var sign=Group("Distance",root.transform);
                    sign.position=Point(k)+Right(k)*outside*(w+3.2f)+Vector3.up*1.71f;
                    sign.rotation=Quaternion.LookRotation(Point(k+1)-Point(k-1));
                    Part(sign,"F6F3E7",Vector3.zero,new Vector3(2.15f,1.1f,.06f));
                    Digits(sign,(50*j).ToString());
                    MergeParts(sign);
                }
            }
            if(!start && i%104!=0)continue;
            if(start)side=1;
            Vector3 center=Point(i)+Right(i)*side*(w+9);
            if(!Clear(center,i,18))continue;
            var stand=Group("Grandstand",root.transform);stand.position=center;
            stand.rotation=Quaternion.LookRotation((Point(i+1)-Point(i-1))*side);
            Part(stand,"293445",new Vector3(3.4f,2,0),new Vector3(7,4,22));
            for(int row=0;row<7;row++){
                float x=-2.4f+row*1.45f,y=1.8f+row*.69f;
                Part(stand,"8996A0",new Vector3(x,y-.43f,0),new Vector3(1.48f,.75f,22));
                for(int person=0;person<23;person++){
                    if(person==11||rng.Next(9)==0)continue;
                    float z=person*.93f-10.2f;
                    Part(stand,colors[rng.Next(colors.Length)],new Vector3(x,y+.29f,z),new Vector3(.46f,.72f,.55f));
                    Part(stand,"B88261",new Vector3(x,y+.76f,z),Vector3.one*.28f);
                }
            }
            for(int j=-1;j<=1;j++)Part(stand,"293445",new Vector3(6.9f,4.6f,j*10),new Vector3(.35f,9.2f,.35f));
            Part(stand,"DADCE0",new Vector3(2,9.1f,0),new Vector3(13,.3f,23)).localRotation=Quaternion.Euler(0,0,4);
            Part(stand,"C12536",new Vector3(-4.43f,8.67f,0),new Vector3(.21f,.46f,23));
            MergeParts(stand);
        }
        for(int i=-40;i<39;i+=5){
            Vector3 p=Point(i)-Right(i)*(w+10);
            if(!Clear(p,track.Wrap(i),17))continue;
            var box=Group("Pit garages",root.transform);box.position=p;
            box.rotation=Quaternion.LookRotation(Point(i+1)-Point(i-1));
            Part(box,"B3B9BF",new Vector3(0,3,0),new Vector3(9,6,15));
            Part(box,"25394E",new Vector3(4.52f,4.65f,0),new Vector3(.13f,1.6f,14.8f));
            Part(box,"19212E",new Vector3(4.51f,1.45f,0),new Vector3(.12f,2.9f,13.7f));
            Part(box,"C12536",new Vector3(4.8f,3.35f,0),new Vector3(.95f,.4f,15));
            Part(box,"E4E7EA",new Vector3(.4f,6.14f,0),new Vector3(10.7f,.28f,15));
            MergeParts(box);
        }
    }
    bool Clear(Vector3 p,int idx,float radius){
        for(int j=0;j<track.Count;j+=3){
            int delta=Mathf.Abs(j-idx);
            if(Mathf.Min(delta,track.Count-delta)<9)continue;
            if((Point(j)-p).sqrMagnitude<radius*radius)return false;
        }
        return true;
    }
    void Digits(Transform sign,string digits){
        // Viewed from the -Z approach.
        for(int n=0;n<digits.Length;n++){
            int mask=digits[n]=='1'?6:digits[n]=='5'?109:digits[n]=='2'?91:digits[n]=='3'?79:63;
            for(int k=0;k<7;k++){
                if((mask&(1<<k))==0)continue;
                bool bar=k==0||k==3||k==6;
                float x=(n-(digits.Length-1)*.5f)*.55f+(bar?0:k<3?.19f:-.19f);
                float y=k==0?.37f:k==3?-.37f:k==6?0:k==1||k==5?.185f:-.185f;
                Part(sign,"121723",new Vector3(x,y,-.044f),bar?new Vector3(.44f,.083f,.026f):new Vector3(.077f,.38f,.026f));
            }
        }
    }
}
}
