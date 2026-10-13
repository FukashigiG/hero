using UnityEngine;
using UnityEngine.UI;

public class PlayerCharaActionViewer : MonoBehaviour
{
    [SerializeField] Image icon_A;
    [SerializeField] Image icon_B;
    [SerializeField] Image icon_X;
    [SerializeField] Image icon_Y;

    public void Initialize()
    {

    }

    private void Update()
    {
        if(PlayerContext.Instance.controlTarget == null) return;

        // この部分は通知を受け取るでもええかもね
        MobCtrler target = PlayerContext.Instance.controlTarget;

        // 各技のゲージ更新はポーリング監視することに
        icon_A.fillAmount = target.actions[0].CT_Rate;
        icon_B.fillAmount = target.actions[1].CT_Rate;
        icon_X.fillAmount = target.actions[2].CT_Rate;
        icon_Y.fillAmount = target.actions[3].CT_Rate;
    }
}
