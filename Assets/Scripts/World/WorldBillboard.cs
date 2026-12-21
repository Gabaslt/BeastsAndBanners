using UnityEngine;
namespace BeastsAndBanners.World
{
    public sealed class WorldBillboard:MonoBehaviour
    {
        void LateUpdate(){var c=Camera.main;if(c!=null)transform.rotation=c.transform.rotation;}
    }
}
