using UnityEngine;
using UnityEngine.UI;

public class PlayerCharaActionViewer : MonoBehaviour
{
    [SerializeField] Image icon_A;
    [SerializeField] Image icon_B;
    [SerializeField] Image icon_X;
    [SerializeField] Image icon_Y;

    // 技が使えるときの色
    [SerializeField] Color readyColor = Color.red;
    // 技が使えない（待ち）ときの色
    [SerializeField] Color waitingColor = Color.gray;

    public void Initialize()
    {

    }

    private void Update()
    {
        if(PlayerContext.Instance.controlTarget == null) return;

        // この部分は通知を受け取るでもええかもね
        MobCtrler target = PlayerContext.Instance.controlTarget;

        // 各技のゲージと色の更新はポーリング監視することに
        UpdateIcon(icon_A, target.actions[0]);
        UpdateIcon(icon_B, target.actions[1]);
        UpdateIcon(icon_X, target.actions[2]);
        UpdateIcon(icon_Y, target.actions[3]);
    }

    void UpdateIcon(Image icon, MobCtrler.ActionControl action)
    {
        icon.fillAmount = action.CT_Rate;
        icon.color = action.isReady ? readyColor : waitingColor;
    }
}
