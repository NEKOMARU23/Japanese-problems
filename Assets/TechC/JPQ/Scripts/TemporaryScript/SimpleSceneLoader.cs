using UnityEngine;
using UnityEngine.SceneManagement;

public class SimpleSceneLoader : MonoBehaviour
{
    // 指定したシーン名をロード
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene("KanjiVG Test");
    }
}
