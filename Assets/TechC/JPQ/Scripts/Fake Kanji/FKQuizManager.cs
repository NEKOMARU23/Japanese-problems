using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using Unity.Mathematics;

public class FKQuizManager : MonoBehaviour
{
    // --- 【定数定義】---
    private const int MAX_QUESTIONS = 5;
    private const string SCENE_SCORING = "Scoring Screen";
    private const int OPTION_COUNT = 3;
    private const float OPTION_Y_OFFSET = -3.0f;
    private const int CORRECT_SCORE = 10;
    private const int WRONG_SCORE = 0;
    private const string KANJI_DATA_RESOURCE_NAME = "non_kyouiku_joyo_kanji";
    private const string PLAYER_PREFS_KEY = "QuizResults";
    // ------------------

    [System.Serializable]
    public class Question
    {
        public string kanjiName;
        public int correctAnswerIndex = -1;
        public int userSelectedAnswerIndex = -1;
        public bool isAnswered = false;
        public List<List<List<Vector3>>> options = new List<List<List<Vector3>>>();
    }

    [Header("データ管理")]
    public List<Question> questions;
    public int currentIndex = 0;

    [Header("References")]
    public FKStrokeImageGenerator strokeGenerator;
    public FKUIManager uiManager;
    public FKAnswerOptionUI_Toggle answerOptionUI;

    void Start()
    {
        LoadQuestions();
        ShuffleList(questions);
        // 5 を定数 MAX_QUESTIONS に置き換え
        questions = questions.GetRange(0, Mathf.Min(MAX_QUESTIONS, questions.Count));
        StartCoroutine(DelayedShowQuestion());
    }

    IEnumerator DelayedShowQuestion()
    {
        yield return null;
        ShowQuestion(currentIndex);
    }

    void LoadQuestions()
    {
        // リソース名を定数 KANJI_DATA_RESOURCE_NAME に置き換え
        var textAsset = Resources.Load<TextAsset>(KANJI_DATA_RESOURCE_NAME);
        questions = new List<Question>();

        // (中略：データ読み込み処理)

        foreach (var line in textAsset.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            if (!string.IsNullOrWhiteSpace(line))
                questions.Add(new Question { kanjiName = line.Trim() });
        }
    }

    void ShowQuestion(int index)
    {
        var q = questions[index];

        // 選択肢作成
        if (q.options.Count == 0)
        {
            // 3 を定数 OPTION_COUNT に置き換え
            q.correctAnswerIndex = UnityEngine.Random.Range(0, OPTION_COUNT);

            // ★★★ 変更点 ★★★
            // 漢字全体のストロークではなく、部首のストロークをロードするよう変更
            var radicalStrokes = strokeGenerator.LoadSingleKanjiRadicalStrokes(q.kanjiName);

            // 部首のデータが取得できなかった場合は、エラーとしてスキップや処理終了を検討すべきですが、
            // 今回はそのまま続行します。（ただし描画はされない可能性が高い）

            var correct = strokeGenerator.GenerateStrokePoints(radicalStrokes, true);
            var wrong1 = strokeGenerator.GenerateStrokePoints(radicalStrokes, false);
            var wrong2 = strokeGenerator.GenerateStrokePoints(radicalStrokes, false);
            // ★★★ 変更点 終了 ★★★

            // 3つ分の初期化を定数 OPTION_COUNT に置き換え
            q.options = new List<List<List<Vector3>>> { null, null, null };
            q.options[q.correctAnswerIndex] = correct;

            int wIdx = 0;
            // 3 を定数 OPTION_COUNT に置き換え
            for (int i = 0; i < OPTION_COUNT; i++)
            {
                if (i == q.correctAnswerIndex) continue;
                q.options[i] = (wIdx++ == 0) ? wrong1 : wrong2;
            }
        }

        // 古い描画削除
        foreach (Transform child in strokeGenerator.transform)
            Destroy(child.gameObject);

        // 選択肢のデータが全て空ではないかチェックする
        bool allOptionsEmpty = true;
        foreach (var option in q.options)
        {
            if (option != null && option.Count > 0)
            {
                allOptionsEmpty = false;
                break;
            }
        }

        if (allOptionsEmpty)
        {
            Debug.LogError($"[FKQuizManager] 🚨 '{q.kanjiName}' の**描画データが全て空**です。部首（radicalStrokes）のロードが失敗している可能性が高いです。");
            // この時点で描画データがないため、次の質問に進むか、この質問をスキップすることを検討してください。
        }

        // 選択肢を描画
        // 3 を定数 OPTION_COUNT に置き換え
        for (int i = 0; i < OPTION_COUNT; i++)
        {
            // -3.0f を定数 OPTION_Y_OFFSET に置き換え
            Vector3 offset = new Vector3(0, OPTION_Y_OFFSET * i, 0);
            strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
            // 部首を描画（ロジック変更なし、データが部首になっているため部首が描画される）
            strokeGenerator.DrawFinalStrokes(q.options[i], $"Option{i + 1}", offset, Color.black);
        }

        // ✅ 選択肢数に応じてUIを初期化
        answerOptionUI.Initialize(this, q.options.Count);

        if (q.userSelectedAnswerIndex != -1)
            answerOptionUI.SetSelectedIndex(q.userSelectedAnswerIndex);
        else
            answerOptionUI.ClearSelection();

        uiManager.ShowQuestionUI(q.kanjiName, q.isAnswered, q.userSelectedAnswerIndex);
    }

    // ✅ 修正版 GetCurrentOptionCount
    public int GetCurrentOptionCount()
    {
        if (currentIndex >= 0 && currentIndex < questions.Count)
        {
            var question = questions[currentIndex];
            if (question.options != null)
                return question.options.Count;
        }
        return 2;
    }

    public void OnAnswerSelected(int index)
    {
        var q = questions[currentIndex];
        q.userSelectedAnswerIndex = index;
        q.isAnswered = true;
        uiManager.EnableNextButton(true);
    }

    public void OnNextClicked()
    {
        if (currentIndex < questions.Count - 1)
        {
            currentIndex++;
            ShowQuestion(currentIndex);
        }
        else
        {
            uiManager.ShowConfirmPanel("これでテストを終了してもよろしいでしょうか？");
        }
    }

    public void OnBackClicked()
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            ShowQuestion(currentIndex);
        }
    }

    public bool CanGoBack()
    {
        return currentIndex > 0;
    }

    public void OnConfirmYes()
    {
        SaveResults();
        // シーン名を定数 SCENE_SCORING に置き換え
        SceneManager.LoadScene(SCENE_SCORING);
    }

    public void OnConfirmNo()
    {
        currentIndex = questions.Count - 1;
        StartCoroutine(DelayedShowQuestion());
    }

    void SaveResults()
    {
        List<QuestionResult> results = new List<QuestionResult>();
        foreach (var q in questions)
        {
            bool correct = (q.userSelectedAnswerIndex == q.correctAnswerIndex);
            results.Add(new QuestionResult
            {
                kanjiName = q.kanjiName,
                isCorrect = correct,
                // 10 と 0 を定数 CORRECT_SCORE / WRONG_SCORE に置き換え
                score = correct ? CORRECT_SCORE : WRONG_SCORE
            });
        }

        var wrapper = new ResultWrapper { results = results };
        // "QuizResults" を定数 PLAYER_PREFS_KEY に置き換え
        PlayerPrefs.SetString(PLAYER_PREFS_KEY, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    [System.Serializable]
    public class QuestionResult
    {
        public string kanjiName;
        public bool isCorrect;
        public int score;
    }

    [System.Serializable]
    public class ResultWrapper
    {
        public List<QuestionResult> results;
    }

    void ShuffleList<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
}