using UnityEngine;

namespace Filiz
{
    /// <summary>Sculpted low-poly 3D mesh builders (zero Minecraft cube aesthetics; UV-mapped for pixel textures).</summary>
    public static class LowPolyMesh
    {
        public static Color Lift(Color col, float f)
        {
            return new Color(Mathf.Clamp01(col.r * f), Mathf.Clamp01(col.g * f), Mathf.Clamp01(col.b * f), 1f);
        }

        public static void TaperedPrism(MeshKit.Builder b, Vector3 baseCenter, float rBot, float rTop, float h, int sides,
            Color colBot, Color colTop, bool capTop = true, bool capBot = false, float jitter = 0f, int seed = 0, float yawDeg = 0f)
        {
            float yaw = yawDeg * Mathf.Deg2Rad;
            var bot = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = yaw + i * (Mathf.PI * 2f / sides);
                float jb = jitter > 0f ? 1f + (Cfg.Hash01(i, seed, 1) - 0.5f) * 2f * jitter : 1f;
                float jt = jitter > 0f ? 1f + (Cfg.Hash01(i, seed, 2) - 0.5f) * 2f * jitter : 1f;
                bot[i] = baseCenter + new Vector3(Mathf.Cos(a) * rBot * jb, 0f, Mathf.Sin(a) * rBot * jb);
                top[i] = baseCenter + new Vector3(Mathf.Cos(a) * rTop * jt, h, Mathf.Sin(a) * rTop * jt);
            }
            for (int i = 0; i < sides; i++)
            {
                int ni = (i + 1) % sides;
                // CW looking from outside (+r): bot[i] -> top[i] -> top[ni] -> bot[ni]
                Vector3 p0 = bot[i], p1 = top[i], p2 = top[ni], p3 = bot[ni];
                Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                float light = 0.86f + 0.14f * Mathf.Clamp01(nrm.y * 0.6f + 0.4f);
                Color mid = Color.Lerp(colBot, colTop, 0.55f);
                float u0 = i / (float)sides * 2f, u1 = (i + 1) / (float)sides * 2f;
                float vH = Mathf.Max(0.4f, h);
                b.QuadUV(p0, p1, p2, p3, nrm, Lift(mid, light),
                    new Vector2(u0, 0f), new Vector2(u0, vH), new Vector2(u1, vH), new Vector2(u1, 0f));
            }
            if (capTop && rTop > 0.002f)
            {
                Vector3 tc = baseCenter + new Vector3(0f, h, 0f);
                Color tcCol = Lift(colTop, 1.07f);
                for (int i = 0; i < sides; i++)
                {
                    int ni = (i + 1) % sides;
                    b.Tri(tc, top[ni], top[i], Vector3.up, tcCol, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 1f));
                }
            }
            if (capBot && rBot > 0.002f)
            {
                Color bcCol = Lift(colBot, 0.72f);
                for (int i = 0; i < sides; i++)
                {
                    int ni = (i + 1) % sides;
                    b.Tri(baseCenter, bot[i], bot[ni], Vector3.down, bcCol, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(1f, 0.5f));
                }
            }
        }

        public static void FacetedDome(MeshKit.Builder b, Vector3 center, float rx, float ry, float rz,
            int rings, int segs, Color colBot, Color colTop, float jitter = 0f, int seed = 0, float bottomFlat = -0.75f)
        {
            var ringVerts = new Vector3[rings + 1][];
            var ringCols = new Color[rings + 1];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float phi = Mathf.Lerp(bottomFlat * Mathf.PI * 0.5f, Mathf.PI * 0.5f, t);
                float cy = Mathf.Sin(phi), cr = Mathf.Cos(phi);
                ringCols[r] = Color.Lerp(colBot, colTop, Mathf.Clamp01(0.25f + t * 0.85f));
                ringVerts[r] = new Vector3[segs];
                for (int s = 0; s < segs; s++)
                {
                    float th = s * (Mathf.PI * 2f / segs) + (r % 2) * (Mathf.PI / segs);
                    float j = jitter > 0f ? 1f + (Cfg.Hash01(r * 17 + s, seed, 9) - 0.5f) * 2f * jitter : 1f;
                    ringVerts[r][s] = center + new Vector3(Mathf.Cos(th) * cr * rx * j, cy * ry * j, Mathf.Sin(th) * cr * rz * j);
                }
            }
            // bottom cap
            Vector3 bp = ringVerts[0][0];
            Vector3 bCenter = new Vector3(center.x, bp.y, center.z);
            for (int s = 0; s < segs; s++)
            {
                int ns = (s + 1) % segs;
                b.Tri(bCenter, ringVerts[0][s], ringVerts[0][ns], Vector3.down, Lift(colBot, 0.72f),
                    Vector2.zero, new Vector2(0.5f, 0f), new Vector2(0f, 0.5f));
            }
            for (int r = 0; r < rings; r++)
            {
                float v0 = r / (float)rings, v1 = (r + 1) / (float)rings;
                Color cMid = Color.Lerp(ringCols[r], ringCols[r + 1], 0.5f);
                if (r == rings - 1)
                {
                    Vector3 apex = center + new Vector3(0f, ry, 0f);
                    for (int s = 0; s < segs; s++)
                    {
                        int ns = (s + 1) % segs;
                        Vector3 p0 = ringVerts[r][s], p1 = apex, p2 = ringVerts[r][ns];
                        Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                        b.Tri(p0, p1, p2, nrm, Lift(cMid, 1.05f), new Vector2(0f, v0), new Vector2(0.5f, 1f), new Vector2(1f, v0));
                    }
                    continue;
                }
                for (int s = 0; s < segs; s++)
                {
                    int ns = (s + 1) % segs;
                    Vector3 p0 = ringVerts[r][s], p1 = ringVerts[r + 1][s], p2 = ringVerts[r + 1][ns], p3 = ringVerts[r][ns];
                    Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                    float lit = 0.84f + 0.22f * Mathf.Clamp01(nrm.y * 0.7f + 0.35f);
                    float u0 = s / (float)segs * 2f, u1 = (s + 1) / (float)segs * 2f;
                    b.QuadUV(p0, p1, p2, p3, nrm, Lift(cMid, lit),
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                }
            }
        }

        public static void BevelBox(MeshKit.Builder b, Vector3 center, Vector3 size, float topInset, Color col, Quaternion? rot = null)
        {
            Quaternion q = rot ?? Quaternion.identity;
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            float tx = Mathf.Max(0.01f, hx - topInset), tz = Mathf.Max(0.01f, hz - topInset);
            Vector3[] bb = {
                center + q * new Vector3(-hx, -hy, -hz), center + q * new Vector3(-hx, -hy, hz),
                center + q * new Vector3(hx, -hy, hz),   center + q * new Vector3(hx, -hy, -hz)
            };
            Vector3[] tt = {
                center + q * new Vector3(-tx, hy, -tz),  center + q * new Vector3(-tx, hy, tz),
                center + q * new Vector3(tx, hy, tz),    center + q * new Vector3(tx, hy, -tz)
            };
            Color cTop = Lift(col, 1.09f), cSide = Lift(col, 0.92f), cBot = Lift(col, 0.74f);
            Vector3 up = q * Vector3.up;
            b.QuadUV(tt[0], tt[1], tt[2], tt[3], up, cTop, Vector2.zero, new Vector2(0f, size.z), new Vector2(size.x, size.z), new Vector2(size.x, 0f));
            b.QuadUV(bb[0], bb[3], bb[2], bb[1], -up, cBot, Vector2.zero, new Vector2(size.x, 0f), new Vector2(size.x, size.z), new Vector2(0f, size.z));
            for (int i = 0; i < 4; i++)
            {
                int ni = (i + 1) % 4;
                Vector3 p0 = bb[ni], p1 = tt[ni], p2 = tt[i], p3 = bb[i];
                Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                float w = Vector3.Distance(p0, p3);
                b.QuadUV(p0, p1, p2, p3, nrm, Lift(cSide, 0.95f + 0.08f * Mathf.Clamp01(nrm.z + 0.5f)),
                    new Vector2(0f, 0f), new Vector2(0f, size.y), new Vector2(w, size.y), new Vector2(w, 0f));
            }
        }

        public static void GablePrism(MeshKit.Builder b, Vector3 baseCenter, float w, float h, float len, Color slopeCol, Color gableCol, float yawDeg = 0f)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            float hw = w * 0.5f, hl = len * 0.5f;
            Vector3 bl = baseCenter + q * new Vector3(-hw, 0f, -hl);
            Vector3 br = baseCenter + q * new Vector3(hw, 0f, -hl);
            Vector3 fl = baseCenter + q * new Vector3(-hw, 0f, hl);
            Vector3 fr = baseCenter + q * new Vector3(hw, 0f, hl);
            Vector3 rb = baseCenter + q * new Vector3(0f, h, -hl);
            Vector3 rf = baseCenter + q * new Vector3(0f, h, hl);

            // left slope (-X): bl -> fl -> rf -> rb
            Vector3 nl = Vector3.Cross(fl - bl, rf - bl).normalized;
            b.QuadUV(bl, fl, rf, rb, nl, Lift(slopeCol, 1.04f), Vector2.zero, new Vector2(len, 0f), new Vector2(len, h), new Vector2(0f, h));
            // right slope (+X): fr -> br -> rb -> rf
            Vector3 nr = Vector3.Cross(br - fr, rb - fr).normalized;
            b.QuadUV(fr, br, rb, rf, nr, Lift(slopeCol, 0.92f), Vector2.zero, new Vector2(len, 0f), new Vector2(len, h), new Vector2(0f, h));
            // front & back gables
            b.Tri(fr, fl, rf, q * Vector3.forward, Lift(gableCol, 0.95f), Vector2.zero, new Vector2(w, 0f), new Vector2(hw, h));
            b.Tri(bl, br, rb, q * Vector3.back, Lift(gableCol, 0.85f), Vector2.zero, new Vector2(w, 0f), new Vector2(hw, h));
        }
    }
}
