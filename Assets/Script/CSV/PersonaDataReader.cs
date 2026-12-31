using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 参加者ごとの癖（ハイブリッド条件の統計モデル）を読み込んで保持する。
/// 使うのは味方キャラだけなので、シングルトンにせず Inspector で参照を渡す
/// </summary>
public class PersonaDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset _personaDataCsv; // Inspector で PersonaData.csv をセット
    [SerializeField] private TextAsset _bossActionDataCsv; // Inspector で PersonaBossActionData.csv をセット
    [SerializeField] private TextAsset _attackChoiceDataCsv; // Inspector で PersonaAttackChoiceData.csv をセット
    [SerializeField] private TextAsset _timingDataCsv; // Inspector で PersonaTimingData.csv をセット

    private List<PersonaProfile> _personas = new List<PersonaProfile>();

    /// <summary>
    /// 読み込んだ癖の一覧。読み込めなかったときは空
    /// </summary>
    public IReadOnlyList<PersonaProfile> Personas => _personas;

    // 味方の初期化（PlayerContext.Start）より先に読み終えるため、Awake で読み込む
    private void Awake()
    {
        if (_personaDataCsv == null || _bossActionDataCsv == null || _attackChoiceDataCsv == null || _timingDataCsv == null)
        {
            Debug.LogError("PersonaDataReader: CSV が設定されていません。", this);
            return;
        }

        _personas = PersonaDataLoader.Load(
            _personaDataCsv.text, _bossActionDataCsv.text, _attackChoiceDataCsv.text, _timingDataCsv.text);
    }
}
