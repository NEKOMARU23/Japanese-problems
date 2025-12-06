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
    [SerializeField] private float padding = 0.5f;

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

        // ★今回は "top" 以外は処理しない
        if (position != "top")
        {
            Debug.LogWarning($"[FKSynthesizer] '{radicalKanji}' の部首位置は '{position}' です。現在は 'top' のみ対応しているためスキップします。");
            return;
        }

        // 2. ストロークデータの取得 (FKStrokeImageGeneratorのメソッドを利用)
        // 部首 (Crown)
        List<List<Vector3>> radPaths = strokeGenerator.LoadSingleKanjiRadicalStrokes(radicalKanji);
        List<List<Vector3>> radStrokes = strokeGenerator.GenerateStrokePoints(radPaths, true);
        
        // 非部首 (Body)
        List<string> nonRadPaths = strokeGenerator.LoadSingleKanjiNonRadicalStrokes(nonRadicalKanji);
        List<List<Vector3>> nonRadStrokes = strokeGenerator.GenerateStrokePoints(nonRadPaths, true);

        // 3. 境界ボックス(Bounds)の計算
        Rect radBounds = CalculateBounds(radStrokes);
        Rect nonRadBounds = CalculateBounds(nonRadStrokes);

        // 4. オフセット計算 (Topロジック)
        float targetY = radBounds.yMin - padding;
        float offsetY = targetY - nonRadBounds.yMax;
        
        Vector3 shift = new Vector3(0, offsetY, 0);

        // 5. 非部首ストロークを移動
        foreach (var stroke in nonRadStrokes)
        {
            for (int i = 0; i < stroke.Count; i++)
            {
                stroke[i] += shift;
            }
        }

        // 6. 結合して描画
        List<List<Vector3>> combinedStrokes = new List<List<Vector3>>();
        combinedStrokes.AddRange(radStrokes);
        combinedStrokes.AddRange(nonRadStrokes);

        // LineRendererを使用した描画処理を実行
        // Vector3.zero 座標に描画されます (親Transformのローカル座標)
        strokeGenerator.DrawFinalStrokes(combinedStrokes, $"Fake_{radicalKanji}_{nonRadicalKanji}", Vector3.zero, Color.black);
        
        // 7. 選択肢ラベルの生成
        
        // 合成後の全体の境界ボックスを再計算
        Rect combinedBounds = CalculateBounds(combinedStrokes);
        
        // ラベルの描画位置を計算:
        // 合成漢字の左端から左にオフセットし、中央Y座標に配置する
        float labelX = combinedBounds.xMin - 1.5f; 
        float labelY = combinedBounds.center.y;    
        
        // ラベル描画位置は、合成漢字の中心 (0, 0) を基準としたローカル座標
        Vector3 labelPosition = new Vector3(labelX, labelY, 0);

        // FKStrokeImageGeneratorに選択肢ラベルの描画を依頼する (optionIndex + 1 が ①, ②, ③ になる)
        strokeGenerator.CreateOptionLabel(optionIndex + 1, labelPosition); 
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
}