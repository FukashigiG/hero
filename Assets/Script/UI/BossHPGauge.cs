using UniRx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ボスの HP ゲージ。ボスが出現するまでは隠しておき、出現と同時に表示する
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class BossHPGauge : MonoBehaviour
{
    private const float VisibleAlpha = 1f;
    private const float HiddenAlpha = 0f;

    [SerializeField] private GameManager _gameManager;
    [SerializeField] private Image _gauge;

    // ボスが入れ替わったときに、前のボスの HP の購読が残らないようにする
    private readonly SerialDisposable _hpSubscription = new();

    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        _hpSubscription.AddTo(this);

        // SetActive(false) で隠すと自身の Start が呼ばれず出現を購読できないため、透明度で隠す
        _canvasGroup.alpha = HiddenAlpha;
    }

    private void Start()
    {
        if (_gameManager == null || _gauge == null)
        {
            Debug.LogError("BossHPGauge: _gameManager または _gauge が設定されていません");
            return;
        }

        // 購読時に現在の値も届くため、GameManager の Start が先に実行されてボスが出現済みでも表示される
        _gameManager.Boss.Subscribe(OnBossChanged).AddTo(this);
    }

    private void OnBossChanged(MobContext boss)
    {
        if (boss == null)
        {
            _hpSubscription.Disposable = null;
            _canvasGroup.alpha = HiddenAlpha;
            return;
        }

        MobStatus status = boss._status;
        _hpSubscription.Disposable = status.HP.Subscribe(hp => SetGauge(hp, status.maxHP));
        _canvasGroup.alpha = VisibleAlpha;
    }

    private void SetGauge(int currentHp, int maxHp)
    {
        _gauge.fillAmount = (float)currentHp / maxHp;
    }
}
