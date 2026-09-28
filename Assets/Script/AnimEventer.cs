using System;
using UniRx;
using UnityEngine;

public class AnimEventer : MonoBehaviour
{
    public IObservable<Unit> onAction => subject_OnAction;
    Subject<Unit> subject_OnAction = new();

    // アニメーションから呼ばれる
    public void ActionPoint()
    {
        subject_OnAction.OnNext(Unit.Default);
    }
}
