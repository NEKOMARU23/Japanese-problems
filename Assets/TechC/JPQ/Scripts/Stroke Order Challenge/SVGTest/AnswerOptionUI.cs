using UnityEngine;
using TMPro; // TextMeshPro用
using System.Collections.Generic;

public class AnswerOptionUI : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown; // Inspectorで割り当てる

    public void CreateOptions(int count)
    {
        dropdown.ClearOptions();

        List<string> options = new List<string>();
        for (int i = 0; i < count; i++)
        {
            options.Add($"選択 {(char)('①' + i)}");
        }

        dropdown.AddOptions(options);
        dropdown.value = 0;
    }

    public int GetSelectedIndex()
    {
        return dropdown.value; // 選択されたインデックスを返す
    }
}
