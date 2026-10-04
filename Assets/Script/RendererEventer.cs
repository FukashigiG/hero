using System;
using UniRx;
using UnityEngine;

public class RendererEventer : MonoBehaviour
{
    // カメラの描画範囲内に入ったことの通知
    public IObservable<Unit> onVisible => subject_OnVisible;
    Subject<Unit> subject_OnVisible = new();

    // カメラの描画範囲内に入ったら呼ばれる関数
    // オブジェクトにRendererがついてないとダメっぽい
    private void OnBecameVisible()
    {
        subject_OnVisible.OnNext(Unit.Default);
    }
}
