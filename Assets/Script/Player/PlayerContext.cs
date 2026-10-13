using System;
using Unity.Cinemachine;
using UnityEngine;

public class PlayerContext : MonoBehaviour
{
    [SerializeField] CinemachineCamera cinemachineCamera;

    public PlayerCharaCtrler[] partyMembers;

    public PlayerCharaCtrler controlTarget {  get; private set; }

    public static PlayerContext Instance;

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    private void Start()
    {
        foreach(var chara in partyMembers)
        {
            var data = new BattleCharaData(100, 10, 10);

            chara.GetComponent<MobContext>().Initialize(data);
        }

        controlTarget = partyMembers[0];
        controlTarget.BeControled();

        PlayerUIElementManager.Instance.Initialize(this);
    }

    public void Initialize()
    {
        // ここでパーティーメンバーを受け取る？
    }

    public void ChangeCtrlTarget()
    {
        controlTarget.ReleasedByControl();

        int index = Array.IndexOf(partyMembers, controlTarget);

        if(index == partyMembers.Length - 1)
        {
            index = 0;
        }
        else
        {
            index++;
        }

        controlTarget = partyMembers[index];

        controlTarget.BeControled();

        cinemachineCamera.Follow = controlTarget.transform;

        Debug.Log("ChangeCtrl:" + controlTarget.gameObject.name);
    }
}
