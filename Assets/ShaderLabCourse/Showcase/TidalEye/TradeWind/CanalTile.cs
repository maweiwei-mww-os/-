using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // The pier is narrower than the pitch. The channel alone meets the next tile
    // at exactly 3 metres. All ports share the same cross-section.
    internal static class CanalTile
    {
        const float Edge = 3f, WaterY = 3.05f, LipY = 3.17f, LipWidth = .17f;
        const string Water = "24BFCB", Ink = "223452", Brass = "F4AC36", Gold = "FFE282";
        static readonly V[] Cardinal = { V.forward, V.right, V.back, V.left };
        static readonly string[] Stone = { "FFF0CF", "FFE6B5", "E2DBFF" };
        static readonly string[] Marble = { "B4CEC2", "DDA976", "9B93CD" };
        static readonly string[] Enamel = { "167C78", "A94736", "57428A" };

        public static Mesh Build(int chapter, int mask, bool fixedTile, int sigil=0)
        {
            var m = new InkMesh();
            string enamel = Enamel[chapter];
            Pier(m, chapter, fixedTile);
            bool terminal = mask != 0 && (mask & (mask - 1)) == 0;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                V u = Cardinal[i], v = Cardinal[j];
                bool first = (mask & (1 << i)) != 0, second = (mask & (1 << j)) != 0;
                if (!terminal) Quarter(m, u, v, first, second);
                else if (first) Reservoir(m, u, v);
                if (!fixedTile) TurnInlay(m, u, v, i % 2 == 1, enamel);
            }
            if (sigil!=0) Seal(m,sigil);
            else if (fixedTile) Lock(m);
            return m.Bake("Tideworks / " + chapter + " / " + mask + (fixedTile ? " locked" : " turntable"));
        }

        // The eight-sided stone tiers share a perimeter with the neighbouring
        // tier. Narrower chamfers distinguish the square, stationary piers.
        static void Pier(InkMesh m, int chapter, bool locked)
        {
            float chamfer = locked ? .29f : .74f;
            string stone = Stone[chapter], grey = Marble[chapter], enamel = Enamel[chapter];
            for (int i = 0; i < 4; i++)
            {
                V u = Cardinal[i], v = Cardinal[(i + 1) % 4];
                V a = default, b = default, c = default;
                void Tier(float h, float radius, float cut, string color)
                {
                    V origin = V.up * h;
                    V l = origin + u * radius - v * (radius - cut);
                    V r = origin + u * radius + v * (radius - cut);
                    V q = origin + v * radius + u * (radius - cut);
                    if (color != null)
                    {
                        m.Quad(a, l, r, b, color);
                        m.Quad(b, r, q, c, color);
                    }
                    a = l; b = r; c = q;
                }
                float foot = locked ? .47f : 1.12f;
                Tier(-1.4f, 2.64f, foot, null);
                Tier(.43f, 2.64f, foot, Ink);
                Tier(.61f, 2.47f, foot, Brass);
                Tier(2.10f, 2.47f, foot, grey);
                Tier(2.28f, 2.74f, chamfer, stone);
                Tier(2.55f, 2.74f, chamfer, enamel);
                Tier(2.63f, 2.9f, chamfer, Brass);
                Tier(2.91f, 2.9f, chamfer, locked ? enamel : grey);
                Tier(3f, 2.82f, chamfer, stone);
                m.Tri(V.up * 3, a, b, stone);
                m.Tri(V.up * 3, b, c, stone);

                // Painted arcade in the pier, visible from the outside edges.
                V Face(float x, float y) => u * 2.485f + v * x + V.up * y;
                m.Quad(Face(-.64f,.62f), Face(-.64f,1.24f), Face(.64f,1.24f), Face(.64f,.62f), Ink);
                for (int j = 0; j < 8; j++)
                {
                    V Arch(int k, float radius) => Face(radius * Cos(k * PI / 8), 1.24f + radius * Sin(k * PI / 8));
                    m.Tri(Face(0,1.24f), Arch(j,.64f), Arch(j+1,.64f), Ink);
                    m.Quad(Arch(j,.64f), Arch(j,.79f), Arch(j+1,.79f), Arch(j+1,.64f), stone);
                }
            }
        }

        static V Pool(V p) => p + V.up * WaterY;

        static void Lip(InkMesh m, V a, V b, V outwardA, V outwardB)
        {
            V c = a + outwardA * LipWidth, d = b + outwardB * LipWidth;
            V high = V.up * LipY, low = V.up * 3;
            m.Quad(low+a, high+a, high+b, low+b, Ink);
            m.Quad(high+a, high+c, high+d, high+b, Brass);
            m.Quad(low+c, high+c, high+d, low+d, Ink);
        }

        // A wide circular bowl distinguishes dead ends from the through route.
        // Its arc touches both straight banks at exactly one metre off centre.
        static void Reservoir(InkMesh m, V u, V v)
        {
            const float radius = 1.54f;
            const int steps = 24;
            float angle = Asin(1f / radius);
            V lip = u * Sqrt(radius * radius - 1);
            V end = u * Edge;
            m.Quad(Pool(lip-v), Pool(end-v), Pool(end+v), Pool(lip+v), Water, -1);
            m.Tri(Pool(V.zero), Pool(lip-v), Pool(lip+v), Water, -1);
            Lip(m, lip+v, u*2.87f+v, v, v);
            Lip(m, lip-v, u*2.87f-v, -v, -v);
            V a = lip + v, last = v;
            for (int i=1; i<=steps; i++)
            {
                float t = angle + i * (2*PI - 2*angle) / steps;
                V normal = u * Cos(t) + v * Sin(t);
                V b = i == steps ? lip-v : normal * radius;
                V outer = i == steps ? -v : normal;
                m.Tri(Pool(V.zero), Pool(a), Pool(b), Water, -1);
                Lip(m, a, b, last, outer);
                a = b;
                last = outer;
            }
        }

        // Split by quadrant rather than by the 15 pipe shapes. A single open
        // side is straight. Adjacent open sides get a rounded inner bend, and
        // adjacent closed sides form the outside of an elbow.
        static void Quarter(InkMesh m, V u, V v, bool first, bool second)
        {
            V origin = Pool(V.zero);
            if (first != second)
            {
                V along = first ? u : v, across = first ? v : u;
                m.Quad(origin, Pool(along * Edge), Pool(along * Edge + across), Pool(across), Water, -1);
                Lip(m, across, along * 2.87f + across, across, across);
                return;
            }

            const float bend = .57f;
            V pivot = first ? (u+v) * (1+bend) : V.zero;
            if (first)
            {
                void Extension(V along, V across)
                {
                    V start = along * (1+bend) + across;
                    m.Quad(origin, Pool(along * Edge), Pool(along * Edge + across), Pool(start), Water, -1);
                    Lip(m, start, along * 2.87f + across, across, across);
                }
                Extension(u, v);
                Extension(v, u);
            }
            float r = first ? -bend : 1f;
            V normal = u;
            const int steps = 8;
            for (int k = 1; k <= steps; k++)
            {
                float angle = k * PI / (2 * steps);
                V next = k == steps ? v : u * Cos(angle) + v * Sin(angle);
                V a = pivot + r * normal, b = pivot + r * next;
                m.Tri(origin, Pool(a), Pool(b), Water, -1);
                Lip(m, a, b, normal, next);
                normal = next;
            }
        }

        // The inlays stay entirely outside a four-way crossing.
        static void TurnInlay(InkMesh m, V u, V v, bool arrow, string enamel)
        {
            V Arc(float angle, float r, float y) =>
                (u * Cos(angle * Deg2Rad) + v * Sin(angle * Deg2Rad)) * r + V.up * y;
            void Band(float start, float dt, float r, float w, float h, string color)
            {
                m.Quad(Arc(start,r-w,h), Arc(start,r+w,h), Arc(start+dt,r+w,h), Arc(start+dt,r-w,h), color);
            }
            for(int i = 0; i < 5; i++)
            {
                Band(31+i*5.6f, 5.6f, 2.67f, .21f, 3.019f, enamel);
                Band(32+i*4.1f, 4.1f, 2.67f, .091f, 3.038f, Gold);
            }
            if (arrow) m.Tri(Arc(50,2.31f,3.05f), Arc(50,3.02f,3.05f), Arc(61,2.67f,3.05f), Brass);
            else Band(52.5f, 5.5f, 2.67f, .091f, 3.038f, Gold);
        }

        static void Seal(InkMesh m,int sigil)
        {
            var c=new V(1.88f,3.095f,-1.88f);
            var right=(V.right+V.forward).normalized;
            var up=(V.forward-V.right).normalized;
            m.Rod(c,c+V.up*.09f,.78f,Ink,16);
            string fill=sigil==1?"22E6ED":sigil==2?"FF4937":sigil==3?"44EEED":"FF67C9";
            c.y+=.12f;
            if(sigil<=2)
            {
                if(sigil==2) up=-up;
                m.Tri(c+up*.57f,c+right*.58f-up*.37f,c-right*.58f-up*.37f,fill);
                return;
            }
            int points=sigil==3?4:6;
            for(int i=0;i<points;i++)
            {
                float a=i*2*PI/points;
                V n=right*Sin(a)+up*Cos(a),v=V.Cross(n,V.up);
                m.Tri(c+n*.65f,c+.27f*v,c-.27f*v,fill);
            }
        }

        static void Lock(InkMesh m)
        {
            // Face the player, along the lower corner of the isometric tile.
            V center = new V(1.99f, 3.01f, -1.99f);
            V right = (V.right + V.forward).normalized, up = (V.forward - V.right).normalized;
            m.Rod(center, center + V.up * .05f, .72f, Ink, 12);
            V At(float x, float y) => center + right * x + up * y + V.up * .07f;
            V Shackle(float radius, int k) => At(radius * Cos(k * PI / 8), .08f + radius * Sin(k * PI / 8));
            for(int k=0; k<8; k++)
                m.Quad(Shackle(.19f,k), Shackle(.33f,k), Shackle(.33f,k+1), Shackle(.19f,k+1), Gold);
            m.Quad(At(-.41f,-.37f), At(-.41f,.08f), At(.41f,.08f), At(.41f,-.37f), Brass);
            V z = V.up * .018f;
            m.Quad(At(-.074f,-.26f)+z, At(-.074f,-.044f)+z, At(.074f,-.044f)+z, At(.074f,-.26f)+z, Ink);
        }
    }
}
