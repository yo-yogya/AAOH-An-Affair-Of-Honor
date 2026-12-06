using System;
using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    /// <summary>
    /// Nearest-neighbor logical pixel buffer (RGBA32, FilterMode.Point) for crisp retro pixel shapes (§6.1).
    /// Zero per-frame heap allocations once initialized or resized.
    /// </summary>
    public sealed class HitFxPixelCanvas
    {
        private Color32[] _pixels;
        private Texture2D _texture;
        private int _width;
        private int _height;
        private bool _dirty;

        public int Width => _width;
        public int Height => _height;
        public Texture2D Texture => _texture;

        public HitFxPixelCanvas(int width = 320, int height = 160)
        {
            EnsureSize(width, height);
        }

        public void EnsureSize(int width, int height)
        {
            width = Mathf.Clamp(width, 64, 640);
            height = Mathf.Clamp(height, 64, 640);
            if (_width == width && _height == height && _texture != null && _pixels != null)
            {
                return;
            }

            _width = width;
            _height = height;
            _pixels = new Color32[width * height];

            if (_texture != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_texture);
                else UnityEngine.Object.DestroyImmediate(_texture);
            }

            _texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Tex_AAOH_HitFxLogicalCanvas"
            };
            _dirty = true;
            Clear();
        }

        public void Clear()
        {
            if (_pixels == null) return;
            Array.Clear(_pixels, 0, _pixels.Length);
            _dirty = true;
        }

        public void Commit()
        {
            if (!_dirty || _texture == null || _pixels == null) return;
            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);
            _dirty = false;
        }

        public void Destroy()
        {
            if (_texture != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_texture);
                else UnityEngine.Object.DestroyImmediate(_texture);
                _texture = null;
            }
            _pixels = null;
        }

        public void SetPixel(int x, int y, Color32 color)
        {
            if ((uint)x >= (uint)_width || (uint)y >= (uint)_height || color.a == 0)
            {
                return;
            }
            _pixels[y * _width + x] = color;
            _dirty = true;
        }

        public void FillRect(int x, int y, int w, int h, Color32 color)
        {
            if (color.a == 0 || w <= 0 || h <= 0) return;
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(_width, x + w);
            int y1 = Mathf.Min(_height, y + h);
            for (int py = y0; py < y1; py++)
            {
                int row = py * _width;
                for (int px = x0; px < x1; px++)
                {
                    _pixels[row + px] = color;
                }
            }
            _dirty = true;
        }

        public void DrawLine(int x0, int y0, int x1, int y1, Color32 color, int thickness = 1)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int half = thickness > 1 ? thickness / 2 : 0;

            while (true)
            {
                if (thickness <= 1)
                {
                    SetPixel(x0, y0, color);
                }
                else
                {
                    FillRect(x0 - half, y0 - half, thickness, thickness, color);
                }

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        public void DrawCircleOutline(int cx, int cy, int radius, Color32 color)
        {
            if (radius <= 0)
            {
                SetPixel(cx, cy, color);
                return;
            }

            int x = radius;
            int y = 0;
            int err = 1 - x;
            while (x >= y)
            {
                SetPixel(cx + x, cy + y, color);
                SetPixel(cx + y, cy + x, color);
                SetPixel(cx - y, cy + x, color);
                SetPixel(cx - x, cy + y, color);
                SetPixel(cx - x, cy - y, color);
                SetPixel(cx - y, cy - x, color);
                SetPixel(cx + y, cy - x, color);
                SetPixel(cx + x, cy - y, color);
                y++;
                if (err < 0)
                {
                    err += 2 * y + 1;
                }
                else
                {
                    x--;
                    err += 2 * (y - x) + 1;
                }
            }
        }

        public void DrawFilledCircle(int cx, int cy, int radius, Color32 color)
        {
            if (radius <= 0)
            {
                SetPixel(cx, cy, color);
                return;
            }
            int r2 = radius * radius;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy <= r2)
                    {
                        SetPixel(cx + dx, cy + dy, color);
                    }
                }
            }
        }

        public void DrawDiamond(int cx, int cy, int halfSize, Color32 outerColor, Color32 innerColor, Color32 coreColor)
        {
            if (halfSize <= 1)
            {
                SetPixel(cx, cy, coreColor);
                SetPixel(cx - 1, cy, outerColor);
                SetPixel(cx + 1, cy, outerColor);
                SetPixel(cx, cy - 1, outerColor);
                SetPixel(cx, cy + 1, outerColor);
                return;
            }

            for (int dy = -halfSize; dy <= halfSize; dy++)
            {
                int span = halfSize - Mathf.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    int manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);
                    Color32 col = manhattan == halfSize
                        ? outerColor
                        : (manhattan <= Mathf.Max(0, halfSize - 2) ? coreColor : innerColor);
                    SetPixel(cx + dx, cy + dy, col);
                }
            }
        }

        public void DrawPlusFlare(int cx, int cy, int armLen, Color32 outerColor, Color32 coreColor)
        {
            for (int d = -armLen; d <= armLen; d++)
            {
                Color32 col = Mathf.Abs(d) <= Mathf.Max(1, armLen / 3) ? coreColor : outerColor;
                SetPixel(cx + d, cy, col);
                SetPixel(cx, cy + d, col);
            }
        }

        public void DrawSparkle4Pt(int cx, int cy, int radius, bool diagonal, Color32 edgeColor, Color32 coreColor)
        {
            if (!diagonal)
            {
                DrawPlusFlare(cx, cy, radius, edgeColor, coreColor);
                SetPixel(cx - 1, cy - 1, edgeColor);
                SetPixel(cx + 1, cy - 1, edgeColor);
                SetPixel(cx - 1, cy + 1, edgeColor);
                SetPixel(cx + 1, cy + 1, edgeColor);
            }
            else
            {
                for (int d = -radius; d <= radius; d++)
                {
                    Color32 col = Mathf.Abs(d) <= 1 ? coreColor : edgeColor;
                    SetPixel(cx + d, cy + d, col);
                    SetPixel(cx + d, cy - d, col);
                }
                SetPixel(cx, cy, coreColor);
            }
        }

        public void Draw8PointStar(int cx, int cy, int radius, Color32 fillCol, Color32 outlineCol)
        {
            int diag = Mathf.Max(2, Mathf.RoundToInt(radius * 0.68f));
            DrawLine(cx - radius, cy, cx + radius, cy, outlineCol, 3);
            DrawLine(cx, cy - radius, cx, cy + radius, outlineCol, 3);
            DrawLine(cx - diag, cy - diag, cx + diag, cy + diag, outlineCol, 2);
            DrawLine(cx - diag, cy + diag, cx + diag, cy - diag, outlineCol, 2);

            DrawLine(cx - radius + 1, cy, cx + radius - 1, cy, fillCol, 1);
            DrawLine(cx, cy - radius + 1, cx, cy + radius - 1, fillCol, 1);
            DrawLine(cx - diag + 1, cy - diag + 1, cx + diag - 1, cy + diag - 1, fillCol, 1);
            DrawLine(cx - diag + 1, cy + diag - 1, cx + diag - 1, cy - diag + 1, fillCol, 1);
            FillRect(cx - 2, cy - 2, 5, 5, fillCol);
        }

        public void DrawSteppedPolyline(Vector2Int[] points, int count, int thickness, Color32 edgeColor, Color32 coreColor)
        {
            if (points == null || count < 2) return;
            for (int i = 0; i < count - 1; i++)
            {
                DrawLine(points[i].x, points[i].y, points[i + 1].x, points[i + 1].y, edgeColor, thickness);
            }
            for (int i = 0; i < count - 1; i++)
            {
                DrawLine(points[i].x, points[i].y, points[i + 1].x, points[i + 1].y, coreColor, 1);
            }
        }
    }
}
