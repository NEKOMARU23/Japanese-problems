using UnityEngine;
using UnityEngine.SceneManagement;
public class SimpleSceneLoader2 : MonoBehaviour
{
    // 指定したシーン名をロード
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene("Main");
    }
}


