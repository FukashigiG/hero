using System;
using UnityEngine;
using UniRx;

public interface IAttackReleasable
{
    IObservable<Unit> onAttackRelease {  get; }
}
