using TMPro;
using UnityEngine;

[RequireComponent (typeof(TextMeshProUGUI))]
public class DamageText : MonoBehaviour
{
    [SerializeField] RectTransform rect;
    [SerializeField] TextMeshProUGUI txt;

    // ダメージと見分けるため、回復のときだけ文字色を変える
    [SerializeField] Color healColor = Color.green;

    public void Initialize(int damagePoint, Vector3 screenVec, bool isMiss = false)
    {
        txt.text = isMiss ? "Miss": damagePoint.ToString();

        rect.position = screenVec;

        Destroy(this.gameObject, 1f);
    }

    /// <summary>
    /// 回復量として表示する
    /// </summary>
    public void InitializeHeal(int healPoint, Vector3 screenVec)
    {
        txt.color = healColor;

        Initialize(healPoint, screenVec);
    }
}
