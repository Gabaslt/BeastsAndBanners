using UnityEngine;
using BeastsAndBanners.World;

namespace BeastsAndBanners.Combat
{
    /// <summary>Original alpine clearing with deterministic terrain, path, edge vegetation and light.
    /// The center remains exactly level so replay actors never float above uneven ground.</summary>
    public sealed class BattleArenaVisual:MonoBehaviour
    {
        Mesh groundMesh;Material groundMaterial;Texture2D groundTexture;
        public void Build(){
            const int nx=32,nz=40;
            var points=new Vector3[(nx+1)*(nz+1)];var uv=new Vector2[points.Length];var indices=new int[nx*nz*6];
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
                int i=z*(nx+1)+x;float u=x/(float)nx,v=z/(float)nz,px=(u-.5f)*15,pz=(v-.5f)*18;
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.4f,7.2f,Mathf.Abs(px)));
                float h=edge*(.14f+Mathf.PerlinNoise(u*11,v*13)*.52f);
                points[i]=new Vector3(px,h,pz);uv[i]=new Vector2(u,v);
            }
            int k=0;
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){
                int a=z*(nx+1)+x,b=a+1,c=a+nx+1,d=c+1;
                indices[k++]=a;indices[k++]=c;indices[k++]=b;indices[k++]=b;indices[k++]=c;indices[k++]=d;
            }
            groundMesh=new Mesh{name="Frontier clearing terrain"};groundMesh.vertices=points;groundMesh.uv=uv;groundMesh.triangles=indices;groundMesh.RecalculateNormals();groundMesh.RecalculateBounds();
            var terrain=new GameObject("Textured alpine clearing");terrain.transform.SetParent(transform,false);
            terrain.AddComponent<MeshFilter>().sharedMesh=groundMesh;
            var filter=terrain.AddComponent<MeshRenderer>();filter.sharedMaterial=MakeMaterial();
            var random=new System.Random(9384);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<9;i++){
                float z=-7.6f+i*1.88f;float x=side*(5.15f+(float)random.NextDouble()*.9f);
                var tr=WorldMapView.Group(transform,"Clearing fir",new Vector3(x,.12f,z));
                tr.localRotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                if(!CityMeshVisual.TryAttach(tr,i%2==0?"PineA":"PineB",2.0f+(float)random.NextDouble()*1.15f))
                    WorldMapView.Shape(tr,PrimitiveType.Sphere,"Pine canopy",new Vector3(0,.9f,0),new Vector3(.85f,1.8f,.85f),new Color(.13f,.29f,.19f));
            }
            for(int i=0;i<18;i++){
                int side=i%2==0?-1:1;float x=side*(4.4f+.55f*(float)random.NextDouble()),z=-7+(float)random.NextDouble()*14;
                var r=WorldMapView.Group(transform,"Mossy boundary stone",new Vector3(x,.035f,z));
                r.localRotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                if(!CityMeshVisual.TryAttach(r,"MossRock",.23f+(float)random.NextDouble()*.23f))
                    WorldMapView.Shape(r,PrimitiveType.Sphere,"Stone",new Vector3(0,.15f,0),new Vector3(.65f,.3f,.5f),new Color(.35f,.37f,.34f));
            }
            for(int side=0;side<2;side++){
                var flag=WorldMapView.Group(transform,"Battle standard",new Vector3(side==0?-3.8f:3.8f,0,side==0?-5.9f:5.9f));
                Color cloth=side==0?new Color(.09f,.31f,.58f):new Color(.57f,.12f,.08f);
                WorldMapView.Shape(flag,PrimitiveType.Cylinder,"Oak standard",new Vector3(0,.86f,0),new Vector3(.055f,.86f,.055f),new Color(.34f,.20f,.08f));
                WorldMapView.Shape(flag,PrimitiveType.Cube,"Horizontal bar",new Vector3(0,1.51f,0),new Vector3(.81f,.046f,.047f),new Color(.56f,.37f,.10f));
                WorldMapView.Shape(flag,PrimitiveType.Cube,"Faction cloth",new Vector3(0,1.19f,0),new Vector3(.72f,.64f,.035f),cloth);
                WorldMapView.Shape(flag,PrimitiveType.Cube,"Golden crest",new Vector3(0,1.20f,-.027f),new Vector3(.145f,.145f,.018f),new Color(.83f,.59f,.22f)).transform.localRotation=Quaternion.Euler(0,0,45);
                flag.localRotation=Quaternion.Euler(0,side==0?28:208,0);
            }
            var sun=new GameObject("Warm highland sun").AddComponent<Light>();sun.transform.SetParent(transform,false);sun.type=LightType.Directional;sun.color=new Color(1,.85f,.67f);sun.intensity=1.48f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(47,-32,0);
            var fill=new GameObject("Cool forest fill").AddComponent<Light>();fill.transform.SetParent(transform,false);fill.type=LightType.Directional;fill.color=new Color(.60f,.78f,1);fill.intensity=.42f;fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(30,136,0);
        }
        Material MakeMaterial(){
            const int size=256;groundTexture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            groundTexture.name="Original procedural meadow albedo";groundTexture.wrapMode=TextureWrapMode.Clamp;groundTexture.filterMode=FilterMode.Trilinear;
            var colors=new Color32[size*size];
            Color dark=new Color(.15f,.24f,.12f),light=new Color(.39f,.46f,.235f),earthDark=new Color(.30f,.22f,.12f),earthLight=new Color(.50f,.41f,.26f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=x/(float)(size-1),v=y/(float)(size-1),px=(u-.5f)*15,pz=(v-.5f)*18;
                float pattern=Mathf.PerlinNoise(u*17+8,v*17+3),fine=Mathf.PerlinNoise(u*96,v*96),grain=Mathf.PerlinNoise(u*220+13,v*220+9);
                Color grass=Color.Lerp(dark,light,.15f+.85f*pattern)*(.82f+fine*.28f);
                Color dirt=Color.Lerp(earthDark,earthLight,.2f+.8f*pattern)*(.86f+grain*.22f);
                float pathCenter=Mathf.Sin(pz*.24f)*.32f;float width=1.15f+.38f*Mathf.PerlinNoise(v*8,1.8f);
                float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(width-.25f,width+.35f,Mathf.Abs(px-pathCenter)+fine*.22f));
                float clearing=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,3.9f,Mathf.Abs(px))))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.2f,6.5f,Mathf.Abs(pz))))*.36f;
                var c=Color.Lerp(grass,dirt,Mathf.Clamp01(path*.75f+clearing));c.a=1;colors[y*size+x]=c;
            }
            groundTexture.SetPixels32(colors);groundTexture.Apply(true,true);
            var template=Resources.Load<Material>("RuntimeVillageMaterial");groundMaterial=template!=null?new Material(template):new Material(Shader.Find("Standard"));
            groundMaterial.name="Battle ground";groundMaterial.color=Color.white;groundMaterial.mainTexture=groundTexture;
            if(groundMaterial.HasProperty("_Glossiness"))groundMaterial.SetFloat("_Glossiness",.05f);return groundMaterial;
        }
        void OnDestroy(){if(groundMesh!=null)Destroy(groundMesh);if(groundMaterial!=null)Destroy(groundMaterial);if(groundTexture!=null)Destroy(groundTexture);}
    }
}
