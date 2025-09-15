using UnityEngine;
using TMPro; // TextMeshPro（UI文字表示用）
using System.Collections.Generic;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

public class QuizManager : MonoBehaviour
{
    // ==============================
    // 問題データを表すクラス
    // ==============================
    [System.Serializable]
    public class Question
    {
        public string kanjiName;                  // 出題する漢字
        public int correctAnswerIndex = -1;       // 正解の選択肢番号（0～2）
        public int userSelectedAnswerIndex = -1;  // ユーザーが選んだ番号
        public bool isAnswered = false;           // 回答済みかどうか
        public List<List<List<Vector3>>> options = new List<List<List<Vector3>>>(); // 選択肢の筆順データ
    }

    // ==============================
    // 問題ごとの結果を記録するクラス
    // ==============================
    [System.Serializable]
    public class QuestionResult
    {
        public string kanjiName;  // 出題漢字
        public bool isCorrect;    // 正解したかどうか
        public int score;         // 得点
    }

    // ==============================
    // 複数の結果をまとめて保存するためのラッパー
    // ==============================
    [System.Serializable]
    public class ResultWrapper
    {
        public List<QuestionResult> results;
    }

    // ====== UI要素の参照 ======
    public GameObject confirmPanel;   // 「終了して良いか？」を聞く確認用パネル
    public TMP_Text confirmText;      // 確認メッセージ
    public Button yesButton;          // 「はい」ボタン
    public Button noButton;           // 「いいえ」ボタン

    public GameObject backgroundUIRoot; // 問題表示UIの親（テキストやドロップダウン）

    public Button backButton;         // 戻るボタン
    public Button nextButton;         // 次へボタン
    public TMP_Text kanjiText;        // 出題する漢字＋問題文
    public TMP_Text resultText;       // 正解/不正解の表示
    public TMP_Dropdown answerDropdown; // 回答選択用のプルダウン
    public KanjiStrokeImageGenerator strokeGenerator; // 漢字の筆順を描画するスクリプト

    // ====== 内部処理用変数 ======
    private List<Question> questions; // 出題リスト
    private int currentIndex = 0;     // 現在の問題番号
    private int selectedAnswer = -1;  // 現在選ばれている選択肢番号

    void Start()
    {
        // 問題となる漢字リストを読み込む（Resourcesフォルダ内のtxtから）
        TextAsset textAsset = Resources.Load<TextAsset>("non_kyouiku_joyo_kanji");
        questions = LoadQuestionsFromText(textAsset);

        // 問題をシャッフルして、最大5問に制限
        ShuffleList(questions);
        questions = questions.GetRange(0, Mathf.Min(5, questions.Count));

        // UIイベント（ボタンやドロップダウンが押された時の処理）を登録
        answerDropdown.onValueChanged.AddListener(OnAnswerSelected);
        nextButton.onClick.AddListener(OnNextClicked);
        backButton.onClick.AddListener(OnBackClicked);
        yesButton.onClick.AddListener(OnConfirmYes);
        noButton.onClick.AddListener(OnConfirmNo);

        // 最初は確認パネルを隠す
        confirmPanel.SetActive(false);

        // UIが安定してから最初の問題を表示
        StartCoroutine(DelayedShowQuestion());
    }

    // 最初の問題を少し遅れて表示（UI初期化が終わってから）
    IEnumerator DelayedShowQuestion()
    {
        yield return null;
        ShowQuestion(questions[currentIndex]);
    }

    // テキストファイルから問題リストを作る
    public List<Question> LoadQuestionsFromText(TextAsset textFile)
    {
        List<Question> questions = new List<Question>();
        string[] lines = textFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);

        foreach (string line in lines)
        {
            string kanji = line.Trim();
            if (!string.IsNullOrEmpty(kanji))
            {
                questions.Add(new Question { kanjiName = kanji });
            }
        }
        return questions;
    }

    // 指定した問題を表示する処理
    void ShowQuestion(Question q)
    {
        // 問題文を表示
        kanjiText.text = $"問{currentIndex + 1}：{q.kanjiName}の正しい書き順を選んでください。";

        // まだ選択肢が作られていなければ作成
        if (q.options.Count == 0)
        {
            q.correctAnswerIndex = Random.Range(0, 3); // 正解の位置をランダム決定

            // 筆順データをロード（正しい順＋ランダムな誤り2つ）
            List<string> strokes = strokeGenerator.LoadSingleKanjiStrokes(q.kanjiName);
            List<List<Vector3>> correct = strokeGenerator.GenerateStrokePoints(strokes, true);
            List<List<Vector3>> wrong1 = strokeGenerator.GenerateStrokePoints(strokes, false);
            List<List<Vector3>> wrong2 = strokeGenerator.GenerateStrokePoints(strokes, false);

            q.options = new List<List<List<Vector3>>> { null, null, null };
            q.options[q.correctAnswerIndex] = correct;

            int wrongIndex = 0;
            for (int i = 0; i < 3; i++)
            {
                if (i == q.correctAnswerIndex) continue;
                q.options[i] = (wrongIndex == 0) ? wrong1 : wrong2;
                wrongIndex++;
            }
        }

        // 以前の描画を削除してリセット
        foreach (Transform child in strokeGenerator.transform)
        {
            Destroy(child.gameObject);
        }

        // 3つの選択肢を描画
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3(0, -3.0f * i, 0);
            strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
            strokeGenerator.StartCoroutine(
                strokeGenerator.DrawCumulativeStrokes(q.options[i], $"Option{i + 1}", offset, Color.black)
            );
        }

        // ドロップダウンをセット
        answerDropdown.ClearOptions();
        answerDropdown.AddOptions(new List<string> { "①", "②", "③" });

        // 過去に選んだ回答があるなら復元
        if (q.userSelectedAnswerIndex >= 0)
        {
            selectedAnswer = q.userSelectedAnswerIndex;
            answerDropdown.value = selectedAnswer;
            nextButton.interactable = true;
        }
        else
        {
            // 初期状態では選択なし
            selectedAnswer = 0;
            answerDropdown.value = 0;
            nextButton.interactable = false;
        }

        resultText.text = "";
        UpdateBackButtonState();

        // UI表示の切り替え
        backgroundUIRoot.SetActive(true);
        confirmPanel.SetActive(false);
    }

    // 回答を選んだ時の処理
    void OnAnswerSelected(int index)
    {
        selectedAnswer = index;
        questions[currentIndex].userSelectedAnswerIndex = selectedAnswer;
        questions[currentIndex].isAnswered = true;

        nextButton.interactable = true;
    }

    public void OnDropdownOpened()
    {
        nextButton.interactable = true;
    }

    // 「次へ」ボタンを押した時
    void OnNextClicked()
    {
        var currentQuestion = questions[currentIndex];
        bool isCorrect = (selectedAnswer == currentQuestion.correctAnswerIndex);
        resultText.text = isCorrect ? "正解！" : "不正解．．．";

        currentIndex++;

        // まだ問題が残っている場合
        if (currentIndex < questions.Count)
        {
            ShowQuestion(questions[currentIndex]);
        }
        else
        {
            // 全問終了 → 確認パネルを表示
            confirmText.text = "これでテストを終了してよろしいですか？";
            confirmPanel.SetActive(true);
            backgroundUIRoot.SetActive(false);
            resultText.text = "";
        }
    }

    // 「戻る」ボタンを押した時
    void OnBackClicked()
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            ShowQuestion(questions[currentIndex]);
        }
    }

    // 戻るボタンの有効/無効を更新
    void UpdateBackButtonState()
    {
        backButton.interactable = (currentIndex > 0);
    }

    // リストをシャッフルする汎用関数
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

    // 確認パネル「はい」
    void OnConfirmYes()
    {
        SaveResults(); // 成績保存
        SceneManager.LoadScene("Scoring Screen"); // リザルト画面へ
    }

    // 確認パネル「いいえ」
    void OnConfirmNo()
    {
        confirmPanel.SetActive(false);
        backgroundUIRoot.SetActive(true);

        currentIndex = questions.Count - 1;
        StartCoroutine(DelayedShowQuestion());
    }

    // 成績を保存する処理
    void SaveResults()
    {
        var results = new List<QuestionResult>();
        foreach (var q in questions)
        {
            bool correct = (q.userSelectedAnswerIndex == q.correctAnswerIndex);
            int score = correct ? 10 : 0; // 正解は10点
            results.Add(new QuestionResult()
            {
                kanjiName = q.kanjiName,
                isCorrect = correct,
                score = score,
            });
        }

        // JSON形式で保存して次のシーンでも取り出せるようにする
        var wrapper = new ResultWrapper() { results = results };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString("QuizResults", json);
        PlayerPrefs.Save();
    }
}
