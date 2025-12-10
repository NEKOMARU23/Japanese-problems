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
    private const float OPTION_X_OFFSET = 10.0f;
    private const float OPTION_Y_OFFSET = -4f;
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
        // 合成漢字クイズでは options は使用しませんが、互換性のために残します
        public List<List<List<Vector3>>> options = new List<List<List<Vector3>>>();
        public List<string> extraKanjiNames = new List<string>(); // 起動時に抽選結果が保存される
    }

    [Header("データ管理")]
    public List<Question> questions;
    public int currentIndex = 0;

    [Header("References")]
    public FKStrokeImageGenerator strokeGenerator;
    public FKUIManager uiManager;
    public FKAnswerOptionUI_Toggle answerOptionUI;

    // ★★★ シンセサイザーへの参照 ★★★
    public FKSynthesizer synthesizer;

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
            // 自分自身以外の候補リストを作成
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
    }

    /// <summary>
    /// 現在の問題を描画し、選択肢を生成します。
    /// </summary>
    void ShowQuestion(int index)
    {
        // 1. 問題データの取得
        var q = questions[index];

        // 2. 選択肢データの作成（初回のみ）
        if (q.options.Count == 0)
        {
            // ★ 筆順クイズの選択肢生成ロジックは削除されました
        }

        // 3. 描画クリア
        strokeGenerator.ClearStrokes();

        // 以前作成された合成漢字のホルダーを削除（重なり防止）
        ClearSynthesizedHolders();

        // 4. エラーチェック (補助漢字の抽選数チェックに置き換え)
        if (q.extraKanjiNames.Count < OPTION_COUNT)
        {
            Debug.LogError($"[FKQuizManager] 補助漢字の抽選数({q.extraKanjiNames.Count})が不足しています。クイズを続行できません。");
            return;
        }

        // q.options を使用しないため、ここで正解インデックスを決定します。
        if (q.correctAnswerIndex == -1)
        {
            q.correctAnswerIndex = UnityEngine.Random.Range(0, OPTION_COUNT);
        }

        // 5. 選択肢を描画（合成漢字の描画）
        for (int i = 0; i < OPTION_COUNT; i++)
        {
            string extraKanji = q.extraKanjiNames[i];

            // 描画位置を計算（従来の選択肢の位置を使用）
            Vector3 offset = new Vector3(OPTION_X_OFFSET * i, OPTION_Y_OFFSET, 0);

            // 1. 位置決め用の親オブジェクト（ホルダー）を作成
            GameObject holder = new GameObject($"OptionHolder_{i}");
            holder.transform.SetParent(strokeGenerator.transform, false);
            holder.transform.localPosition = offset;

            // 2. FKSynthesizerを使って合成漢字を描画し、ラベルも内部で描画させる
            // 選択肢インデックス i を渡す
            synthesizer.DrawSynthesizedKanji(q.kanjiName, extraKanji, holder.transform, i);

            // 3. 選択肢のラベル(①, ②, ③)を描画するコードはFKSynthesizerに移動したため、この行は不要です。
        }

        // 6. UIの初期化と状態復元
        answerOptionUI.Initialize(this, OPTION_COUNT);

        if (q.userSelectedAnswerIndex != -1)
            answerOptionUI.SetSelectedIndex(q.userSelectedAnswerIndex);
        else
            answerOptionUI.ClearSelection();

        uiManager.ShowQuestionUI(q.kanjiName, q.isAnswered, q.userSelectedAnswerIndex);

        // 7. 補助漢字（合成漢字）の描画
        // ★ 古い DisplayExtraKanjis の呼び出しは削除されました
    }
    
    // ------------------------------------------------------------------
    // --- ヘルパーメソッド ---
    // ------------------------------------------------------------------

    /// <summary>
    /// 以前作成された合成漢字の親オブジェクト（ホルダー）を全て削除します。
    /// </summary>
    private void ClearSynthesizedHolders()
    {
        // ShowQuestion内のループで作成した "OptionHolder_" を検索して削除
        List<Transform> holdersToRemove = new List<Transform>();
        foreach (Transform child in transform)
        {
            // 名前が "OptionHolder_" で始まるオブジェクトを検索
            if (child.name.StartsWith("OptionHolder_"))
            {
                holdersToRemove.Add(child);
            }
        }

        foreach (Transform holder in holdersToRemove)
        {
            // 即座に破棄（次の描画処理前に確実にクリアするため）
            DestroyImmediate(holder.gameObject); 
        }
    }
    
    public int GetCurrentOptionCount()
    {
        // 選択肢の描画に q.options を使わなくなったため、OPTION_COUNT を返します
        return OPTION_COUNT;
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