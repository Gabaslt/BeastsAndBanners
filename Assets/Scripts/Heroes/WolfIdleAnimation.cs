using UnityEngine;
namespace BeastsAndBanners.Heroes
{
    public sealed class WolfIdleAnimation:MonoBehaviour
    {
        Transform chest,head,tail,cape;
        Transform[] arms;
        Vector3 chestStart;
        Quaternion headStart,tailStart,capeStart;
        Quaternion[] armStart;
        float phase;
        public void Initialize(Transform chest,Transform head,Transform tail,Transform cape,Transform[] arms)
        {
            this.chest=chest; this.head=head; this.tail=tail; this.cape=cape; this.arms=arms;
            chestStart=chest.localPosition;headStart=head.localRotation;tailStart=tail.localRotation;
            if(cape!=null)capeStart=cape.localRotation;
            armStart=new Quaternion[arms.Length];for(int i=0;i<arms.Length;i++)armStart[i]=arms[i].localRotation;
            phase=Random.value*6.28318f;
        }
        void Update(){
            if(chest==null)return;
            float t=Time.time+phase;
            chest.localPosition=chestStart+Vector3.up*(Mathf.Sin(t*2f)*.012f);
            head.localRotation=headStart*Quaternion.Euler(Mathf.Sin(t*1.15f)*2f,Mathf.Sin(t*.7f)*6f,0);
            tail.localRotation=tailStart*Quaternion.Euler(0,Mathf.Sin(t*2.2f)*13f,0);
            if(cape!=null)cape.localRotation=capeStart*Quaternion.Euler(Mathf.Sin(t*1.9f)*5f,0,Mathf.Sin(t*1.2f)*2f);
            for(int i=0;i<arms.Length;i++) arms[i].localRotation=armStart[i]*Quaternion.Euler(Mathf.Sin(t*1.6f+i)*2f,0,0);
        }
    }
}
