using UnityEngine;

// カメラを目的地に向かってスムーズに移動させるクラス
public class CameraMover : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField] private Vector3 targetPosition; // カメラの移動先座標
    [SerializeField] private float moveSpeed = 3f;   // 移動スピード（数値が大きいほど速い）
    [SerializeField] private bool isMoving = false;  // 移動中かどうかを判定するフラグ

    // 毎フレーム実行される（1秒間に60回程度呼ばれる）
    void Update()
    {
        // 移動中のときだけ処理を行う
        if (isMoving)
        {
            // 現在位置から目的地へ、なめらかに移動する
            transform.position = Vector3.Lerp(
                transform.position,   // 現在位置
                targetPosition,       // 目的地
                Time.deltaTime * moveSpeed // 時間 × スピード（フレームに依存しない移動）
            );

            // もし目的地にほぼ到着したら（誤差0.1未満）
            if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
            {
                transform.position = targetPosition; // 位置をピッタリ合わせる
                isMoving = false;                    // 移動を終了
            }
        }
    }

    // 外部から「ここに移動して！」と呼び出す関数
    public void MoveTo(Vector3 destination)
    {
        targetPosition = destination; // 移動先を設定
        isMoving = true;              // 移動開始フラグをON
    }
}
