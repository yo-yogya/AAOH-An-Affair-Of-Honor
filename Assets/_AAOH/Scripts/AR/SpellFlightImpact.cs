using UnityEngine;
using static UnityEngine.Mathf;

namespace AAOH.AR
{
    public sealed partial class SpellFlightGraphic
    {
        private static float Envelope(float t, float rise, float fall) =>
            SmoothStep(0, 1, t / rise) * (1 - SmoothStep(0, 1, (t - fall) / (1 - fall)));

        private static float Out(float t)
        {
            float rem = 1 - Clamp01(t);
            return 1 - rem * rem * rem;
        }

        // Contact, elemental follow-through and dissipation share the projectile's mesh
        // and palette. Every trajectory is a function of elapsed time, including debris.
        private void DrawImpact(in Flight f, Vector2 p, float unit, float t)
        {
            Style s = f.Style;
            float r = unit * (f.Incoming ? .154f : .175f) * Lerp(1, s.Size, .62f);
            if (f.Critical) r *= 1.14f;
            float a = f.Quiet ? .54f : 1;
            Color edge = f.Blocked ? Rgb(0xffdc90) : s.Edge;
            string id = f.Spell.SpellId;
            float shock = Envelope(t, .04f, .13f) * (1 - SmoothStep(0, 1, t / .46f));
            float radius = r * (.16f + Out(t * 2.3f));
            Glow(p, r * 1.37f, s.Hue, a * .43f * Envelope(t, .07f, .32f));
            if (f.Blocked || s.Form == Form.Light || s.Form == Form.Beam || s.Form == Form.Card)
                Quad(Shape.Ring, p, Vector2.up, radius, radius, edge, shock * a * .7f);

            if (f.Blocked)
            {
                // A shield catches and disperses the energy. No elemental eruption.
                float shield = Envelope(t, .09f, .31f);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 v = Dir(i * PI / 3);
                    Stroke(p + v * r, p + Dir((i + 1) * PI / 3) * r, r * .041f, edge, a * shield);
                    Quad(Shape.Point, p + v * r, v, r * .048f, r * .16f, edge, a * shield);
                }
                return;
            }

            switch (s.Form)
            {
                case Form.Fire:
                case Form.Meteor:
                case Form.Stone:
                    Eruption(p, r, s, t, a, id);
                    break;
                case Form.Ice:
                    Fracture(p, r, s, t, a, id);
                    break;
                case Form.Bolt:
                    Discharge(p, r, s, t, a, id);
                    break;
                case Form.Wave when id == "VOLT_WAVE":
                    Discharge(p, r, s, t, a, id);
                    break;
                case Form.Water:
                case Form.Mist:
                case Form.Wave:
                case Form.Wind:
                    Surge(p, r, s, t, a);
                    break;
                case Form.Card:
                    Flourish(p, r, s, t, a, id);
                    break;
                default:
                    Radiance(p, r, s, t, a, id);
                    break;
            }

            if (s.Form == Form.Bolt || id == "VOLT_WAVE") return;
            // Short local glint at contact, never a full-screen flash.
            Glow(p, r * (.36f + .46f * shock), edge, shock * a);
            Quad(Shape.Point, p, Vector2.right, r * .055f, r * 1.4f, edge, shock * a * .78f);
            Quad(Shape.Point, p, Vector2.up, r * .044f, r * .7f, edge, shock * a * .78f);
        }

        private void Eruption(Vector2 p, float r, Style s, float t, float a, string id)
        {
            bool stone = s.Form != Form.Fire;
            Color smoke = Rgb(0x321826);
            for (int i = 0; i < 6; i++)
            {
                float u = Clamp01((t - Seed(i) * .19f) * 1.25f);
                Vector2 billow = p + r * new Vector2((Seed(41+i)-.5f) * (1+u), 1.25f*u-.12f);
                float size = r * (.21f + .62f*u);
                Quad(Shape.Smoke, billow, Vector2.up, size, size, smoke, a*.66f*Envelope(u,.31f,.56f), i);
            }

            // Separate launch times and heights give the fire a spreading crown.
            bool legion = id == "FLAME_LEGION";
            if (id == "ROYAL_INFERNO")
            {
                float crown = a*Envelope(t,.24f,.62f);
                float ring = r*Out(t*3);
                Quad(Shape.Ring,p,Vector2.up,ring,ring,s.Edge,crown*.65f);
                for (int i=-3; i<=3; i++)
                {
                    Vector2 ray = Dir(i*.42f);
                    Quad(Shape.Point,p+ring*ray,ray,r*.076f,r*.35f,s.Edge,crown);
                }
            }
            for (int i = -3; i <= 3; i++)
            {
                if (legion && i%3 != 0) continue;
                float lane = i / 3f;
                float delay = legion ? (lane+1)*.095f : Abs(lane)*.11f;
                float u = Clamp01((t - delay) / (legion ? .79f : .85f));
                float burn = Envelope(u,.15f,.41f);
                float h = r * (1.18f-.49f*Abs(lane)) * (.43f+.57f*burn);
                if (s.Form == Form.Stone) h *= .54f;
                Vector2 axis = Dir(lane*.5f + .075f*Sin(age*6+i));
                if (legion) h *= 1.27f;
                Vector2 root = p + r * new Vector2(lane*(legion ? .93f : .71f)*Out(u*3),
                    -.41f+.34f*u+.17f*lane*lane);
                Glow(root, r*.52f, s.Hue, a*burn*.55f);
                Quad(Shape.Plume, root+axis*h*.62f, axis, r*.42f, h, s.Hue, a*burn, i*4.7f);
                if (legion) Quad(Shape.Ember,root,axis,r*.28f,r*.31f,s.Hue,a*burn);
            }

            Glow(p, r*.85f, s.Edge, a*.74f*Envelope(t,.08f,.2f));
            for (int i = 0; i < 24; i++)
            {
                float u = Clamp01((t-.26f*Seed(i+17))*1.35f);
                float v = Seed(i+3);
                Vector2 dir = Dir((Seed(i+51)-.5f)*3.69f);
                Vector2 delta = dir*(.32f+v)*Out(u*1.44f);
                delta.y += u*(1.4f-u*(stone ? 2.06f : .52f));
                Vector2 pos = p + r * delta;
                float life = a*Envelope(u,.07f,.46f);
                if (stone && i%3 == 0)
                    Quad(Shape.Rock, pos, Dir(u*6+i), r*.128f, r*.17f, s.Hue, life);
                else
                {
                    Glow(pos, r*.108f, s.Hue, life*.75f);
                    Quad(Shape.Point, pos, (dir+Vector2.up*u).normalized, r*.022f, r*(.10f-.06f*u), s.Edge, life);
                }
            }
        }

        private void Fracture(Vector2 p, float r, Style s, float t, float a, string id)
        {
            bool rooted = id == "FROZEN_WOOD";
            bool blizzard = id == "BLIZZARD";
            if (blizzard)
            {
                // A wind-driven sheet of fine sleet behind the heavier glass.
                for (int i=0; i<24; i++)
                {
                    float u = Clamp01((t - Seed(i+92)*.37f)*1.62f);
                    Vector2 drift = new Vector2(2*Seed(i+22)-.6f-.81f*u, 1.37f-2.7f*u);
                    Quad(Shape.Point,p+drift*r,Dir(.29f),.017f*r,.15f*r,s.Edge,a*Envelope(u,.15f,.61f));
                }
            }
            int shards = rooted ? 7 : id == "QUICK_FREEZE" ? 9 : 14;
            for (int i = 0; i < shards; i++)
            {
                float angle = rooted ? (i-3)*.36f : blizzard ? (Seed(i+7)-.5f)*2.72f : 2.39996f*i;
                Vector2 dir = Dir(angle);
                float u = Clamp01((t-.12f*Seed(i+1))*1.17f);
                float life = Envelope(u,.13f,.44f)*a;
                float split = Out((u-.38f)*1.65f);
                Vector2 pos = p + dir*r*(.24f+.45f*Seed(i)+.67f*split)*Out(u*4);
                pos.y -= r*split*split*.49f;
                Vector2 axis = Dir(angle + split*1.5f);
                float size = r*(.23f+Seed(i+9)*.32f)*(.35f+.65f*life);
                if (blizzard)
                {
                    pos.y -= .47f*r;
                    size *= 1.38f;
                }
                if (rooted)
                {
                    pos.y -= .34f*r;
                    size *= 1.55f;
                }
                if (id == "FROZEN_HEAT" && i%2 == 0)
                    Quad(Shape.Flame, pos, dir, size*.39f, size, s.Edge, life);
                else
                    Quad(Shape.Shard, pos, axis, size*.29f, size, s.Hue, life);
                Quad(Shape.Point, pos+axis*size, Vector2.up, r*.031f, r*.12f, Color.white, life);
            }
        }

        private void Surge(Vector2 p, float r, Style s, float t, float a)
        {
            for (int i = 0; i < 4; i++)
            {
                float u = Clamp01((t-i*.07f)*1.35f);
                float radius = r*(.18f+Out(u));
                float opacity = a*Envelope(u,.12f,.3f);
                if (s.Form == Form.Water)
                {
                    // Broken crown of water. The lip curls up, then drops back
                    // through the flattened ripple as the spray falls away.
                    float sign = i%2 == 0 ? 1 : -1;
                    float lift = u*(2.8f-3.23f*u);
                    Vector2 lip = p + r*new Vector2(sign*Out(u)*(.57f+.13f*i),lift-.29f);
                    Vector2 curl = Dir(sign*(1.88f+u*1.53f));
                    Quad(Shape.Crescent,lip,curl,radius*.67f,radius*.58f,s.Hue,opacity);
                    Quad(Shape.Crescent,lip+Vector2.up*.062f*r,curl,radius*.67f,radius*.58f,s.Edge,opacity*.78f);
                    if (i<2) Quad(Shape.Ring,p-Vector2.up*r*.38f,Vector2.up,radius*1.3f,radius*.29f,s.Edge,opacity*.53f);
                    continue;
                }
                bool surf = s.Form == Form.Wave;
                Vector2 normal = surf ? Dir(PI-.33f+u*.52f) : Dir(i*1.62f-u*(s.Form == Form.Wind ? 4.6f : 2.1f));
                if (surf)
                {
                    Vector2 crest = p + Vector2.up*r*(1.84f*u-.12f);
                    Quad(Shape.Crescent,crest,normal,radius*1.26f,radius*.84f,s.Hue,opacity);
                    Quad(Shape.Crescent,crest+Vector2.up*r*.16f,normal,radius*1.24f,radius*.84f,s.Edge,opacity);
                    continue;
                }
                Quad(Shape.Crescent,p,normal,radius,radius*.79f,s.Hue,opacity);
                Quad(Shape.Crescent,p+normal*r*.056f,normal,radius,radius*.79f,s.Edge,opacity*.68f);
            }
            for (int i = 0; i < 17; i++)
            {
                float u = Clamp01((t-.16f*Seed(i))*1.23f);
                Vector2 dir = s.Form == Form.Water ? Dir((Seed(i+3)-.5f)*3.66f) : Dir(i*2.39996f);
                Vector2 pos = p + dir*r*(.49f+Seed(i+1))*Out(u*1.36f);
                pos.y += r*u*(1.28f-u*1.83f);
                if (s.Form == Form.Water) pos.y -= r*(.25f+u*u*1.18f);
                float opacity = a*Envelope(u,.08f,.52f);
                float size = r*(.033f+.075f*Seed(i+5));
                if (s.Form == Form.Mist)
                    Quad(Shape.Smoke,pos,dir,r*.42f,r*.57f,s.Edge,opacity*.54f,i);
                else if (s.Form == Form.Wind)
                    Quad(Shape.Point,pos,new Vector2(-dir.y,dir.x),size*.25f,size*2,s.Edge,opacity);
                else
                    Quad(Shape.Water,pos,dir,size,size*1.33f,s.Hue,opacity);
            }
        }

        private void Discharge(Vector2 p, float r, Style s, float t, float a, string id)
        {
            if (id == "VOLT_WAVE")
            {
                for (int i=0; i<3; i++)
                {
                    float u = Clamp01((t-.12f*i)*1.35f);
                    float size = r*1.2f*Out(u);
                    Quad(Shape.Ring,p,Dir(-.28f),size,size*.58f,s.Edge,Envelope(u,.2f,.36f)*a);
                }
            }
            // The return stroke is brightest on contact. Leave a dim conducting
            // channel as the branches extinguish, without random frame changes.
            float life = (1 - SmoothStep(0,1,t/.83f))*a;
            if (id == "LIGHTNING" || id == "HEAL_LIGHTNING")
            {
                Vector2 cloud = p + new Vector2(-.68f, 3.75f)*r;
                Channel(cloud,p,r*.042f,s,life,31,23,4);
                Glow(p+Vector2.up*r*.67f,r*1.42f,s.Hue,life*.46f);
            }
            bool ground = id == "ELECTRO_SWAMP" || id == "VOLT_WAVE";
            for (int i=0; i<2; i++)
            {
                Vector2 reach = new Vector2(i==0 ? -1.17f : .95f, ground ? -.24f : i==0 ? -.61f : -.38f);
                float span = id == "ELECTRIC_BULLET" ? .71f : ground ? 1.48f : 1;
                Channel(p,p+reach*(span*r*Out(t*5)),r*(ground ? .029f : .019f),s,
                    life*(1-t),63+i*19,10,1);
            }
            Glow(p,r*.71f,s.Edge,life);
            Glow(p,r*.32f,Color.white,life);
        }

        // Layered, tapered channels. Interpolate coarse bends and add short
        // kinks along the path. Secondary leaders branch from actual vertices.
        private void Channel(Vector2 start, Vector2 end, float width, Style s, float a,
            int seed, int steps, int forks)
        {
            Vector2 axis = end-start;
            float length = axis.magnitude;
            if (length < 1 || a < .008f) return;
            Vector2 side = new Vector2(axis.y,-axis.x)/length;
            Vector2 prev = start;
            for (int i=1; i<=steps; i++)
            {
                float k = (float)i/steps;
                int n = seed+i/4;
                float bend = Lerp(Seed(n),Seed(n+1),(i%4)*.25f)-.5f;
                float jitter = Seed(seed*7+i)-.5f + .08f*Sin(age*12+i);
                float offset = (bend*3.9f + jitter*1.72f)*Min(1,Min(i,steps-i)*.62f);
                Vector2 q = start + axis*k + side*(offset*length/steps);
                float w = width*(forks>0 ? 1.06f-.21f*k : 1-.77f*k);
                Stroke(prev,q,w*3.4f,s.Hue,a*.53f);
                Stroke(prev,q,w*1.66f,s.Edge,a*.89f);
                Stroke(prev,q,w*.72f,Color.white,a);
                if (forks>0 && i%5==3 && i/5<forks)
                {
                    float sign = i%2==0 ? 1 : -1;
                    Vector2 tip = q + axis*(.14f+.19f*Seed(i+seed)) +
                        side*(sign*length*(.11f+.11f*Seed(i)));
                    Channel(q,tip,width*.72f,s,a*.90f,seed+3*i,7,0);
                }
                prev = q;
            }
        }

        private void Flourish(Vector2 p, float r, Style s, float t, float a, string id)
        {
            float life = a*Envelope(t,.14f,.45f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 dir = Dir(i*PI/3 + t*1.6f);
                Vector2 pos = p + r*(.12f+Out(t*1.6f))*dir;
                if (id == "SUFFOCATING_GAS")
                    Quad(Shape.Smoke,pos,dir,r*.86f,r*.86f,s.Edge,life*.69f,i);
                Quad(Shape.Point,pos,dir,r*.075f,r*.21f,s.Edge,life);
            }
            for (int i = -1; i <= 1; i++)
            {
                Vector2 axis = Dir(i*.69f*Out(t*4)+.21f-t*.53f);
                Vector2 pos = p + r*(axis*Out(t*3)*.85f - Vector2.up*(.46f+t*t*.82f));
                Quad(Shape.Card,pos,axis,r*.26f,r*.37f,Color.white,life,i==0 ? 0 : 1);
            }
            float cut = Clamp01((t-.29f)*2.6f);
            Vector2 blade = Dir(.97f);
            Quad(Shape.Point,p+blade*r*(cut-.5f),blade,r*.052f,r*1.55f,s.Edge,a*Sin(cut*PI));
        }

        private void Radiance(Vector2 p, float r, Style s, float t, float a, string id)
        {
            float life = a*Envelope(t,.12f,.4f);
            float radius = r*Out(t*3.5f);
            Quad(Shape.Ring,p,Vector2.up,radius*.82f,radius*.82f,s.Edge,life*.81f);
            for (int i = 0; i < 12; i++)
            {
                Vector2 dir = Dir(i*PI/6+.49f*t);
                Vector2 pos = p+dir*radius;
                Quad(Shape.Point,pos,dir,r*.063f,r*(i%3==0 ? .6f : .19f),s.Edge,life);
                Stroke(p+dir*radius*.45f,pos,r*.031f,s.Hue,life);
            }
            Glow(p,r*.77f,s.Hue,life);
            if (id == "DEATH_LIGHT")
            {
                Quad(Shape.Dot,p,Vector2.up,radius*.68f,radius*.68f,Rgb(0x21102e),life);
                Quad(Shape.Crescent,p,Dir(4*t),radius*.72f,radius*.72f,s.Edge,life);
                return;
            }
            Quad(Shape.Point,p,Vector2.up,r*.11f,r*1.8f,s.Edge,life);
            Quad(Shape.Point,p,Vector2.right,r*.066f,r*.86f,Color.white,life);
        }
    }
}
