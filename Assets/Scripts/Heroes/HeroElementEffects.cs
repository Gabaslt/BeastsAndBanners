using System.Collections.Generic;
using UnityEngine;
namespace BeastsAndBanners.Heroes
{
    /// <summary>Lightweight original magic geometry. No ParticleSystem dependency and no
    /// gameplay mutations; effects follow the chosen element and increase by rank.</summary>
    public sealed class HeroElementEffects:MonoBehaviour
    {
        int rank,element;Transform sword;Transform fxRoot;
        readonly List<Transform> motes=new List<Transform>(),ribbons=new List<Transform>();readonly List<Mesh> ribbonMeshes=new List<Mesh>();static Mesh shard;
        public void Initialize(int stars,int element,Transform sword){
            rank=stars;this.element=element;this.sword=sword;
            fxRoot=new GameObject("Element magic").transform;fxRoot.SetParent(transform,false);
            int count=4+rank*2;
            for(int i=0;i<count;i++){
                var go=new GameObject("Element mote "+i,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(fxRoot,false);
                go.GetComponent<MeshFilter>().sharedMesh=Shard();go.GetComponent<Renderer>().sharedMaterial=WolfMeshVisual.EffectMaterial(element,i%3==0);motes.Add(go.transform);
            }
            if(element==0||element==3){
                int arcs=rank<3?1:rank<5?2:3;
                for(int i=0;i<arcs;i++){
                    var go=new GameObject("Magic spiral "+i,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(fxRoot,false);
                    var ribbon=Ribbon(element==0?1.15f:1.75f,.018f+rank*.006f);ribbonMeshes.Add(ribbon);go.GetComponent<MeshFilter>().sharedMesh=ribbon;
                    go.GetComponent<Renderer>().sharedMaterial=WolfMeshVisual.EffectMaterial(element,i%2==1);ribbons.Add(go.transform);
                }
            }
        }
        void Update(){
            if(fxRoot==null)return;float t=Time.time;
            Vector3 blade=sword==null?new Vector3(-.65f,.69f,.08f):transform.InverseTransformPoint(sword.position)+new Vector3(-.14f,-.33f,0);
            for(int i=0;i<motes.Count;i++){
                var m=motes[i];float phase=i/(float)motes.Count*Mathf.PI*2,tau=t*(1.1f+rank*.11f)+phase;
                Vector3 pos;float size=(.026f+.005f*rank)*(0.7f+.3f*Mathf.Sin(t*2+i));
                switch(element){
                    case 0:pos=blade+new Vector3(Mathf.Cos(tau)*.18f,Mathf.Sin(tau*1.1f)*.27f,Mathf.Sin(tau)*.15f);m.localScale=new Vector3(size*.75f,size*1.9f,size*.75f);break;
                    case 1:
                        float f=Mathf.Repeat(t*.69f+i*.179f,1);pos=blade+new Vector3(Mathf.Sin(tau)*(.07f+.16f*f),-.28f+f*.75f,Mathf.Cos(tau)*.13f);
                        size*=Mathf.Sin(f*Mathf.PI);m.localScale=new Vector3(size,size*2.8f,size);break;
                    case 2:
                        float radius=.46f+rank*.055f;pos=new Vector3(Mathf.Cos(tau)*radius,.10f+Mathf.Sin(tau*2+i)*.06f+((i%3)*.18f),Mathf.Sin(tau)*radius);
                        m.localScale=new Vector3(size*1.8f,size*1.45f,size*1.5f);break;
                    default:
                        pos=new Vector3(Mathf.Cos(tau)*(.43f+rank*.045f),.78f+(i%3)*.24f+Mathf.Sin(tau)*.15f,Mathf.Sin(tau)*(.43f+rank*.04f));
                        m.localScale=new Vector3(size*.75f,size*1.6f,size*.70f);break;
                }
                m.localPosition=pos;m.localRotation=Quaternion.Euler(t*67+i*31,t*95+i*27,t*43+i*21);
            }
            for(int i=0;i<ribbons.Count;i++){
                var rb=ribbons[i];float phi=t*(element==0?72:46)+i*135;rb.localPosition=element==0?blade+Vector3.up*(i*.13f-.12f):new Vector3(0,.66f+i*.27f,0);
                float rad=element==0?.24f+i*.07f:.50f+i*.085f;rb.localScale=new Vector3(rad,1,rad);
                rb.localRotation=Quaternion.Euler(element==0?28+i*19:11+i*9,phi,element==0?37:16);
            }
        }
        static Mesh Shard(){
            if(shard!=null)return shard;
            shard=new Mesh{name="Element mote mesh"};shard.vertices=new[]{Vector3.up,Vector3.down,Vector3.right,Vector3.forward,Vector3.left,Vector3.back};
            shard.triangles=new[]{0,3,2,0,4,3,0,5,4,0,2,5,1,2,3,1,3,4,1,4,5,1,5,2};shard.RecalculateNormals();shard.RecalculateBounds();return shard;
        }
        static Mesh Ribbon(float turn,float width){
            const int n=28;var vertices=new Vector3[(n+1)*2];var tris=new int[n*12];
            for(int i=0;i<=n;i++){
                float t=i/(float)n,a=t*turn*Mathf.PI*2,w=width*Mathf.Sin(t*Mathf.PI);float y=(t-.5f)*.16f;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));vertices[i*2]=radial*(1-w)+Vector3.up*y;vertices[i*2+1]=radial*(1+w)+Vector3.up*y;
            }
            for(int i=0;i<n;i++){int a=i*2,b=a+1,c=a+2,d=a+3,j=i*12;tris[j]=a;tris[j+1]=c;tris[j+2]=b;tris[j+3]=b;tris[j+4]=c;tris[j+5]=d;
                tris[j+6]=b;tris[j+7]=c;tris[j+8]=a;tris[j+9]=d;tris[j+10]=c;tris[j+11]=b;}
            var mesh=new Mesh{name="Elemental spiral"};mesh.vertices=vertices;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void OnDestroy(){foreach(var mesh in ribbonMeshes)if(mesh!=null)Destroy(mesh);}
    }
}
