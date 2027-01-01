using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 程式畫的圓角框、三角形、勾叉（快取）
public static class Shapes
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Sprite Make(int w, int h, float border, Func<float, float, Color> pixel)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel(x + 0.5f, h - y - 0.5f); // 座標原點在左上
        t.SetPixels(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
    }

    // 九宮格圓角框
    public static Sprite Box(Color bg, Color edge, int width, int radius)
    {
        string key = $"{(Color32)bg}{(Color32)edge}{width},{radius}";
        if (cache.TryGetValue(key, out var s) && s) return s;
        int b = Mathf.Max(radius, width) + 1;
        int n = b * 2 + 2;
        s = Make(n, n, b, (x, y) =>
        {
            float qx = Mathf.Abs(x - n / 2f) - (n / 2f - radius);
            float qy = Mathf.Abs(y - n / 2f) - (n / 2f - radius);
            float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
            var c = Color.Lerp(bg, edge, Mathf.Clamp01(d + width + 0.5f));
            c.a *= Mathf.Clamp01(0.5f - d);
            return c;
        });
        return cache[key] = s;
    }

    public static Sprite Triangle(Color color)
    {
        if (cache.TryGetValue("tri", out var s) && s) return s;
        s = Make(36, 24, 0, (x, y) =>
        {
            float half = 18f * (24 - y) / 24f;
            var c = color;
            c.a = Mathf.Clamp01(half - Mathf.Abs(x - 18) + 0.5f);
            return c;
        });
        return cache["tri"] = s;
    }

    // 80×80 的白色勾或叉
    public static Sprite Mark(bool right)
    {
        string key = right ? "v" : "x";
        if (cache.TryGetValue(key, out var s) && s) return s;
        var segs = right
            ? new[] { new Vector4(-20, 2, -6, 17), new Vector4(-6, 17, 22, -14) }
            : new[] { new Vector4(-17, -17, 17, 17), new Vector4(17, -17, -17, 17) };
        s = Make(80, 80, 0, (x, y) =>
        {
            var p = new Vector2(x - 40, y - 40);
            float d = 999;
            foreach (var g in segs)
            {
                var a = new Vector2(g.x, g.y);
                var ab = new Vector2(g.z, g.w) - a;
                d = Mathf.Min(d, (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).magnitude);
            }
            return new Color(1, 1, 1, Mathf.Clamp01(5.5f - d + 0.5f));
        });
        return cache[key] = s;
    }
}

// 文字描邊：往十六個方向各疊一份
public class TextStroke : BaseMeshEffect
{
    public Color32 color;
    public float size = 6;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        var src = new List<UIVertex>();
        vh.GetUIVertexStream(src);
        var all = new List<UIVertex>(src.Count * 17);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            var off = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * size;
            foreach (var v0 in src)
            {
                var v = v0;
                v.position += off;
                v.color = color;
                all.Add(v);
            }
        }
        all.AddRange(src);
        vh.Clear();
        vh.AddUIVertexTriangleStream(all);
    }
}

// 培養皿滑過放大
public class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    float target = 1;
    public void OnPointerEnter(PointerEventData e) => target = 1.06f;
    public void OnPointerExit(PointerEventData e) => target = 1;
    void Update()
    {
        float s = Mathf.MoveTowards(transform.localScale.x, target, Time.deltaTime * 0.6f);
        transform.localScale = new Vector3(s, s, 1);
    }
}
