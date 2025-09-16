using UnityEngine;
using UnityEngine.SceneManagement;

public class SimpleSceneLoader3 : MonoBehaviour
{
    // 指定したシーン名をロード
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene("KanjiVG Test");
    }
}
