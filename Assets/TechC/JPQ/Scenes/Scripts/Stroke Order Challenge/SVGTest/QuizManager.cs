using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuizManager : MonoBehaviour
{
    public TMP_Text kanjiText; // UIに表示する漢字の名前
    public Button correctButton;
    public Button wrongButton;
    public TMP_Text resultText;
    

    public KanjiStrokeImageGenerator strokeGenerator; // 描画担当

    private Question currentQuestion;

    void Start()
    {
        // テスト用の1問を設定
        currentQuestion = new Question()
        {
            kanjiName = "様",        // 任意の漢字（描画対象）
            isCorrectOrder = true   // 正しい順に表示される
        };

        ShowQuestion(currentQuestion);

        correctButton.onClick.AddListener(() => Answer(true));
        wrongButton.onClick.AddListener(() => Answer(false));
    }

    void ShowQuestion(Question q)
    {
        kanjiText.text = q.kanjiName;

        // ここは KanjiStrokeImageGenerator にこの関数があることが前提です
        // メソッド名が正しくない場合は確認して修正してください
        strokeGenerator.GenerateSingleKanji(q.kanjiName, q.isCorrectOrder);

        resultText.text = ""; // 結果は初期化
    }

    void Answer(bool userAnswer)
    {
        bool isCorrect = (userAnswer == currentQuestion.isCorrectOrder);
        resultText.text = isCorrect ? "正解！" : "不正解．．．";
    }
}
