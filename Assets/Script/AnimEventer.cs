using System;
using UniRx;
using UnityEngine;

public class AnimEventer : MonoBehaviour
{
    // アニメーションの、アクションのタイミングの通知
    public IObservable<Unit> onAction => subject_OnAction;
    Subject<Unit> subject_OnAction = new();

    // アニメーションの、リリースのタイミングの通知
    public IObservable<Unit> onRelease => subject_OnRelease;
    Subject<Unit> subject_OnRelease = new();

    

    // アニメーションから呼ばれる
    public void ActionPoint()
    {
        subject_OnAction.OnNext(Unit.Default);
    }

    // 同じくアニメーションから呼ばれる
    public void ReleasePoint()
    {
        subject_OnRelease.OnNext(Unit.Default);
    }

    
}
