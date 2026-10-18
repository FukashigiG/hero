using Cysharp.Threading.Tasks;
using System;
using Unity.Cinemachine;
using UnityEngine;
using UniRx;

public class PlayerContext : MonoBehaviour
{
    [SerializeField] CinemachineCamera cinemachineCamera;

    [SerializeField] EnemyAttackWarning enemyAttackWarn;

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

        controlTarget = partyMembers[0];
        controlTarget.BeControled();

        PlayerUIElementManager.Instance.Initialize(this);

        Initialize();
    }

    public void Initialize()
    {
        // ここでパーティーメンバーを受け取る？

        EnemyCharaCtrler.OnAction.Subscribe(x => EnemyAttackWarning(x.actor, x.action, x.dir)).AddTo(this);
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

    void EnemyAttackWarning(MobContext enemycxt, ActionBase action, Vector3 dir)
    {
        EnemyAttackWarning W = Instantiate(enemyAttackWarn, enemycxt.transform.position, Quaternion.identity);

        W.Initialize(enemycxt, 1, dir);
    }
}
