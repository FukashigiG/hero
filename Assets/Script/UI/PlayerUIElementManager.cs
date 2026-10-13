using UnityEngine;

public class PlayerUIElementManager : MonoBehaviour
{
    [SerializeField] PlayerCharaHPGauge hpGauge;
    [SerializeField] PlayerCharaActionViewer actionViewer;

    public static PlayerUIElementManager Instance { get; private set; }

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);

            return;
        }
    }

    public void Initialize(PlayerContext player)
    {
        hpGauge.Initialize(player.controlTarget.context._status);

        actionViewer.Initialize();
    }
}
