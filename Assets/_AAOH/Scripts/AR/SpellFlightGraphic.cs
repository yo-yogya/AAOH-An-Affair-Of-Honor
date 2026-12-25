using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace AAOH.AR
{
    // One isolated overlay mesh for both casters. Project world anchors every frame so
    // tabletop gestures and AR camera motion cannot separate a bolt from its target.
    public sealed partial class SpellFlightGraphic : Graphic
    {
        private enum Shape { Glow, Dot, Point, Flame, Water, Shard, Rock, Card, Ring, Crescent, Ribbon, Ember, Plume, Smoke }
        private enum Form { Fire, Meteor, Stone, Water, Ice, Beam, Wave, Mist, Bolt, Wind, Light, Card, Ward }
        private readonly struct Style
        {
            public readonly Form Form;
            public readonly Color Hue, Edge;
            public readonly float Size, Bend;
            public Style(Form form, uint hue, uint edge, float size = 1, float bend = 1)
            {
                Form = form;
                Hue = Rgb(hue);
                Edge = Rgb(edge);
                Size = size;
                Bend = bend;
            }
        }

        private static Color Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        private static Style Describe(string id)
        {
            switch (id)
            {
                case "FIREBALL": return new Style(Form.Fire, 0xff3004, 0xffb122);
                case "BURN_LIFE": return new Style(Form.Fire, 0xd90735, 0xff5527, 1.08f, -1);
                case "ROYAL_INFERNO": return new Style(Form.Fire, 0xff2400, 0xffdf52, 1.34f, 1.18f);
                case "FLAME_LEGION": return new Style(Form.Fire, 0xff4003, 0xffbc34, .78f);
                case "VOLCANIC_ASTEROID": return new Style(Form.Meteor, 0xff3805, 0xffb21c, 1.32f, 1.42f);
                case "GROUND_FALL": return new Style(Form.Stone, 0xf16a22, 0xffcd70, 1.16f, -.85f);
                case "AQUA_IMPACT": return new Style(Form.Water, 0x048cff, 0x64faff);
                case "AURORA_BEAM": return new Style(Form.Beam, 0x796aff, 0x50ffeb, .88f, .32f);
                case "BLIZZARD": return new Style(Form.Ice, 0x469cff, 0xd3ffff, 1.08f);
                case "QUICK_FREEZE": return new Style(Form.Ice, 0x30bcff, 0xc2feff, .84f, -.47f);
                case "FROZEN_HEAT": return new Style(Form.Ice, 0x26d4ff, 0xff702b, 1.05f);
                case "FROZEN_WOOD": return new Style(Form.Ice, 0x18a78d, 0xb1ffff, 1.03f, -.85f);
                case "STEAM": return new Style(Form.Mist, 0x3b9ac4, 0xffebce, 1.03f);
                case "SURF": return new Style(Form.Wave, 0x046df8, 0x71ffff, 1.2f, -.61f);
                case "ELECTRIC_BULLET": return new Style(Form.Bolt, 0x8960ff, 0x7ffbff, .74f, .33f);
                case "ELECTRO_SWAMP": return new Style(Form.Bolt, 0x2154ff, 0x47ffad, 1.05f, -1);
                case "HEAL_LIGHTNING": return new Style(Form.Bolt, 0x288eff, 0x92ffcc, .93f);
                case "LIGHTNING": return new Style(Form.Bolt, 0x7336ff, 0x94ddff, 1.10f, .64f);
                case "VOLT_WAVE": return new Style(Form.Wave, 0x883aff, 0x50eaff, 1.03f);
                case "GUST": return new Style(Form.Wind, 0x52bda9, 0xd9fffb, .98f, -1.22f);
                case "SOLAR_BEAM": return new Style(Form.Beam, 0xff8518, 0xffed86, 1.15f, .17f);
                case "FLASHING_LIGHT": return new Style(Form.Light, 0xffb12c, 0xffffcf, .95f, -.65f);
                case "DEATH_LIGHT": return new Style(Form.Light, 0x773ea1, 0xffd16a, 1.19f);
                case "BLIND": return new Style(Form.Card, 0x6336f4, 0xffdc78, 1.13f);
                case "STRUGGLE": return new Style(Form.Card, 0xb91d57, 0xffbe62, 1.01f, -.89f);
                case "SUFFOCATING_GAS": return new Style(Form.Card, 0x7330ae, 0x80ffba, 1.15f, 1.2f);
                case "BLUFF": return new Style(Form.Ward, 0x8235ff, 0xffdd70);
                case "FIRE_CLOAK": return new Style(Form.Ward, 0xff3807, 0xffce54);
                case "SPROUT": return new Style(Form.Ward, 0x48db65, 0xf5ff95);
                case "BAPTISE": return new Style(Form.Ward, 0xffcd52, 0xfff9d8);
                default: return new Style(Form.Light, 0xab81ff, 0xffed97);
            }
        }

        private struct Flight
        {
            public SpellSO Spell;
            public Style Style;
            public bool Incoming, Miss, Blocked, Critical, Quiet;
            public float Start, Duration, ImpactTime;
            public Vector2 Target;
            public bool Arrived;
            public DamageDealtEvent? Damage;
        }

        private const float Release = .23f;
        private readonly List<Flight> flights = new List<Flight>(4);
        private Material flightMaterial;
        private VertexHelper mesh;
        private float clock, age;
        private Vector2 extent;
        public bool Traveling { get; private set; }
        internal bool HasFlights => flights.Count != 0;
        internal event System.Action<DamageDealtEvent> DamageArrived;
        internal event System.Action OpponentContact;

        internal static SpellFlightGraphic Create(Shader shader)
        {
            var root = new GameObject("Spell flights", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer));
            var layer = root.GetComponent<Canvas>();
            layer.renderMode = RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder = -10;
            layer.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var graphic = root.AddComponent<SpellFlightGraphic>();
            graphic.raycastTarget = false;
            graphic.flightMaterial = new Material(shader);
            graphic.material = graphic.flightMaterial;
            return graphic;
        }

        protected override void OnDestroy()
        {
            if (flightMaterial != null) Destroy(flightMaterial);
            base.OnDestroy();
        }

        internal float Launch(SpellSO spell, CombatantId caster, bool miss, float duration,
            bool blocked, bool critical, bool quiet)
        {
            Style style = Describe(spell.SpellId);
            bool incoming = caster == CombatantId.Opponent;
            float impactTime = miss || style.Form == Form.Ward ? 0 :
                incoming ? 1.08f : spell.BaseDamage >= 200 || critical ? 1.85f : 1.52f;
            flights.Add(new Flight
            {
                Spell = spell, Style = style, Incoming = incoming,
                ImpactTime = impactTime, Blocked = blocked, Critical = critical, Quiet = quiet,
                Duration = duration, Start = clock, Miss = miss, Target = new Vector2(.5f,.56f)
            });
            Traveling = true;
            return impactTime;
        }

        internal bool DeferDamage(DamageDealtEvent damage)
        {
            for (int i = flights.Count-1; i >= 0; --i)
            {
                Flight f = flights[i];
                if (f.Arrived || f.Miss || f.Damage.HasValue || f.Spell != damage.SourceSpell ||
                    f.Incoming != (damage.Attacker == CombatantId.Opponent)) continue;
                f.Damage = damage;
                f.Blocked = damage.ShieldAbsorbed > 0 && damage.DamageAmount == 0;
                flights[i] = f;
                return true;
            }
            return false;
        }

        internal void ClearFlights()
        {
            flights.Clear();
            clock = 0;
            Traveling = false;
            SetVerticesDirty();
        }

        internal void Tick(Vector3 opponent, float dt)
        {
            if (flights.Count == 0) return;
            clock += dt;
            Camera cam = Camera.main;
            Vector3 vp = cam != null ? cam.WorldToViewportPoint(opponent) : new Vector3(.5f,.56f,1);
            Traveling = false;
            for (int i = flights.Count-1; i >= 0; --i)
            {
                Flight f = flights[i];
                // Ease out small camera/tracking corrections but converge exactly at contact.
                if (vp.z > 0)
                {
                    float follow = 1 - Exp(-dt * 22);
                    if (clock - f.Start <= dt + .0001f || f.Duration - (clock - f.Start) < .04f) follow = 1;
                    f.Target = Vector2.Lerp(f.Target, vp, follow);
                }
                float elapsed = clock - f.Start;
                bool contact = !f.Arrived && elapsed >= f.Duration;
                f.Arrived |= contact;
                Traveling |= !f.Arrived;
                flights[i] = f;
                if (elapsed >= f.Duration + f.ImpactTime) flights.RemoveAt(i);
                if (!contact || f.Miss || f.Style.Form == Form.Ward) continue;
                if (!f.Incoming) OpponentContact?.Invoke();
                if (f.Damage.HasValue) DamageArrived?.Invoke(f.Damage.Value);
            }
            if (flights.Count == 0) clock = 0;
            SetVerticesDirty();
        }

        // Coordinates are in canvas pixels. Up is the long axis of every glyph.
        private void Quad(Shape shape, Vector2 p, Vector2 up, float w, float h, Color tint, float alpha = 1, float variant = 0)
        {
            if (alpha <= .002f || w <= 0 || h <= 0) return;
            Vector2 u = up*h, v = new Vector2(up.y,-up.x)*w;
            int k = mesh.currentVertCount;
            UIVertex vertex = UIVertex.simpleVert;
            tint.a = Clamp01(alpha);
            vertex.color = tint;
            vertex.uv1 = new Vector4((int)shape,age,variant,0);
            vertex.position = p-v-u; vertex.uv0 = new Vector2(-1,-1); mesh.AddVert(vertex);
            vertex.position = p-v+u; vertex.uv0 = new Vector2(-1,1); mesh.AddVert(vertex);
            vertex.position = p+v+u; vertex.uv0 = new Vector2(1,1); mesh.AddVert(vertex);
            vertex.position = p+v-u; vertex.uv0 = new Vector2(1,-1); mesh.AddVert(vertex);
            mesh.AddTriangle(k,k+1,k+2);
            mesh.AddTriangle(k,k+2,k+3);
        }

        private void Glow(Vector2 p, float radius, Color color, float opacity) =>
            Quad(Shape.Glow,p,Vector2.up,radius,radius,color,opacity);

        private void Stroke(Vector2 a, Vector2 b, float w, Color c, float alpha)
        {
            Vector2 delta = b-a;
            Quad(Shape.Ribbon,(a+b)*.5f,delta.normalized,w,delta.magnitude*.68f,c,alpha);
        }

        private static Vector2 Dir(float a) => new Vector2(Sin(a),Cos(a));
        private static float Seed(int i) => Repeat(Sin(i*43.77f)*168.73f,1);
        private static Vector2 Path(Vector2 start, Vector2 end, Vector2 bow, float u) =>
            Vector2.LerpUnclamped(start,end,u) + bow*(4*u*(1-u));

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh = vh;
            extent = rectTransform.rect.size;
            foreach (Flight f in flights) Draw(f);
            mesh = null;
        }

        private void Draw(Flight f)
        {
            age = clock - f.Start;
            Style s = f.Style;
            string id = f.Spell.SpellId;
            Vector2 foe = Vector2.Scale(f.Target - Vector2.one*.5f,extent);
            Vector2 hand = Vector2.Scale(new Vector2(f.Incoming ? 0 : -.12f, f.Incoming ? -.16f : -.21f),extent);
            Vector2 start = f.Incoming ? foe : hand, end = f.Incoming ? hand : foe;
            float unit = Min(extent.x, extent.y);
            float t = Clamp01(age / f.Duration);
            float u = Lerp(t, SmoothStep(0, 1, t), .46f);
            float fade = Clamp01((age-f.Duration)/Release);
            float r = unit*.057f*s.Size*Lerp(.82f,1.18f,f.Incoming ? u : 1-u);
            if (s.Form == Form.Ward)
            {
                Ward(id,start,r,s,t);
                return;
            }
            if (f.Miss) end += new Vector2(.39f,.077f)*unit;
            Vector2 bow = new Vector2((f.Incoming ? -.13f : .107f)*s.Bend,.053f*Abs(s.Bend))*unit;
            Vector2 p = Path(start,end,bow,u);
            Vector2 forward = (end-start+bow*(4-8*u)).normalized;
            Vector2 right = new Vector2(forward.y,-forward.x);
            float a = SmoothStep(0,1,Clamp01(t*6))*(1-fade);
            if (f.Miss) a *= Clamp01((1-t)*4);
            if (s.Form == Form.Bolt)
            {
                // Stepped leader follows the hand. Keep the same forks as the tip advances.
                float length = id == "ELECTRIC_BULLET" ? .38f : .97f;
                Vector2 root = Path(start,end,bow,Max(0,u-length*(1-fade)));
                Channel(root,p,r*.087f,s,a,17,18,3);
                Glow(p,r*1.52f,s.Hue,.74f*a);
                Glow(p,r*.67f,s.Edge,a);
                if (id == "ELECTRIC_BULLET")
                    Quad(Shape.Point,p,forward,r*.33f,r*1.04f,Color.white,a);
                if (f.Arrived && f.ImpactTime > 0)
                    DrawImpact(f,end,unit,Clamp01((age-f.Duration)/f.ImpactTime));
                return;
            }
            float tail = s.Form == Form.Beam ? .95f : .54f;
            // The tail catches up after contact while the hit animator takes over.
            Vector2 prev = p;
            for (int i=1; i<=15; i++)
            {
                float k = i/15f;
                float v = Max(0,u-k*tail*(1-fade));
                Vector2 q = Path(start,end,bow,v);
                float width = (1-k)*r;
                Glow(q,width*1.29f,s.Hue,a*.25f);
                if (id == "VOLT_WAVE")
                    q += right*(Sin(i*4.6f + age*10)*.44f + Sin(i*2.13f-age*7)*.19f)*r*(1-k);
                Stroke(prev,q,width*.32f,s.Hue,a);
                Stroke(prev,q,width*(s.Form == Form.Beam ? .22f : .092f),s.Edge,a);
                if (s.Form == Form.Beam)
                    Stroke(prev,q,width*.062f,Color.white,a);
                if (i%2==0)
                {
                    Vector2 dust = q+right*(Sin(31*k+age*13)*r*(.44f+k));
                    Quad(Shape.Point,dust,forward,.055f*r,.21f*r,s.Edge,a*(1-k));
                    if (s.Form == Form.Mist || id == "SUFFOCATING_GAS")
                        Glow(dust,r*.97f,s.Edge,.52f*a*(1-k));
                    if (s.Form == Form.Fire || s.Form == Form.Meteor)
                        Quad(Shape.Flame,q,forward,width*.68f,width*1.32f,s.Hue,a*(1-k));
                }
                prev = q;
                if (v <= 0) break;
            }
            // Keep the core at the contact point while the wake contracts into it.
            if (fade < 1)
            {
                Glow(p,r*2.18f,s.Hue,a*.62f);
                Head(id,s,p,forward,right,r*(.45f+.55f*Clamp01(t*6)),a,u);
            }
            if (f.Arrived && f.ImpactTime > 0)
                DrawImpact(f, end, unit, Clamp01((age-f.Duration)/f.ImpactTime));
        }

        private void Head(string id, Style s, Vector2 p, Vector2 d, Vector2 side, float r, float a, float u)
        {
            Color h = s.Hue, e = s.Edge;
            switch (s.Form)
            {
                case Form.Fire:
                case Form.Meteor:
                case Form.Stone:
                    if (id == "FLAME_LEGION" || s.Form == Form.Stone)
                    {
                        for (int i=-1; i<=1; i+=2)
                        {
                            Vector2 wing = p + (side*i*1.55f-d*.63f)*r*Sin(PI*u);
                            Quad(s.Form == Form.Stone ? Shape.Rock : Shape.Flame,wing,d,r*.58f,r*.97f,h,a);
                        }
                    }
                    if (s.Form != Form.Stone)
                        Quad(Shape.Flame,p-d*r*.6f,d,r*1.02f,r*1.65f,h,a);
                    if (s.Form == Form.Fire)
                        Quad(Shape.Ember,p,d,r*.89f,r*.89f,h,a);
                    if (s.Form != Form.Fire)
                        Quad(Shape.Rock,p,Dir(age*6),r*.91f,r*.88f,h,a);
                    if (id == "ROYAL_INFERNO" || id == "BURN_LIFE")
                        Quad(Shape.Ring,p,d,r*1.24f,r*.86f,e,.85f*a);
                    for (int i=1;i<=10;i++)
                    {
                        float k = Repeat(age*2+Seed(i),1);
                        Vector2 ember = p + (side*Sin(i*32.1f)*(.67f+.8f*k)-d*k*2.18f)*r;
                        Quad(Shape.Point,ember,d,.067f*r,.23f*r,e,a*(1-k));
                    }
                    break;
                case Form.Water:
                case Form.Mist:
                    for (int i=0;i<6;i++)
                    {
                        Vector2 drop = p+Dir(age*7+i*1.047f)*r*(1+Seed(i)*.34f);
                        float size = r*(.13f+.22f*Seed(i));
                        Quad(Shape.Water,drop,d,size,size,h,a);
                    }
                    Quad(Shape.Water,p,d,r,r,h,a);
                    Quad(Shape.Crescent,p,Dir(age*9),r*1.33f,r*1.11f,e,a);
                    if (s.Form == Form.Mist) Glow(p,r*1.8f,e,.79f*a);
                    break;
                case Form.Ice:
                    if (id == "FROZEN_HEAT") Quad(Shape.Flame,p-d*r,d,r*1.08f,r*1.64f,e,a);
                    int count = id == "BLIZZARD" ? 7 : id == "FROZEN_WOOD" ? 3 : 1;
                    for (int i=1;i<count;i++)
                    {
                        Vector2 radial = Dir(i*2*PI/(count-1)+age*5);
                        Vector2 offset = radial*r*1.14f*Sin(PI*u);
                        Quad(Shape.Shard,p+offset,(d+radial*.5f).normalized,r*.29f,r*.74f,h,a);
                    }
                    Quad(Shape.Shard,p,d,r*.68f,r*1.49f,h,a);
                    break;
                case Form.Wave:
                case Form.Wind:
                    for (int i=0;i<3;i++)
                    {
                        float k = i*.38f;
                        Vector2 axis = s.Form == Form.Wind ? Dir(age*7+i*2.09f) : d;
                        Quad(Shape.Crescent,p-d*r*k,axis,r*(1.5f-k),r*(1-k*.6f),i==1?h:e,a);
                    }
                    break;
                case Form.Card:
                    Quad(Shape.Card,p,Dir(.34f+u*6.28f),r*.82f,r*1.18f,Color.white,a,id=="STRUGGLE" ? 1 : 0);
                    break;
                case Form.Beam:
                case Form.Light:
                    Quad(Shape.Ring,p,d,r,r,e,a);
                    for(int i=0;i<4;i++)
                        Quad(Shape.Point,p,Dir(age*3+i*PI*.25f),r*.15f,r*(i%2==0 ? 1.52f : .88f),e,a);
                    Quad(Shape.Dot,p,d,r*.52f,r*.52f,id=="DEATH_LIGHT"?h:Color.white,a);
                    break;
            }
        }

        private void Ward(string id, Vector2 p, float r, Style s, float t)
        {
            float opacity = Sin(PI*t);
            float radius = r*(.62f+1.07f*t);
            Glow(p,r*2,s.Hue,opacity*.73f);
            Quad(Shape.Ring,p,Vector2.up,radius,radius*.62f,s.Edge,opacity);
            for (int i=0;i<6;i++)
            {
                Vector2 dir = Dir(t*2+i*PI/3);
                Vector2 orbit = p+new Vector2(dir.x,dir.y*.62f)*radius;
                Shape glyph = id=="FIRE_CLOAK" ? Shape.Flame : id=="SPROUT" ? Shape.Shard : Shape.Point;
                Quad(glyph,orbit,Vector2.up,r*.29f,r*.58f,s.Hue,opacity);
            }
            if (id=="BLUFF") Quad(Shape.Card,p,Dir(.55f-t),r*.73f,r,Color.white,opacity);
        }
    }
}
