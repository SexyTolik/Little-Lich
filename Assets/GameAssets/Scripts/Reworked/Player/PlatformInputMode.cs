using System.Runtime.InteropServices;
using UnityEngine;

namespace LittleLich.Reworked
{
    static class PlatformInputMode
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern int LittleLich_IsMobileBrowser();
#endif
        public static bool TouchByDefault
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return LittleLich_IsMobileBrowser() != 0;
#else
                return Application.isMobilePlatform;
#endif
            }
        }
    }
}
