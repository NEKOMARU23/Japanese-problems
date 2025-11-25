using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class FKAnswerOptionUI_Toggle : MonoBehaviour
{
    [SerializeField] private ToggleGroup toggleGroup;
    [SerializeField] private Toggle togglePrefab;
    [SerializeField] private Transform toggleParet;

    private List<Toggle> toggles = new List<Toggle>();
    private FKQuizManager quizManager;

    public void Initialize(FKQuizManager manager, int optionCount)
    {
        quizManager = manager;

        foreach (var t in toggles)
        {
            if (t != null) Destroy(t.gameObject);
        }
        toggles.Clear();

        // 各Toggleにリスナーを登録
        for (int i = 0; i < optionCount; i++)
        {
            var newToggle = Instantiate(togglePrefab, toggleParet);
            newToggle.group = toggleGroup;
            toggles.Add(newToggle);

            //ラベル更新
            var label = newToggle.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.text = (i + 1).ToString();

            int index = i;
            newToggle.onValueChanged.RemoveAllListeners();
            newToggle.onValueChanged.AddListener(isOn =>
            {
                if (isOn)
                    quizManager.OnAnswerSelected(index);
            });
        }

        ClearSelection();
    }

    public void ClearSelection()
    {
        if(toggleGroup != null)
        toggleGroup.SetAllTogglesOff();
    }

    public void SetSelectedIndex(int index)
    {
        ClearSelection();
        if (index >= 0 && index < toggles.Count)
            toggles[index].isOn = true;
    }

    public int GetSelectedIndex()
    {
        for (int i = 0; i < toggles.Count; i++)
        {
            if (toggles[i].isOn) return i;
        }
        return -1;
    }
}
