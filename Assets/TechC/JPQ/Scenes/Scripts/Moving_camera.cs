using UnityEngine;

public class CameraMover : MonoBehaviour
{
    public Vector3 targetPosition; //移動先
    public float moveSpeed = 3f; //速度
    public bool isMoving = false;

    // Update is called once per frame
    void Update()
    {
        if (isMoving)
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSpeed);

            //ほぼ目的地に到着したら止める
            if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
            {
                transform.position = targetPosition;
                isMoving = false;
            }
        }
    }

    public void MoveTo(Vector3 destination)
    {
        targetPosition = destination;
        isMoving = true;
    }
}
 