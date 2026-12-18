using System;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class RankData
{
    public int id;
    public string type;
    public string stageIds;
    public string clearTimeCondition;
    public string mistakes;
    public string evaluation;
    public string face;
    public string comment;
}

public class CSVManage : MonoBehaviour
{
    public List<RankData> rankList = new List<RankData>();

    private void Awake()
    {
    
        LoadCSV();
    }

    // CSVを読み込む
    private void LoadCSV()
    {
        TextAsset csvFile = Resources.Load<TextAsset>("CSVbom001");

        if (csvFile == null)
        {
            Debug.LogError("CSVファイルが見つかりません！");
            return;
        }

        string[] lines = csvFile.text.Split('\n');

        // 1行目は見出しなので、2行目から読み込む
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            if (string.IsNullOrEmpty(line))
                continue;

            string[] values = line.Split(',');

            if (values.Length != 8)
            {
                Debug.LogWarning("CSVの列数が違います：" + line);
                continue;
            }

            if (!int.TryParse(values[0].Trim().Trim('\uFEFF'), out int id))
            {
                Debug.LogWarning("IDが正しくありません：" + values[0]);
                continue;
            }

            RankData data = new RankData();

            data.id = id;
            data.type = values[1].Trim();
            data.stageIds = values[2].Trim();
            data.clearTimeCondition = values[3].Trim();
            data.mistakes = values[4].Trim();
            data.evaluation = values[5].Trim();
            data.face = values[6].Trim();
            data.comment = values[7].Trim();

            rankList.Add(data);

            Debug.Log(
                data.stageIds + "：" +
                data.clearTimeCondition + "：" +
                data.mistakes + "：" +
                data.evaluation
            );
        }

        Debug.Log("CSV読み込み完了：" + rankList.Count + "件");
    }

    // ステージとタイプからデータを取得
    public List<RankData> GetStageData(string stageId, string type)
    {
        List<RankData> result = new List<RankData>();

        foreach (RankData data in rankList)
        {
            string[] stageList = data.stageIds.Split('|');

            if (data.type != type)
                continue;

            foreach (string stage in stageList)
            {
                if (stage.Trim() == stageId.Trim())
                {
                    result.Add(data);
                    break;
                }
            }
        }

        return result;
    }

    // 評価に合うCSVデータを取得
    public RankData GetResultData(
        string stageId,
        string type,
      float remainingTime,
        int mistakeCount)
    {
       

        Debug.Log("評価判定開始");
        Debug.Log("ステージ：" + stageId);
        Debug.Log("タイプ：" + type);
       
        Debug.Log("ミス回数：" + mistakeCount);

        foreach (RankData data in rankList)
        {
            // タイプが違う場合は飛ばす
            if (data.type != type)
                continue;

            // 対象ステージか確認
            string[] stageList = data.stageIds.Split('|');
            bool stageMatch = false;

            foreach (string stage in stageList)
            {
                if (stage.Trim() == stageId.Trim())
                {
                    stageMatch = true;
                    break;
                }
            }

            if (!stageMatch)
                continue;

            // 時間とミス回数を確認
            bool timeMatch = CheckTime( data.clearTimeCondition, remainingTime );

            bool mistakeMatch = CheckMistakes(
                data.mistakes,
                mistakeCount
            );

            Debug.Log(
                "ID：" + data.id +
                " 時間判定：" + timeMatch +
                " ミス判定：" + mistakeMatch
            );

            if (timeMatch && mistakeMatch)
            {
                Debug.Log("取得した評価：" + data.evaluation);
                return data;
            }
        }

        Debug.LogError("一致するCSVデータがありません！");
        return null;
    }

    // クリア時間の条件を判定
    // 残り時間の条件を判定
    private bool CheckTime(string condition, float remainingTime)
    {
        if (condition == "Any")
        {
            return true;
        }

        if (condition == "TimeUp")
        {
            return remainingTime <= 0;
        }

        if (condition == "0-30")
        {
            return remainingTime > 0 &&
                   remainingTime <= 30;
        }

        if (condition == "31-60")
        {
            return remainingTime > 30 &&
                   remainingTime <= 60;
        }

        if (condition == "61-90")
        {
            return remainingTime > 60 &&
                   remainingTime <= 90;
        }

        return false;
    }

    // ミス回数の条件を判定
    private bool CheckMistakes(string condition, int mistakeCount)
    {
        if (condition == "Any")
        {
            return true;
        }

        if (condition == "0")
        {
            return mistakeCount == 0;
        }

        if (condition == "5")
        {
            return mistakeCount == 5;
        }

        if (condition == "6")
        {
            return mistakeCount == 6;
        }
        if (condition == "5+")
        {
            return mistakeCount >= 5;
        }
        // 1~4、1~2などの範囲を判定
        string[] range = condition.Split('~');

        if (range.Length == 2)
        {
            if (int.TryParse(range[0], out int min) &&
                int.TryParse(range[1], out int max))
            {
                return mistakeCount >= min &&
                       mistakeCount <= max;
            }
        }

        return false;
    }
}
