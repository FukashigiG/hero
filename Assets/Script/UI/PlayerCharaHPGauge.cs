using UnityEngine;
using UniRx;
using UnityEngine.UI;

public class PlayerCharaHPGauge : MonoBehaviour
{
    [SerializeField] Image gauge;

    MobStatus monitorTarget;

    public void Initialize(MobStatus pc)
    {
        monitorTarget = pc;

        monitorTarget.HP.Subscribe(x => SetGauge(x)).AddTo(this);
    }

    void SetGauge(int currentValue)
    {
        float rate = (float) currentValue / (float) monitorTarget.maxHP;

        gauge.fillAmount = rate;

        Debug.Log(rate);
    }
}
