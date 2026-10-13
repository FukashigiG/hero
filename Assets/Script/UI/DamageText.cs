using TMPro;
using UnityEngine;

[RequireComponent (typeof(TextMeshProUGUI))]
public class DamageText : MonoBehaviour
{
    [SerializeField] RectTransform rect;
    [SerializeField] TextMeshProUGUI txt;

    public void Initialize(int damagePoint, Vector3 screenVec)
    {
        txt.text = damagePoint.ToString();

        rect.position = screenVec;

        Destroy(this.gameObject, 1f);
    }
}
