using UnityEngine;
using UnityEngine.UI;

public class QuestionManager : MonoBehaviour
{
    public Image backgroundImage;      //背景画像
    public Sprite defaultBackground;   //通常画像
    public Sprite backgroundForq3;     //３問目以降の背景画像
    public Sprite backgroundForq7;     //７問目以降の背景画像

    private int currentQuestion = 0;
    private bool isBackgroundChangedAtQ3 = false;
    private bool isBackgroundChangeAtQ7 = false;

    public void NextQuestion()
    {
        currentQuestion++;

        if(currentQuestion == 3 && !isBackgroundChangedAtQ3)
        {
            backgroundImage.sprite = backgroundForq3;
            isBackgroundChangedAtQ3 = true;
        }
        else if (currentQuestion == 7 && !isBackgroundChangeAtQ7)
        {
            backgroundImage.sprite = backgroundForq7;
            isBackgroundChangeAtQ7 = true;
        }
        else
        {
            backgroundImage.sprite = defaultBackground; 
        }



    }
}
