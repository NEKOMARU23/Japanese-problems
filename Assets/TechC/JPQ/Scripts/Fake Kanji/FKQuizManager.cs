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

    // 乱数生成器をクラスフィールドとして一度だけ初期化
    private System.Random rng = new System.Random();

    [System.Serializable]
    public class Question
    {
        public string kanjiName;
        public int correctAnswerIndex = -1;
        public int userSelectedAnswerIndex = -1;
        public bool isAnswered = false;
        public List<List<List<Vector3>>> options = new List<List<List<Vector3>>>();
        public List<string> extraKanjiNames = new List<string>(); // 起動時に抽選結果が保存される
    }

    [Header("データ管理")]
    public List<Question> questions;
    public int currentIndex = 0;

    [Header("References")]
    // NOTE: これらのクラスは外部で定義されている必要があります
    public FKStrokeImageGenerator strokeGenerator;
    public FKUIManager uiManager;
    public FKAnswerOptionUI_Toggle answerOptionUI;

    void Start()
    {
        // 1. 問題と補助漢字を読み込み/抽選
        LoadQuestions();

        // 2. 問題の順番をシャッフル
        ShuffleList(questions);

        // 3. MAX_QUESTIONSに限定
        questions = questions.GetRange(0, Mathf.Min(MAX_QUESTIONS, questions.Count));

        // 4. クイズ開始
        StartCoroutine(DelayedShowQuestion());
    }

    IEnumerator DelayedShowQuestion()
    {
        yield return null;
        ShowQuestion(currentIndex);
    }

    /// <summary>
    /// リソースから漢字リストをロードし、各問題に補助漢字を一度だけ抽選して永続化します。
    /// </summary>
    void LoadQuestions()
{
    var textAsset = Resources.Load<TextAsset>(KANJI_DATA_RESOURCE_NAME);
    questions = new List<Question>();

    // 1. 全漢字をquestionsにロード
    foreach (var line in textAsset.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries))
    {
        if (!string.IsNullOrWhiteSpace(line))
            questions.Add(new Question { kanjiName = line.Trim() });
    }

// 2. 「補助漢字として使える候補リスト」を【1回だけ】作成する
        // これにより、ロード処理は漢字の総数回（例:1000回）で済みます。
        var validExtraCandidates = new List<string>();

        foreach (var q in questions)
        {
            // 実際にストロークをロードしてみて、部首以外の部分があるかチェック
            var strokes = strokeGenerator.LoadSingleKanjiNonRadicalStrokes(q.kanjiName);
            if (strokes != null && strokes.Count > 0)
            {
                validExtraCandidates.Add(q.kanjiName);
            }
        }

        // 3. 各問題に対して、作成済みの候補リストから抽選する
        foreach (var currentQ in questions)
        {
            // 自分自身以外の候補リストを作成（高速化のため、ここではストロークチェックをしない）
            var tempCandidates = new List<string>(validExtraCandidates);
            tempCandidates.Remove(currentQ.kanjiName); // 自分自身を除外

            // シャッフル
            ShuffleList(tempCandidates);

            // 必要な数だけ取得
            int kanjiToSelectCount = Mathf.Min(OPTION_COUNT, tempCandidates.Count);
            for (int j = 0; j < kanjiToSelectCount; j++)
            {
                currentQ.extraKanjiNames.Add(tempCandidates[j]);
            }
        }
        // --- ★★★ 修正ここまで ★★★ ---
    }

    void ShowQuestion(int index)
    {
        // 1. 問題データの取得
        var q = questions[index];

        // 2. 選択肢データの作成（初回のみ）
        if (q.options.Count == 0)
        {
            q.correctAnswerIndex = UnityEngine.Random.Range(0, OPTION_COUNT);

            // ロードはFKStrokeImageGeneratorに任せる
            var radicalStrokes = strokeGenerator.LoadSingleKanjiRadicalStrokes(q.kanjiName);

            // 正解（筆順通り）と不正解（筆順シャッフル）のデータを作成
            var correct = strokeGenerator.GenerateStrokePoints(radicalStrokes, true);
            var wrong1 = strokeGenerator.GenerateStrokePoints(radicalStrokes, false);
            var wrong2 = strokeGenerator.GenerateStrokePoints(radicalStrokes, false);

            q.options = new List<List<List<Vector3>>>();
            for (int i = 0; i < OPTION_COUNT; i++) q.options.Add(null);

            q.options[q.correctAnswerIndex] = correct;

            int wIdx = 0;
            for (int i = 0; i < OPTION_COUNT; i++)
            {
                if (i == q.correctAnswerIndex) continue;
                q.options[i] = (wIdx++ == 0) ? wrong1 : wrong2;
            }
        }

        // 3. 描画クリア
        strokeGenerator.ClearStrokes();

        // 4. エラーチェック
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
        }

        // 5. 選択肢を描画
        for (int i = 0; i < OPTION_COUNT; i++)
        {
            Vector3 offset = new Vector3(0, OPTION_Y_OFFSET * i, 0);

            strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
            strokeGenerator.DrawFinalStrokes(q.options[i], $"Option{i + 1}", offset, Color.black);
        }

        // 6. UIの初期化と状態復元
        answerOptionUI.Initialize(this, q.options.Count);

        if (q.userSelectedAnswerIndex != -1)
            answerOptionUI.SetSelectedIndex(q.userSelectedAnswerIndex);
        else
            answerOptionUI.ClearSelection();

        uiManager.ShowQuestionUI(q.kanjiName, q.isAnswered, q.userSelectedAnswerIndex);

        // 7. 補助漢字（非部首部分）の描画 - 起動時に抽選された固定データを使用
        DisplayExtraKanjis(q.kanjiName, OPTION_COUNT);
    }

    /// <summary>
    /// 起動時に抽選・記録された補助漢字（非部首部分）を描画します。
    /// </summary>
    private void DisplayExtraKanjis(string currentKanji, int count)
    {
        var q = questions[currentIndex];

        // ★★★ 修正: 抽選ロジックを削除し、記録されたリストを直接使用する ★★★
        List<string> kanjiNamesToDraw = q.extraKanjiNames;

        // 2. 描画
        if (kanjiNamesToDraw.Count == 0)
        {
            Debug.LogWarning("[FKQuizManager] 補助漢字として表示できる別の漢字がありませんでした。");
            return;
        }

        // 3. 必要な数だけループして描画
        for (int i = 0; i < kanjiNamesToDraw.Count; i++)
        {
            string extraKanji = kanjiNamesToDraw[i];

            // 3.1 漢字の「部首ではない部分」のストロークパスをロード
            // NOTE: strokeGenerator.LoadSingleKanjiNonRadicalStrokes(string kanji) の実装が必要です。
            List<string> nonRadicalStrokes = strokeGenerator.LoadSingleKanjiNonRadicalStrokes(extraKanji);

            // 3.2 ストロークの点群を生成 (共通メソッドを利用)
            List<List<Vector3>> kanjiPoints = strokeGenerator.GenerateStrokePoints(nonRadicalStrokes, true);

            // 3.3 描画位置を計算（選択肢とは異なる座標）
            float xOffset = 8.0f;
            float baseOffsetY = OPTION_Y_OFFSET;
            Vector3 displayOffset = new Vector3(xOffset, baseOffsetY * i, 0);

            // 3.4 描画（共通メソッドを利用）
            strokeGenerator.DrawFinalStrokes(kanjiPoints, $"ExtraKanji_{extraKanji}_{i}", displayOffset, Color.blue);
        }
    }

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
                score = correct ? CORRECT_SCORE : WRONG_SCORE
            });
        }

        var wrapper = new ResultWrapper { results = results };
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

    /// <summary>
    /// リストの要素をシャッフルします (Fisher-Yatesアルゴリズム)。
    /// </summary>
    void ShuffleList<T>(List<T> list)
    {
        // クラスフィールドのrngを使用
        int n = list.Count;
        while (n > 1)
        {
            n--;
            // クラスフィールドのrngを使用
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
}