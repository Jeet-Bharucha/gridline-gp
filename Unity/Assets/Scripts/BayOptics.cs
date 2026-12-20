using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace Gridline {
public partial class World {
    Camera floorCam;
    RenderTexture floorFeed;
    Material deck;
    // Use Ignore Raycast for the slab so the reflection never samples itself.
    const int floorLayer=2;
    void Deck(Transform room){
        var surface=Part(room,"47494B",Vector3.down*.135f,new Vector3(36,.27f,36));
        var shader=Resources.Load<Shader>("GridlineDeck");
        if(shader==null||!shader.isSupported)return;
        surface.gameObject.layer=floorLayer;
        deck=Paint("47494B");
        var grain=deck.mainTexture;
        deck.shader=shader;
        deck.SetTexture("_Grain",grain);
        deck.SetFloat("_Amount",0);
    }
    void FloorView(Camera eye,int level){
        if(deck==null)return;
        if(level==0){
            if(floorCam!=null)floorCam.enabled=false;
            deck.SetFloat("_Amount",0);
            return;
        }
        if(floorCam==null){
            floorCam=Group("Polished concrete reflection",bay).gameObject.AddComponent<Camera>();
            floorCam.clearFlags=CameraClearFlags.SolidColor;
            floorCam.backgroundColor=new Color(.066f,.073f,.09f);
            floorCam.allowHDR=false;floorCam.allowMSAA=false;
            var data=floorCam.GetUniversalAdditionalCameraData();
            data.renderShadows=false;data.renderPostProcessing=false;
            data.requiresColorTexture=false;data.requiresDepthTexture=false;
        }
        int width=level==2?768:448;
        int height=Mathf.Clamp(Mathf.RoundToInt(width/eye.aspect),128,768);
        if(floorFeed==null||floorFeed.width!=width||floorFeed.height!=height){
            FreeFloor();
            floorFeed=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){
                name="Bay gloss",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            if(!floorFeed.Create()){FreeFloor();deck.SetFloat("_Amount",0);return;}
            floorCam.targetTexture=floorFeed;deck.SetTexture("_View",floorFeed);
        }
        var t=eye.transform;
        Vector3 p=t.position;p.y=2*bay.position.y-p.y;
        floorCam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(
            Vector3.Reflect(t.forward,Vector3.up),Vector3.Reflect(t.up,Vector3.up)));
        floorCam.cullingMask=eye.cullingMask&~(1<<floorLayer);
        floorCam.depth=eye.depth-1;floorCam.aspect=eye.aspect;
        floorCam.fieldOfView=eye.fieldOfView;floorCam.nearClipPlane=.045f;floorCam.farClipPlane=38;
        floorCam.enabled=true;
        deck.SetFloat("_Amount",.32f);
    }
    void FreeFloor(){
        if(floorCam!=null){floorCam.enabled=false;floorCam.targetTexture=null;}
        if(floorFeed!=null){
            deck.SetTexture("_View",null);
            floorFeed.Release();Object.Destroy(floorFeed);floorFeed=null;
        }
    }
}
}