using UnityEngine;
using System;

// Short, quiet, non-musical foley generated once per room. No external audio files.
public sealed partial class GalleryReader
{
    AudioSource pages,motor;
    AudioClip rustle,signature,badgeSound;
    AudioClip Effect(string name,int kind,int length){
        const int rate=24000;
        var a=new float[length];var noise=new System.Random(731+kind);
        float low=0,slow=0;
        for(int i=0;i<length;i++){
            float t=i/(float)rate,frac=i/(float)length;
            float raw=(float)noise.NextDouble()*2-1;
            low+=.37f*(raw-low);slow+=.083f*(low-slow);
            float hiss=low-slow;
            if(kind==0)a[i]=hiss*Mathf.Sin(frac*Mathf.PI)*(.4f+.5f*Mathf.Abs(Mathf.Sin(24*t)));
            if(kind==1)a[i]=hiss*Mathf.Sin(frac*Mathf.PI)*Mathf.Pow(Mathf.Abs(Mathf.Sin(33*t)),.65f);
            if(kind==2)a[i]=(hiss*1.1f*Mathf.Exp(-110*t)+.21f*Mathf.Sin(12317*t)*Mathf.Exp(-25*t)+.14f*Mathf.Sin(18312*t)*Mathf.Exp(-39*t));
            if(kind==3)a[i]=(.43f*slow+.055f*Mathf.Sin(2*Mathf.PI*116*t)+.026f*Mathf.Sin(2*Mathf.PI*233*t))*Mathf.Min(1,Mathf.Min(i,length-i)/42f);
        }
        var clip=AudioClip.Create(name,length,1,rate,false);clip.SetData(a,0);owned.Add(clip);return clip;
    }
    void PrepareSound(){
        pages=gameObject.AddComponent<AudioSource>();pages.playOnAwake=false;
        rustle=Effect("纸页",0,6100);
        if(Room==Chamber){signature=Effect("笔迹",1,12800);badgeSound=Effect("徽章",2,5500);}
        if(worker){
            motor=canister.gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;
            motor.spatialBlend=1;motor.dopplerLevel=0;motor.volume=0;
            motor.minDistance=1.1f;motor.maxDistance=7;motor.rolloffMode=AudioRolloffMode.Linear;
            motor.clip=Effect("清洁装置",3,48000);motor.loop=true;motor.Play();
        }
    }
    void Sound(string action){
        if(!pages)return;
        if(action=="sign"&&signature)pages.PlayOneShot(signature,.16f);
        else if((action=="resolved"||action=="end:2"||action=="end:0")&&badgeSound)pages.PlayOneShot(badgeSound,.21f);
        else if(action=="paper"||action.StartsWith("file:",StringComparison.Ordinal))pages.PlayOneShot(rustle,.13f);
    }
}
