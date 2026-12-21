using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace BeastsAndBanners.World
{
    public sealed class TownCamera:MonoBehaviour
    {
        public event Action<Vector2> Tapped;
        Camera cam;Vector3 origin;float previousDistance;bool pinching,gestureBlocked,dragging,tracking;Vector2 start;
        float panLimit=4,minZoom=4.8f,maxZoom=12;
        void Awake(){cam=GetComponent<Camera>();origin=transform.position;}
        public void Configure(Vector3 position,Quaternion rotation,float zoom,float limit,float min,float max)
        {transform.SetPositionAndRotation(position,rotation);cam.orthographicSize=zoom;origin=position;panLimit=limit;minZoom=min;maxZoom=max;pinching=false;tracking=false;}
        bool Blocked(int finger)=>EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject(finger);
        void Update(){
            if(cam==null)return;
            if(Input.touchCount==2){
                Touch a=Input.GetTouch(0),b=Input.GetTouch(1);
                tracking=false;dragging=true;
                if(Blocked(a.fingerId)||Blocked(b.fingerId)){pinching=false;return;}
                float d=Vector2.Distance(a.position,b.position);
                if(pinching)cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-(d-previousDistance)*.016f,minZoom,maxZoom);
                previousDistance=d;pinching=true;return;
            }
            pinching=false;
            if(Input.touchCount==1){
                Touch t=Input.GetTouch(0);
                if(t.phase==TouchPhase.Began){tracking=true;dragging=false;start=t.position;gestureBlocked=Blocked(t.fingerId);}
                if(tracking&&!gestureBlocked){
                    if(Vector2.Distance(start,t.position)>14)dragging=true;
                    if(dragging&&t.phase==TouchPhase.Moved)Move(t.deltaPosition);
                    if(t.phase==TouchPhase.Ended&&!dragging&&!Blocked(t.fingerId))Tapped?.Invoke(t.position);
                }
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)tracking=false;
                return;
            }
#if UNITY_EDITOR || UNITY_STANDALONE
            if(Input.GetMouseButtonDown(0)){tracking=true;dragging=false;start=Input.mousePosition;gestureBlocked=Blocked(-1);}
            if(Input.GetMouseButton(0)&&tracking&&!gestureBlocked){
                if(Vector2.Distance(start,(Vector2)Input.mousePosition)>14)dragging=true;
                if(dragging)Move(new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"))*12);
            }
            if(Input.GetMouseButtonUp(0)){if(tracking&&!gestureBlocked&&!dragging&&!Blocked(-1))Tapped?.Invoke(Input.mousePosition);tracking=false;}
            if(!Blocked(-1))cam.orthographicSize=Mathf.Clamp(cam.orthographicSize-Input.mouseScrollDelta.y*.55f,minZoom,maxZoom);
#endif
        }
        void Move(Vector2 delta){
            Vector3 right=transform.right;right.y=0;right.Normalize();Vector3 ahead=transform.forward;ahead.y=0;ahead.Normalize();
            float scale=cam.orthographicSize*2/Mathf.Max(1,Screen.height);
            var next=transform.position-(right*delta.x+ahead*delta.y)*scale;
            next.x=Mathf.Clamp(next.x,origin.x-panLimit,origin.x+panLimit);next.z=Mathf.Clamp(next.z,origin.z-panLimit,origin.z+panLimit);transform.position=next;
        }
    }
}
