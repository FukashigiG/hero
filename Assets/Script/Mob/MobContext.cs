using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class MobContext : MonoBehaviour
{
    public CharacterController _characterController => cc;
    CharacterController cc;

    public Collider _collider => cl;
    Collider cl;

    public Animator _animator => am;
    [SerializeField] Animator am;

    public AnimEventer _animEventer => ae;
    [SerializeField] AnimEventer ae;

    public MobStatus _status => st;
    MobStatus st;

    public MobCtrler _mobCtrler => mc;
    MobCtrler mc;

    public NavMeshAgent _navMeshAgent => nma;
    NavMeshAgent nma;

    public Transform _body => body;
    [SerializeField] Transform body;

    // 仮
    // 攻撃当たり判定の際などに必要
    public bool isPlayerSide = true;

    // 各モブがターゲットを持つようにする
    public MobContext targetEnemy;

    private void Awake()
    {
        OnInitialize();
    }

    void OnInitialize()
    {
        cc = GetComponent<CharacterController>();
        nma = GetComponent<NavMeshAgent>();
        cl = GetComponent<Collider>();
        st = GetComponent<MobStatus>();
        mc = GetComponent<MobCtrler>();
    }
}
