using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class ProgressResetPanel : MonoBehaviour
    {
        public Button Open, Confirm, Cancel;
        public GameObject Confirmation;
        public LocalizedLabel OpenLabel;
        bool awaitingConfirmation;

        void Awake()
        {
            Open.onClick.AddListener(Ask);
            Confirm.onClick.AddListener(Reset);
            Cancel.onClick.AddListener(Dismiss);
        }
        void OnEnable()
        {
            Dismiss();
            Open.interactable = true;
            SetLabel("reset.open");
            Open.gameObject.SetActive(GetComponentInParent<ReworkedMenuNavigation>());
        }
        void Ask()
        {
            if (!GetComponentInParent<ReworkedMenuNavigation>()) return;
            awaitingConfirmation = true;
            Confirmation.SetActive(true);
            Cancel.Select();
        }
        void Reset()
        {
            if (!awaitingConfirmation || !Confirmation.activeInHierarchy || !GetComponentInParent<ReworkedMenuNavigation>()) return;
            Dismiss();
            PlayerProfile.ResetProgress();
            SetLabel("reset.done");
            Open.interactable = false;
        }
        void Dismiss()
        {
            awaitingConfirmation = false;
            if (Confirmation) Confirmation.SetActive(false);
        }
        void OnDisable() => Dismiss();
        void SetLabel(string key)
        {
            if (!OpenLabel) return;
            OpenLabel.Key = key;
            OpenLabel.GetComponent<TMPro.TMP_Text>().text = ReworkedText.Get(key);
        }
    }
}
