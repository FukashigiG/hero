using TMPro;
using UnityEngine;

[RequireComponent (typeof(TextMeshProUGUI))]
public class DamageText : MonoBehaviour
{
    [SerializeField] RectTransform rect;
    [SerializeField] TextMeshProUGUI txt;

    // ダメージと見分けるため、回復のときだけ文字色を変える
    [SerializeField] Color healColor = Color.green;

    // 味方が受けたダメージ（プレハブの文字色）と見分けるため、敵側の被ダメージは色を変える
    [SerializeField] Color enemyDamageColor = new Color(1f, 0.55f, 0f);

    // 連続で表示されたときに文字が重なって読めなくなるのを防ぐための、表示位置のずれ幅（上下左右それぞれの最大値）
    [SerializeField] Vector2 randomOffsetRange = new Vector2(60f, 40f);

    public void Initialize(int damagePoint, Vector3 screenVec, bool isMiss = false)
    {
        txt.text = isMiss ? "Miss": damagePoint.ToString();

        rect.position = screenVec;
        rect.anchoredPosition += GetRandomOffset();

        Destroy(this.gameObject, 1f);
    }

    Vector2 GetRandomOffset()
    {
        return new Vector2
        (
            Random.Range(-randomOffsetRange.x, randomOffsetRange.x),
            Random.Range(-randomOffsetRange.y, randomOffsetRange.y)
        );
    }

    /// <summary>
    /// ボスなど敵側が受けたダメージとして表示する
    /// </summary>
    public void InitializeEnemyDamage(int damagePoint, Vector3 screenVec)
    {
        txt.color = enemyDamageColor;

        Initialize(damagePoint, screenVec);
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
