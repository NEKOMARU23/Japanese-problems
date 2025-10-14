using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class UIManager : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_Text kanjiText;
    public AnswerOptionUI_Toggle answerOptionUI;
    public Button nextButton;
    public Button backButton;
    public GameObject confirmPanel;
    public TMP_Text confirmText;
    public Button yesButton;
    public Button noButton;
    public GameObject backgroundUIRoot;

    [Header("References")]
    public QuizManager quizManager;

    void Start()
    {
        // イベント登録
        nextButton.onClick.AddListener(OnNextClicked);
        backButton.onClick.AddListener(OnBackClicked);
        yesButton.onClick.AddListener(OnConfirmYes);
        noButton.onClick.AddListener(OnConfirmNo);

        confirmPanel.SetActive(false);
        nextButton.interactable = false;

        //問題の選択肢数に合わせてトグル生成
        int optionCount = 0; //quizManager.GetcurrentOptionCount();
        answerOptionUI.Initialize(quizManager, optionCount);
    }

    public void ShowQuestionUI(string kanji, bool answered, int selectedIndex)
    {
        kanjiText.text = $"問題：{kanji}の正しい書き順を選んでください。";

        answerOptionUI.ClearSelection();

        if (answered && selectedIndex >=0)
        {
            answerOptionUI.SetSelectedIndex(selectedIndex);
            nextButton.interactable = true;
        }
        else
        {
            nextButton.interactable = false;
        }

        UpdateBackButtonState();
        backgroundUIRoot.SetActive(true);
        confirmPanel.SetActive(false);
    }

    void OnNextClicked()
    {
        quizManager.OnNextClicked();
    }

    void OnBackClicked()
    {
        quizManager.OnBackClicked();
    }

    void UpdateBackButtonState()
    {
        backButton.interactable = quizManager.CanGoBack();
    }

    // ✅ public にする（Unityボタンから呼べるように）
    public void OnConfirmYes()
    {
        quizManager.OnConfirmYes();
    }

    public void OnConfirmNo()
    {
        quizManager.OnConfirmNo();
    }

    public void ShowConfirmPanel(string message)
    {
        confirmText.text = message;
        confirmPanel.SetActive(true);
        backgroundUIRoot.SetActive(false);
    }
    public void EnableNextButton(bool enable)
    {
        nextButton.interactable = enable;
    }
}
