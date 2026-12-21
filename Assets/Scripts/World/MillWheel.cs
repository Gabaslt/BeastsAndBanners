using UnityEngine;
namespace BeastsAndBanners.World
{
    public sealed class MillWheel : MonoBehaviour
    {
        private void Update() { transform.Rotate(Vector3.right, 28f * Time.deltaTime, Space.Self); }
    }
}
