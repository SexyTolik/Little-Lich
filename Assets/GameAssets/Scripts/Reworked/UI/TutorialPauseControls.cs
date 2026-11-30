using UnityEngine;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
    public sealed class TutorialPauseControls : MonoBehaviour
    {
        public Button Retry,Skip;
        ArenaSession session;
        void Start(){session=GetComponentInParent<ArenaHud>().Session;Retry.onClick.AddListener(()=>session.Tutorial?.RestartLesson());Skip.onClick.AddListener(()=>session.Tutorial?.Skip());}
        void OnEnable(){var hud=GetComponentInParent<ArenaHud>();if(!session&&hud)session=hud.Session;if(session){Retry.gameObject.SetActive(session.Training);Skip.gameObject.SetActive(session.Training);if(hud.PauseRestart)hud.PauseRestart.gameObject.SetActive(!session.Training);if(hud.EndRun)hud.EndRun.gameObject.SetActive(!session.Training);}}
    }
}
