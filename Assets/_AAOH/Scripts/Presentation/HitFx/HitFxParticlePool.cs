using UnityEngine;

namespace AAOH.Presentation.HitFx
{
    public enum HitFxParticleShape
    {
        Pixel = 0,
        Diamond = 1,
        FlameTeardrop = 2,
        Plus = 3,
        RectShard = 4,
        Ray = 5,
        Sparkle = 6,
        Ring = 7
    }

    public struct HitFxParticle
    {
        public bool Active;
        public HitFxParticleShape Shape;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Gravity;
        public float Age;
        public float Lifetime;
        public int SizePx;
        public int TailPx;
        public float Param;
        public Color32 ColorA;
        public Color32 ColorB;
        public Color32 ColorC;
    }

    /// <summary>
    /// Fixed-capacity pooled particle engine enforcing hard limit <= Config.MaxParticles (150) (§6.6).
    /// Zero per-frame heap allocations.
    /// </summary>
    public sealed class HitFxParticlePool
    {
        private readonly HitFxParticle[] _pool;
        private readonly int _capacity;
        private int _activeCount;

        public int ActiveCount => _activeCount;
        public int Capacity => _capacity;

        public HitFxParticlePool(int capacity = 150)
        {
            _capacity = Mathf.Clamp(capacity, 1, 150);
            _pool = new HitFxParticle[_capacity];
        }

        public void Clear()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i].Active = false;
            }
            _activeCount = 0;
        }

        public bool Spawn(in HitFxParticle p, int maxParticlesLimit)
        {
            int cap = Mathf.Min(_capacity, Mathf.Max(1, maxParticlesLimit));
            if (_activeCount >= cap)
            {
                return false;
            }

            for (int i = 0; i < cap; i++)
            {
                if (!_pool[i].Active)
                {
                    _pool[i] = p;
                    _pool[i].Active = true;
                    _pool[i].Age = 0f;
                    _activeCount++;
                    return true;
                }
            }

            return false;
        }

        public void Update(float dt)
        {
            if (_activeCount == 0 || dt <= 0f) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) continue;

                _pool[i].Age += dt;
                if (_pool[i].Age >= _pool[i].Lifetime)
                {
                    _pool[i].Active = false;
                    _activeCount--;
                    continue;
                }

                _pool[i].Vy += _pool[i].Gravity * dt;
                _pool[i].X += _pool[i].Vx * dt;
                _pool[i].Y += _pool[i].Vy * dt;
            }
        }

        public void Draw(HitFxPixelCanvas canvas, bool reduceFlashing = false)
        {
            if (canvas == null || _activeCount == 0) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) continue;
                ref readonly HitFxParticle p = ref _pool[i];

                int px = Mathf.RoundToInt(p.X);
                int py = Mathf.RoundToInt(p.Y);
                float lifeFrac = p.Lifetime > 0.001f ? Mathf.Clamp01(p.Age / p.Lifetime) : 1f;

                // Stepped palette fade per §6.1 (no smooth alpha): shrink size or step darker colour
                Color32 primary = lifeFrac > 0.72f ? p.ColorC : (lifeFrac > 0.35f ? p.ColorB : p.ColorA);
                int curSize = lifeFrac > 0.78f ? Mathf.Max(1, p.SizePx / 2) : p.SizePx;

                switch (p.Shape)
                {
                    case HitFxParticleShape.Pixel:
                        canvas.FillRect(px, py, Mathf.Max(1, curSize), Mathf.Max(1, curSize), primary);
                        break;

                    case HitFxParticleShape.Diamond:
                        canvas.DrawDiamond(px, py, Mathf.Max(1, curSize / 2), p.ColorC, p.ColorB, p.ColorA);
                        break;

                    case HitFxParticleShape.FlameTeardrop:
                    {
                        // Pixel teardrop with dark-red/amber edge + trailing horizontal/vertical smear (REF-5)
                        int body = Mathf.Max(2, curSize);
                        canvas.FillRect(px - body / 2, py - body / 2, body, body, p.ColorC);
                        if (body >= 3)
                        {
                            canvas.FillRect(px - (body - 2) / 2, py - (body - 2) / 2, Mathf.Max(1, body - 1), Mathf.Max(1, body - 1), p.ColorB);
                            canvas.SetPixel(px, py, p.ColorA);
                        }
                        if (p.TailPx > 0)
                        {
                            int dir = p.Vx >= 0f ? -1 : 1;
                            int tailLen = Mathf.Max(1, Mathf.RoundToInt(p.TailPx * (1f - lifeFrac * 0.6f)));
                            canvas.DrawLine(px, py, px + dir * tailLen, py, p.ColorC, 1);
                            canvas.SetPixel(px + dir * (tailLen / 2), py, p.ColorB);
                        }
                        break;
                    }

                    case HitFxParticleShape.Plus:
                        canvas.DrawPlusFlare(px, py, Mathf.Max(1, curSize), p.ColorB, p.ColorA);
                        break;

                    case HitFxParticleShape.RectShard:
                        canvas.FillRect(px - 1, py - curSize / 2, 3, Mathf.Max(3, curSize + 2), p.ColorB);
                        canvas.DrawLine(px, py - curSize / 2, px, py + curSize / 2, p.ColorA, 1);
                        break;

                    case HitFxParticleShape.Ray:
                    {
                        float angle = p.Param;
                        float len = Mathf.Max(3f, p.TailPx * (1f - lifeFrac * 0.35f));
                        int x1 = Mathf.RoundToInt(px + Mathf.Cos(angle) * len);
                        int y1 = Mathf.RoundToInt(py + Mathf.Sin(angle) * len);
                        canvas.DrawLine(px, py, x1, y1, primary, Mathf.Max(1, curSize));
                        break;
                    }

                    case HitFxParticleShape.Sparkle:
                    {
                        float grow = lifeFrac < 0.5f ? lifeFrac * 2f : (1f - lifeFrac) * 2f;
                        int rad = Mathf.Max(1, Mathf.RoundToInt(p.SizePx * grow));
                        bool diag = !reduceFlashing && ((Mathf.FloorToInt(p.Age * 10f) & 1) == 1);
                        canvas.DrawSparkle4Pt(px, py, rad, diag, p.ColorB, p.ColorA);
                        break;
                    }

                    case HitFxParticleShape.Ring:
                    {
                        int r = Mathf.Max(2, Mathf.RoundToInt(p.Param * lifeFrac));
                        canvas.DrawCircleOutline(px, py, r, primary);
                        break;
                    }
                }
            }
        }
    }
}
