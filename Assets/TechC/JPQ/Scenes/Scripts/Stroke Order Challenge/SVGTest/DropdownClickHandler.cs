using UnityEngine;
using UnityEngine.EventSystems;

public class DropdownClickHandler : MonoBehaviour, IPointerClickHandler
{
    public QuizManager quizManager;

    public void OnPointerClick(PointerEventData eventData)
    {
        quizManager.OnDropdownOpened();
    }
}
