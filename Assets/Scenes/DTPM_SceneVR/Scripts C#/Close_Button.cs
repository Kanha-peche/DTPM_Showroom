using UnityEngine;
using UnityEngine.UI;

public class Close_Button : MonoBehaviour
{
    public Button closeButton;

    private void Start()
    {
        closeButton.onClick.AddListener(() => Destroy(gameObject));
    }
}
