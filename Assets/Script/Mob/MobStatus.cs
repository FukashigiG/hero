using UnityEngine;

public class MobStatus : MonoBehaviour
{
    // MonoBehaviourである必要無くね？

    int hp = 4;

    public float MoveSpeed => moveSpeed;
    [SerializeField] float moveSpeed;

    [SerializeField] MobContext context;

    public void GetAttack(bool isKB)
    {
        if (isKB) context._mobCtrler.KnockBack().Forget();

        hp--;
    }

    public void Damage()
    {

    }
}
