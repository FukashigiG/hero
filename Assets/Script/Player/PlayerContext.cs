using Cysharp.Threading.Tasks;
using System;
using Unity.Cinemachine;
using UnityEngine;
using UniRx;

public class PlayerContext : MonoBehaviour
{
    [SerializeField] CinemachineCamera cinemachineCamera;

    [SerializeField] DamageWarning enemyAttackWarn;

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
        foreach(var chara in partyMembers)
        {
            var data = new BattleCharaData(100, 10, 10);

            chara.GetComponent<MobContext>().Initialize(data);
        }

        playerCtrler = GetComponent<PlayerCtrler>();
        playerGadget = GetComponent<PlayerGadget>();

        controlTarget = partyMembers[0];
        controlTarget.BeControled();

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

        controlTarget.BeControled();

        cinemachineCamera.Follow = controlTarget.transform;

        Debug.Log("ChangeCtrl:" + controlTarget.gameObject.name);
    }

    void DamageWarning(DamageWarningMessage message)
    {
        DamageWarning W = Instantiate(enemyAttackWarn);

        W.Initialize(message);
    }
}
