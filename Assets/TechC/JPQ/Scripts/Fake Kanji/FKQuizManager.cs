using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using Unity.Mathematics;

public class FKQuizManager : MonoBehaviour
{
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
    public int selectedAnswer = -1;

    [Header("References")]
    public FKStrokeImageGenerator strokeGenerator;
    public FKUIManager uiManager;
    public FKAnswerOptionUI_Toggle answerOptionUI;

    [Header("UIコンポーネント")]
    public ToggleGroup toggleGroup;
    public List<Toggle> answerTooggles;
    public Button nextButton;
    public Button backButton;

    

    void Start()
    {
        LoadQuestions();
        ShuffleList(questions);
        questions = questions.GetRange(0, Mathf.Min(5, questions.Count));
        StartCoroutine(DelayedShowQuestion());
    }
    

    IEnumerator DelayedShowQuestion()
    {
        yield return null;
        ShowQuestion(currentIndex);
    }

    void LoadQuestions()
    {
        var textAsset = Resources.Load<TextAsset>("non_kyouiku_joyo_kanji");
        questions = new List<Question>();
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
            q.correctAnswerIndex = UnityEngine.Random.Range(0, 3);
            var strokes = strokeGenerator.LoadSingleKanjiStrokes(q.kanjiName);

            var correct = strokeGenerator.GenerateStrokePoints(strokes, true);
            var wrong1 = strokeGenerator.GenerateStrokePoints(strokes, false);
            var wrong2 = strokeGenerator.GenerateStrokePoints(strokes, false);

            q.options = new List<List<List<Vector3>>> { null, null, null };
            q.options[q.correctAnswerIndex] = correct;

            int wIdx = 0;
            for (int i = 0; i < 3; i++)
            {
                if (i == q.correctAnswerIndex) continue;
                q.options[i] = (wIdx++ == 0) ? wrong1 : wrong2;
            }
        }

        // 古い描画削除
        foreach (Transform child in strokeGenerator.transform)
            Destroy(child.gameObject);

        // 選択肢を描画
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3(0, -3.0f * i, 0);
            strokeGenerator.CreateOptionLabel(i + 1, new Vector3(-1f, offset.y + 0.5f, 0));
            strokeGenerator.StartCoroutine(
                strokeGenerator.DrawCumulativeStrokes(q.options[i], $"Option{i + 1}", offset, Color.black)
            );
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
        SceneManager.LoadScene("Scoring Screen");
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
                score = correct ? 10 : 0
            });
        }

        var wrapper = new ResultWrapper { results = results };
        PlayerPrefs.SetString("QuizResults", JsonUtility.ToJson(wrapper));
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
