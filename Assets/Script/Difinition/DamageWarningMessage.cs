
using UnityEngine;

public enum DamageShape
{
    box, circle
}

public struct DamageWarningMessage
{
    public IAttackReleasable releasable;

    public Vector3 pos;

    public Vector3 dir;

    public DamageShape shape;

    public float reach;

    public DamageWarningMessage(IAttackReleasable _releasable, Vector3 _pos, Vector3 _dir, DamageShape _shape, float _reach)
    {
        releasable = _releasable;

        pos = _pos;

        dir = _dir;

        shape = _shape;

        reach = _reach;
    }
}
