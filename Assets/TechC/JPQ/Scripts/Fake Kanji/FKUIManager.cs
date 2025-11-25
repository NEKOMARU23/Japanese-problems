using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class FKUIManager : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private TMP_Text kanjiText;
    [SerializeField] private FKAnswerOptionUI_Toggle answerOptionUI;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private TMP_Text confirmText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;
    [SerializeField] private GameObject backgroundUIRoot;

    [Header("References")]
    public FKQuizManager quizManager;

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
