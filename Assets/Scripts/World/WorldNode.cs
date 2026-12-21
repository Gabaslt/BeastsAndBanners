using UnityEngine;
using BeastsAndBanners.Core;
namespace BeastsAndBanners.World
{
    public sealed class WorldNode:MonoBehaviour
    {
        public WorldSite Site{get;private set;}
        Renderer pad;
        TextMesh label;
        bool selected;
        public void Initialize(WorldSite site,Renderer pad,TextMesh label)
        {Site=site;this.pad=pad;this.label=label;var box=gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,.48f,0);box.size=new Vector3(1.65f,1.3f,1.65f);}
        public void SetSelected(bool value){selected=value;}
        public void Refresh(GameState s)
        {
            bool cleared=WorldCatalog.Cleared(Site,s),locked=!WorldCatalog.Unlocked(Site,s);
            Color c=selected?new Color(.95f,.73f,.28f):cleared?new Color(.34f,.67f,.47f):locked?new Color(.34f,.38f,.39f):Site.Combat?new Color(.62f,.24f,.19f):new Color(.24f,.61f,.65f);
            if(pad!=null)pad.sharedMaterial=WorldBuilder.MaterialFor(c);
            if(label!=null){label.text=Site.Name+"\n"+(cleared?"Secured":locked?"Locked":"L"+Site.Level);label.color=selected?new Color(1,.85f,.41f):Color.white;}
        }
    }
}
