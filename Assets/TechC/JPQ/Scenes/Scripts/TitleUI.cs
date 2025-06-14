using UnityEngine;
using System.Collections;
using System.Diagnostics;
public class TitleUI : MonoBehaviour

{
    public GameObject canvasToHide;
    public GameObject gameModePanel;

    public void OnStartButtonClick()
    {
        StartCoroutine(HideCanvasAfterDelay(0.2f));

    }

    private IEnumerator HideCanvasAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (canvasToHide != null)
        {
            canvasToHide.SetActive(false);
        }

        if (gameModePanel != null)
        {
            gameModePanel.SetActive(true);
        }
    }
}

