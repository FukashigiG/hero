using UnityEngine;
using UniRx;

public class DamageTextGen : MonoBehaviour
{
    [SerializeField] DamageText txtPrefab;
    [SerializeField] RectTransform _canvas;

    public static DamageTextGen Instance;

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this.gameObject);
            return;
        }
    }

    private void Start()
    {
        MobStatus.onDamage.Subscribe(x => GenerateDmgTxt(x.point, x.context)).AddTo(this);
        MobStatus.onAvoid.Subscribe(x => GenerateMissTxt(x)).AddTo(this);
        MobStatus.onHeal.Subscribe(x => GenerateHealTxt(x.point, x.context)).AddTo(this);
    }

    void GenerateDmgTxt(int damageAmount, MobContext damagedMob)
    {
        Vector3 worldPos = damagedMob.transform.position + Vector3.up * 0.9f;
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        //RectTransformUtility.ScreenPointToLocalPointInRectangle
        //(
        //    _canvas, screenPos, null, out Vector2 uiPos
        //);

        DamageText txt = Instantiate(txtPrefab, _canvas);

        if (damagedMob.isPlayerSide)
        {
            txt.Initialize(damageAmount, screenPos);
        }
        else
        {
            txt.InitializeEnemyDamage(damageAmount, screenPos);
        }
    }

    void GenerateMissTxt(MobContext damagedMob)
    {
        Vector3 worldPos = damagedMob.transform.position + Vector3.up * 0.9f;
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        //RectTransformUtility.ScreenPointToLocalPointInRectangle
        //(
        //    _canvas, screenPos, null, out Vector2 uiPos
        //);

        DamageText txt = Instantiate(txtPrefab, _canvas);

        txt.Initialize(0, screenPos, isMiss:true);
    }

    void GenerateHealTxt(int healAmount, MobContext healedMob)
    {
        Vector3 worldPos = healedMob.transform.position + Vector3.up * 0.9f;
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

        DamageText txt = Instantiate(txtPrefab, _canvas);

        txt.InitializeHeal(healAmount, screenPos);
    }
}
