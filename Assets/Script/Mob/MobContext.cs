using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MobCtrler))]
[RequireComponent(typeof(MobStatus))]

public class MobContext : MonoBehaviour
{
    public Transform _body => body;
    [SerializeField] Transform body;

    public CharacterController _characterController => cc;
    CharacterController cc;

    public Collider _collider => cl;
    Collider cl;

    public MobStatus _status => st;
    MobStatus st;

    public MobCtrler _mobCtrler => mc;
    MobCtrler mc;

    public NavMeshAgent _navMeshAgent => nma;
    NavMeshAgent nma;


    public Animator _animator => am;
    [SerializeField] Animator am;

    public AnimEventer _animEventer => me;
    [SerializeField] AnimEventer me;

    public RendererEventer _rendererEventer => re;
    [SerializeField] RendererEventer re;

    public BattleCharaData charaData {  get; private set; }

    // 仮
    // 攻撃当たり判定の際などに必要
    public bool isPlayerSide = true;

    // 各モブがターゲットを持つようにする
    public MobContext targetEnemy;

    private void Awake()
    {
        cc = GetComponent<CharacterController>();
        nma = GetComponent<NavMeshAgent>();
        cl = GetComponent<Collider>();

        st = GetComponent<MobStatus>();
        mc = GetComponent<MobCtrler>();
    }

    private void Start()
    {
        BattleCharaData x = new BattleCharaData();

        Initialize(x);
    }

    public void Initialize(BattleCharaData _charaData)
    {
        charaData = _charaData;

        st.Initialize(this);
        mc.Initialize(this);
    }
}
