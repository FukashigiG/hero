
using UnityEngine;

public struct DamageWarningMessage
{
    public IAttackReleasable releasable;

    public Vector3 pos;

    public Vector3 dir;

    public ActionShapeType shape;

    public float reach;

    // 形状が Box のときのみ使う横幅
    public float width;

    public DamageWarningMessage(IAttackReleasable _releasable, Vector3 _pos, Vector3 _dir, ActionShapeType _shape, float _reach, float _width)
    {
        releasable = _releasable;

        pos = _pos;

        dir = _dir;

        shape = _shape;

        reach = _reach;

        width = _width;
    }
}
