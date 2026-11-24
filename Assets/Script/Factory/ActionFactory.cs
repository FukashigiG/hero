using System;
using System.Collections.Generic;
using UnityEngine;

public static class ActionFactory
{
    private static readonly Dictionary<int, Func<ActionBase>> Registry = new()
    {
        {0, () => new  Act_Rolling()},
        {1, () => new Act_Attack_Normal()},
        {2, () => new Act_Attack_Around()},
        {3, () => new Act_Attack_Dash()},
        {4, () => new Act_Attack_Charge()},
        {5, () => new Act_Guard()},
        {6, () => new E_Act_Attack()},
        {7, () => new B_Act_Attack_Jump()},
        {8, () => new Act_Shot()},
        {9, () => new Act_Attack_Tackle()}
    };

    public static ActionBase CreateAction(ActionData data, MobContext _actor)
    {
        if(Registry.TryGetValue(data.ActClassInfo.ID, out var act))
        {
            ActionBase action = act();

            action.Initialize(data, _actor);

            return action;
        }

        throw new ArgumentException($"未定義のTypeKeyです: {data.ActClassInfo.ID}");
    }
}
