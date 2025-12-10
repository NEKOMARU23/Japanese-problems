using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;

public class FKSynthesizer : MonoBehaviour
{
    [Header("References")]
    [Tooltip("ストローク生成と描画機能を持つジェネレーター")]
    [SerializeField] private FKStrokeImageGenerator strokeGenerator;

    [Header("Settings")]
    [Tooltip("パーツ間の隙間")]
    [SerializeField] private float padding = -10f; // この値を変更すると隙間が変化するはず

    /// <summary>
    /// 2つの漢字を合成して描画し、その合成漢字に対応する選択肢インデックスラベルを描画します。
    /// （現在は position="top" のみ対応）
    /// </summary>
    /// <param name="radicalKanji">部首を持つ漢字 (例: "花")</param>
    /// <param name="nonRadicalKanji">非部首パーツを持つ漢字 (例: "安")</param>
    /// <param name="parent">描画先の親Transform</param>
    /// <param name="optionIndex">選択肢のインデックス (0, 1, 2...)</param>
    public void DrawSynthesizedKanji(string radicalKanji, string nonRadicalKanji, Transform parent, int optionIndex)
    {
        if (strokeGenerator == null)
        {
            Debug.LogError("[FKSynthesizer] FKStrokeImageGeneratorが設定されていません。");
            return;
        }

        // 1. 部首の位置情報(position)を取得
        string position = GetRadicalPosition(radicalKanji);

        if (position != "top")
        {
            Debug.LogWarning($"[FKSynthesizer] '{radicalKanji}' の部首位置は '{position}' です。現在は 'top' のみ対応しているためスキップします。");
            return;
        }

        // 2. ストロークデータの取得
        List<List<Vector3>> radPaths = strokeGenerator.LoadSingleKanjiRadicalStrokes(radicalKanji);
        List<List<Vector3>> radStrokes = strokeGenerator.GenerateStrokePoints(radPaths, true);

        List<string> nonRadPaths = strokeGenerator.LoadSingleKanjiNonRadicalStrokes(nonRadicalKanji);
        List<List<Vector3>> nonRadStrokes = strokeGenerator.GenerateStrokePoints(nonRadPaths, true);

        // 3. 境界ボックス(Bounds)の計算 (初期)
        Rect radBounds = CalculateBounds(radStrokes);
        Rect nonRadBounds = CalculateBounds(nonRadStrokes);

        // --- X軸 (左右中央揃え) の初期オフセット計算 ---
        float radCenterX = radBounds.center.x;
        float nonRadCenterX = nonRadBounds.center.x;
        float initialOffsetX = radCenterX - nonRadCenterX;

        // --- スケーリング係数の計算 ---
        float scaleX = 1.0f;
        float scaleY = 1.0f;
        const float targetWidthRatio = 0.8f; // 非部首が部首の幅の80%に収まるように調整

        float targetWidth = radBounds.width * targetWidthRatio;
        scaleX = targetWidth / nonRadBounds.width;
        scaleY = scaleX;

        // 4. 非部首のサイズ変更とX軸移動 (フェーズ 1)
        Vector3 initialShift = new Vector3(initialOffsetX, 0, 0); // X軸移動のみ

        foreach (var stroke in nonRadStrokes)
        {
            for (int i = 0; i < stroke.Count; i++)
            {
                // 1. スケーリングの適用（原点基準）
                stroke[i] = new Vector3(stroke[i].x * scaleX, stroke[i].y * scaleY, stroke[i].z);

                // 2. X軸の初期オフセットを適用（中央揃え）
                stroke[i] += initialShift;
            }
        }

        // 5. スケーリング後の新しい境界ボックスを計算し、Y軸オフセットを決定 (フェーズ 2)
        Rect newNonRadBounds = CalculateBounds(nonRadStrokes);

        // Y軸オフセット計算: padding はここで使用される
        // 部首の最下端から 'padding' 分の隙間を開けた位置を非部首の上端とする
        float targetY = radBounds.yMin - padding;
        float finalOffsetY = targetY - newNonRadBounds.yMax;

        Vector3 finalShiftY = new Vector3(0, finalOffsetY, 0); // Y軸移動のみ

        // 6. 非部首ストロークにY軸移動を適用
        foreach (var stroke in nonRadStrokes)
        {
            for (int i = 0; i < stroke.Count; i++)
            {
                // Y軸の最終オフセットのみを適用
                stroke[i] += finalShiftY;
            }
        }

        // 7. 結合、正規化、描画
        List<List<Vector3>> combinedStrokes = new List<List<Vector3>>();
        combinedStrokes.AddRange(radStrokes);
        combinedStrokes.AddRange(nonRadStrokes);

        // 最終的な描画サイズの統一
        // 【重要な変更】部首のストロークを基準として渡し、このバウンズの中心に正規化の中心を合わせる
        combinedStrokes = NormalizeStrokes(combinedStrokes, radStrokes);

        // LineRendererを使用した描画処理を実行
        strokeGenerator.DrawFinalStrokes(combinedStrokes, $"Fake_{radicalKanji}_{nonRadicalKanji}", Vector3.zero, Color.black, parent);

        // 8. 選択肢ラベルの生成
        Rect combinedBounds = CalculateBounds(combinedStrokes);

        float labelX = combinedBounds.xMin - 0.5f;
        float labelY = combinedBounds.center.y;

        Vector3 labelPosition = new Vector3(labelX, labelY, 0);

        // FKStrokeImageGeneratorに選択肢ラベルの描画を依頼する (characterSizeがラベルサイズを制御)
        strokeGenerator.CreateOptionLabel(optionIndex + 1, labelPosition, parent);
    }

    // --- ヘルパーメソッド ---

    /// <summary>
    /// ストローク群の境界ボックス(Rect)を計算します。
    /// Rect(x:MinX, y:MinY, width:Width, height:Height)
    /// </summary>
    private Rect CalculateBounds(List<List<Vector3>> strokes)
    {
        if (strokes == null || strokes.Count == 0) return Rect.zero;

        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;

        foreach (var stroke in strokes)
        {
            foreach (var p in stroke)
            {
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
        }

        return new Rect(minX, minY, maxX - minX, maxY - minY);
    }

    /// <summary>
    /// 漢字のSVGファイルを読み込み、kvg:position属性を簡易解析して返します。
    /// FKStrokeImageGeneratorに依存せず独自に行います。
    /// </summary>
    private string GetRadicalPosition(string kanji)
    {
        // ... (省略: このメソッドは変更なし) ...
        // パス生成ロジックは Generator と合わせる必要があります
        // StreamingAssets/SVG/0xxxx.svg を想定
        string code = $"{char.ConvertToUtf32(kanji, 0):x4}";
        string filename = $"0{code}.svg";
        string path = Path.Combine(Application.streamingAssetsPath, "SVG", filename);

        if (!File.Exists(path))
        {
            Debug.LogError($"[FKSynthesizer] ファイルが見つかりません: {path}");
            return "";
        }

        try
        {
            string xmlText = File.ReadAllText(path);

            // 簡易的に「kvg:radicalタグを持つグループの kvg:position」を探します。
            Match match = Regex.Match(xmlText, @"<g[^>]*kvg:radical[^>]*>");

            if (match.Success)
            {
                string tagContent = match.Value;
                // そのタグの中から position を抽出
                Match posMatch = Regex.Match(tagContent, @"kvg:position=""([^""]+)""");
                if (posMatch.Success)
                {
                    return posMatch.Groups[1].Value;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FKSynthesizer] 解析エラー: {e.Message}");
        }

        return "unknown";
    }

    /// <summary>
    /// ストローク群を標準のサイズ（例: 3.0x3.0）にリスケールし、
    /// normalizationBaseStrokes の中心を原点に移動させてセンタリングします。
    /// </summary>
    private List<List<Vector3>> NormalizeStrokes(List<List<Vector3>> strokes, List<List<Vector3>> normalizationBaseStrokes)
    {
        if (strokes == null || strokes.Count == 0) return strokes;

        // 1. 正規化の基準となる境界ボックスを計算 (例: 部首のBounds)
        Rect baseBounds = CalculateBounds(normalizationBaseStrokes);

        // 2. 現在の結合境界ボックスを計算 (スケーリング係数計算用)
        Rect combinedBounds = CalculateBounds(strokes);

        // 3. 標準化する目標のサイズを決定
        const float TARGET_SIZE = 3.0f;

        // 4. 最大の辺（幅または高さ）に基づいてスケーリング係数を計算
        float maxDimension = Mathf.Max(combinedBounds.width, combinedBounds.height);
        float scaleFactor = TARGET_SIZE / maxDimension;

        // 5. 新しい中心座標を計算 (標準のキャンバスの中心は 0, 0)
        // センタリングの基準を結合全体ではなく、部首のバウンズの中心に固定する
        float centerX = baseBounds.center.x;
        float centerY = baseBounds.center.y;

        // 6. ストロークの座標をリスケール＆移動
        List<List<Vector3>> normalizedStrokes = new List<List<Vector3>>();

        foreach (var originalStroke in strokes)
        {
            List<Vector3> newStroke = new List<Vector3>();
            foreach (var p in originalStroke)
            {
                // a) 基準中心からのオフセットを計算 (センタリング)
                Vector3 tempP = p - new Vector3(centerX, centerY, 0);

                // b) スケーリングを適用 (サイズ正規化)
                tempP *= scaleFactor;

                newStroke.Add(tempP);
            }
            normalizedStrokes.Add(newStroke);
        }

        return normalizedStrokes;
    }
}