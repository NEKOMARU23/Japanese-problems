using UnityEngine;
using System.Collections.Generic;
using System;

public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance;

    [SerializeField] private int currentScore = 0;
    [SerializeField] private string currentPlayerName = "プレイヤー";

    // スコア履歴（将来リザルト画面などに表示可能）
    public List<PlayerRecord> scoreHistory = new List<PlayerRecord>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // シーンをまたいでも消えない
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SaveCurrentResult()
    {
        PlayerRecord record = new PlayerRecord
        {
            name = currentPlayerName,
            score = currentScore,
            date = DateTime.Now
        };
        scoreHistory.Add(record);
    }
}

[Serializable]
public class PlayerRecord
{
    public string name;
    public int score;
    public DateTime date;
}
