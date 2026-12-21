using UnityEngine;
namespace BeastsAndBanners.World
{
    /// <summary>Persistent, visible architecture tiers reflecting actual completed building levels.
    /// Only rebuilds decorative geometry at tier boundaries.</summary>
    public sealed class BuildingEvolutionVisual:MonoBehaviour
    {
        int current=-1;string id;Transform decorations;
        Vector3 baseScale;Bounds originalBounds;
        public void Initialize(string building){
            id=building;baseScale=transform.localScale;
            if(!CityMeshVisual.BoundsLocal(transform,transform,out originalBounds))originalBounds=new Bounds(new Vector3(0,1.1f,0),new Vector3(2,2.2f,1.6f));
        }
        public static int Tier(int level)=>level>=22?6:level>=16?5:level>=11?4:level>=7?3:level>=4?2:level>=2?1:0;
        public void SetLevel(int level){
            int tier=Tier(level);if(tier==current)return;current=tier;
            if(decorations!=null){decorations.gameObject.SetActive(false);Destroy(decorations.gameObject);}
            transform.localScale=baseScale*(1+Mathf.Min(5,tier)*.022f);
            if(tier==0)return;
            decorations=new GameObject("Level architecture tier "+tier).transform;decorations.SetParent(transform,false);
            float width=originalBounds.extents.x,depth=originalBounds.extents.z,front=originalBounds.min.z-.08f;
            float roofHeight=id=="Town Hall"?originalBounds.max.y*.65f:Mathf.Min(originalBounds.max.y*.65f,1.47f);
            // Bronze lanterns installed on every upgraded building.
            for(int i=-1;i<=1;i+=2){
                Color trim=new Color(.70f,.45f,.15f);
                var pole=Part("Lamp post",new Vector3(i*width*.69f,.34f,front),new Vector3(.075f,.67f,.075f),CityMeshVisual.MaterialFor("Oak"));
                Part("Lamp cap",new Vector3(i*width*.69f,.72f,front),new Vector3(.19f,.07f,.19f),CityMeshVisual.MaterialFor("Bronze"));
                Part("Lantern glass",new Vector3(i*width*.69f,.61f,front),new Vector3(.14f,.20f,.14f),CityMeshVisual.MaterialFor("WindowGlow"));
                if(tier>=2){
                    Part("Stone reinforcement",new Vector3(i*width*.88f,.24f,front+.13f),new Vector3(.24f,.48f,.27f),CityMeshVisual.MaterialFor("StonePale"));
                    Part("Stone cornice",new Vector3(i*width*.88f,.50f,front+.13f),new Vector3(.29f,.07f,.30f),CityMeshVisual.MaterialFor("StoneDark"));
                }
                if(tier>=3){
                    float y=Mathf.Max(.78f,roofHeight);
                    Part("Rank banner",new Vector3(i*width*.61f,y,front+.055f),new Vector3(.22f,.44f,.032f),CityMeshVisual.MaterialFor("BannerBlue"));
                    Part("Banner gold trim",new Vector3(i*width*.61f,y-.205f,front+.038f),new Vector3(.22f,.040f,.040f),CityMeshVisual.MaterialFor("Gold"));
                }
                if(tier>=4){
                    var gem=Part("Rank crystal",new Vector3(i*width*.77f,Mathf.Max(.90f,roofHeight*.82f),front+.11f),Vector3.one*.105f,CityMeshVisual.MaterialFor("AccentGem"));
                    gem.localRotation=Quaternion.Euler(0,0,45);
                }
                if(tier>=5){
                    Part("Gold reinforced beam",new Vector3(i*width*.83f,.91f,front+.12f),new Vector3(.070f,.62f,.075f),CityMeshVisual.MaterialFor("Bronze"));
                }
                if(tier>=6){
                    var crest=Part("Master rank finial",new Vector3(i*width*.91f,1.17f,front+.10f),new Vector3(.16f,.16f,.16f),CityMeshVisual.MaterialFor("Gold"));crest.localRotation=Quaternion.Euler(45,45,0);
                }
            }
        }
        Transform Part(string name,Vector3 pos,Vector3 scale,Material mat){
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(decorations,false);o.transform.localPosition=pos;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=mat;var c=o.GetComponent<Collider>();if(c!=null)Destroy(c);return o.transform;
        }
    }
}
