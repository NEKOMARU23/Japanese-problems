using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class ResultManager : MonoBehaviour
{
    [Header("UI 参照")]
    [SerializeField] private GameObject resultItemPrefab;       // 問題結果のプレハブ
    [SerializeField] private Transform contentParent;           // ScrollView の Content
    [SerializeField] private TextMeshProUGUI totalScoreText;    // 合計スコア表示
    [SerializeField] private TextMeshProUGUI correctRateText;   // 正答率表示（任意UI）

    [SerializeField] private Button titleBackButton;            // 「トップに戻る」ボタン
    [SerializeField] private Button tryAgainButton;             // 「再挑戦」ボタン

    // ==== QuizManager で保存された JSON と同じ構造 ====
    [System.Serializable]
    public class QuestionResult
    {
        public string kanjiName;  // 出題漢字
        public bool isCorrect;    // 正解 or 不正解
        public int score;         // 得点
    }

    [System.Serializable]
    public class ResultWrapper
    {
        public List<QuestionResult> results;
    }

    void Start()
    {
        ShowResults();

        // ボタンイベント登録
        titleBackButton.onClick.AddListener(OnTitleBack);
        tryAgainButton.onClick.AddListener(OnTryAgain);
    }

    /// <summary>
    /// QuizManager で保存された結果を読み込み、一覧を生成する
    /// </summary>
    void ShowResults()
    {
        // JSON 文字列を PlayerPrefs から取得
        string json = PlayerPrefs.GetString("QuizResults", "");

        if (string.IsNullOrEmpty(json))
        {
            Debug.LogWarning("結果データが見つかりません (QuizResults)");
            totalScoreText.text = "結果データがありません。";
            if (correctRateText != null)
                correctRateText.text = "";
            return;
        }

        // JSON → オブジェクトに変換
        ResultWrapper wrapper = JsonUtility.FromJson<ResultWrapper>(json);

        int totalScore = 0;
        int correctCount = 0;
        int totalCount = wrapper.results.Count;

        // 結果を1問ずつUIに生成
        for (int i = 0; i < totalCount; i++)
        {
            var r = wrapper.results[i];

            // 合計スコア・正解数を計算
            totalScore += r.score;
            if (r.isCorrect) correctCount++;

            // プレハブ生成
            GameObject item = Instantiate(resultItemPrefab, contentParent);
            TextMeshProUGUI[] texts = item.GetComponentsInChildren<TextMeshProUGUI>();

            // プレハブ内のテキスト設定
            if (texts.Length >= 3)
            {
                texts[0].text = $"第{i + 1}問：{r.kanjiName}";
                texts[1].text = r.isCorrect ? "<color=#00CC00>正解</color>" : "<color=#FF4444>不正解</color>";
                texts[2].text = $"{r.score} 点";
            }
        }

        // 合計スコア表示
        totalScoreText.text = $"合計スコア：{totalScore} 点";

        // 正答率表示（UIが存在する場合のみ）
        if (correctRateText != null)
        {
            float rate = (float)correctCount / totalCount * 100f;
            correctRateText.text = $"正答率：{rate:F1}%  （{correctCount}/{totalCount}）";
        }
    }

    /// <summary>
    /// タイトル画面に戻る
    /// </summary>
    void OnTitleBack()
    {
        SceneManager.LoadScene("Main");
    }

    /// <summary>
    /// クイズを再挑戦
    /// </summary>
    void OnTryAgain()
    {
        SceneManager.LoadScene("KanjiVG Test");
    }
}
