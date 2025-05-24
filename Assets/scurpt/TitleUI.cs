using UnityEngine;
using System.Collections;
public class TitleUI : MonoBehaviour

{
    public CameraMover cameraMover;
    public GameObject canvasToHide;

    public void OnStartButtonClick()
    {
        Vector3 gameCameraPosition = new Vector3(-1025, 194, -150);//ゲーム画面のカメラ位置
        cameraMover.MoveTo(gameCameraPosition);

        StartCoroutine( HideCanvasAfterDelay(1.5f));
    }

    private IEnumerator HideCanvasAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (canvasToHide != null)
        {
            canvasToHide.SetActive(false);
        }
    }
}

