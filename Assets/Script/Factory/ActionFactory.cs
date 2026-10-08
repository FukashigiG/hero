using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public static class ActionFactory
{
    private static readonly Dictionary<int, Func<ActionBase>> Registry = new()
    {
        {0, () => new  Act_Rolling()},
        {1, () => new Act_Attack_Normal()},
        {2, () => new Act_Attack_Around()},
        {3, () => new Act_Attack_Dash()},
        {4, () => new Act_Attack_Charge()}
    };

    public static ActionBase CreateAction(ActionData data, MobContext _actor)
    {
        if(Registry.TryGetValue(data.ActClassInfo.ID, out var act))
        {
            ActionBase action = act();

            action.Initialize(data, _actor);

            return action;
        }

        throw new ArgumentException($"未定義のTypeKeyです: {0}");
    }
}
