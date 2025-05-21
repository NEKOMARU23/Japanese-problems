using UnityEngine;

public class TitleUI : MonoBehaviour

{
    public CameraMover cameraMover;

    public void OnStartButtonClick()
    {
        Vector3 gameCameraPosition = new Vector3(-50, 8, -46);//ゲーム画面のカメラ位置
        cameraMover.MoveTo(gameCameraPosition);
    }
}

