using TMPro;
using UnityEngine;

public class VersionSinh : MonoBehaviour
{
    void Start()
    {
       GetComponent<TextMeshProUGUI>().text = Application.version;
    }

}
