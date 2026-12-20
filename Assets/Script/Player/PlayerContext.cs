using Cysharp.Threading.Tasks;
using System;
using Unity.Cinemachine;
using UnityEngine;
using UniRx;

public class PlayerContext : MonoBehaviour
{
    [SerializeField] CinemachineCamera cinemachineCamera;

    [SerializeField] DamageWarning enemyAttackWarn;

    // 味方の状況観測にボスを教えるために参照する
    [SerializeField] GameManager gameManager;

    /// <summary>
    /// 出現中のボス。出現前は Value が null
    /// </summary>
    public IReadOnlyReactiveProperty<MobContext> boss => gameManager.Boss;

    public PlayerCtrler playerCtrler {  get; private set; }
    public PlayerGadget playerGadget {  get; private set; }

    public PlayerCharaCtrler[] partyMembers;

    public PlayerCharaCtrler controlTarget {  get; private set; }

    public static PlayerContext Instance;

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    private void Start()
    {
        // 味方の初期化（状況観測の作成）でボスの参照を使うため、設定漏れを先に知らせる
        if (gameManager == null)
        {
            Debug.LogError("PlayerContext: gameManager が設定されていません");
            return;
        }

        playerCtrler = GetComponent<PlayerCtrler>();
        playerGadget = GetComponent<PlayerGadget>();

        foreach(var chara in partyMembers)
        {
            CharaData charaData = CharaDataReader.Instance.GetCharaData(chara.CharaID);
            if (charaData == null)
            {
                Debug.LogError($"PlayerContext: {chara.gameObject.name} のキャラID {chara.CharaID} が CharaData.csv に見つかりません");
                continue;
            }

            chara.GetComponent<MobContext>().Initialize(charaData.CreateBattleCharaData());
        }

        controlTarget = partyMembers[0];
        controlTarget.BeControled(playerCtrler.CommandSource);

        PlayerUIElementManager.Instance.Initialize(this);

        Initialize();
    }

    public void Initialize()
    {
        // ここでパーティーメンバーを受け取る？
        
        // 現在は敵の行動に対して購読しているが、これを、自身に危害を与えるあらゆるものに対して警告を出せるようにしたい
        //EnemyCharaCtrler.OnAction.Subscribe(x => EnemyAttackWarning(x.actor, x.action, x.dir)).AddTo(this);

        MessageBroker.Default.Receive<DamageWarningMessage>().Subscribe(message => DamageWarning(message)).AddTo(this);
    }

    public void ChangeCtrlTarget()
    {
        controlTarget.ReleasedByControl();

        int index = Array.IndexOf(partyMembers, controlTarget);

        if(index == partyMembers.Length - 1)
        {
            index = 0;
        }
        else
        {
            index++;
        }

        controlTarget = partyMembers[index];

        controlTarget.BeControled(playerCtrler.CommandSource);

        cinemachineCamera.Follow = controlTarget.transform;

        Debug.Log("ChangeCtrl:" + controlTarget.gameObject.name);
    }

    void DamageWarning(DamageWarningMessage message)
    {
        DamageWarning W = Instantiate(enemyAttackWarn);

        W.Initialize(message);
    }
}
