using PrimeTween;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class ArenaCamera : MonoBehaviour
    {
        public Transform Target;
        Vector2 follow;
        bool initialized;
        float shake;
        Tween shakeTween;
        public static bool ShakeEnabled
        {
            get=>PlayerPrefs.GetInt("LittleLich.CameraShake",0)==1;
            set{PlayerPrefs.SetInt("LittleLich.CameraShake",value?1:0);PlayerPrefs.Save();}
        }
        void Awake()
        {
            var camera=GetComponent<Camera>();camera.allowMSAA=false;camera.allowHDR=false;
        }

        public void Impact(float strength)
        {
            if (!ShakeEnabled || strength <= 0 || (shakeTween.isAlive && shake > strength)) return;
            if (shakeTween.isAlive) shakeTween.Stop();
            shake = strength;
            shakeTween = Tween.Custom(this, strength, 0f, .21f, (camera, value) => camera.shake = value,
                Ease.OutQuad, useUnscaledTime: true);
        }

        void LateUpdate()
        {
            if(!Target) return;
            Vector2 target = Target.position;
            if (!initialized || (target - follow).sqrMagnitude > 9)
            {
                follow = target;
                initialized = true;
            }
            else follow = target;
            float time = Time.unscaledTime * 95;
            Vector2 position = follow + shake * new Vector2(Mathf.Sin(time), Mathf.Sin(time * .73f + 1));
            transform.position = new Vector3(position.x,position.y,-10);
        }

        void OnDisable()
        {
            if (shakeTween.isAlive) shakeTween.Stop();
            shake = 0;
            initialized = false;
        }
    }
}
