using System;
using UnityEngine;

namespace RevelarFuncoes
{
    // Desenha um escudo com um "check" por codigo (sem arquivos de imagem).
    public static class Icone
    {
        private static Sprite _escudo;

        public static Sprite Escudo
        {
            get
            {
                if (_escudo == null) _escudo = Criar();
                return _escudo;
            }
        }

        private static float DistSeg(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            float cx = ax + t * dx, cy = ay + t * dy;
            return Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
        }

        private static float MetadeLargura(float v)
        {
            if (v < -0.9f || v > 0.85f) return -1f;
            if (v >= 0.1f) return 0.62f;
            float t = (v + 0.9f) / 1.0f;                 // 0 (ponta) -> 1 (topo reto)
            return 0.62f * Mathf.Pow(t, 0.6f);
        }

        private static Sprite Criar()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];

            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f;
                    float v = (y + 0.5f) / n * 2f - 1f;

                    Color32 c = new Color32(0, 0, 0, 0);
                    float hw = MetadeLargura(v);
                    if (hw > 0f && Mathf.Abs(u) <= hw)
                    {
                        float hwInterno = MetadeLargura(v - 0.0f) - 0.09f;
                        bool borda = Mathf.Abs(u) > hwInterno || v > 0.76f || v < -0.82f;
                        c = borda ? new Color32(255, 255, 255, 255) : new Color32(150, 150, 150, 255);

                        // check (certinho) no meio
                        float d1 = DistSeg(u, v, -0.30f, 0.00f, -0.08f, -0.28f);
                        float d2 = DistSeg(u, v, -0.08f, -0.28f, 0.32f, 0.38f);
                        if (Mathf.Min(d1, d2) < 0.075f) c = new Color32(255, 255, 255, 255);
                    }
                    px[y * n + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave | HideFlags.DontUnloadUnusedAsset;

            var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave | HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }
    }
}
