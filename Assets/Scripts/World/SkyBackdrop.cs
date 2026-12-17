using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Filiz.SkyPalette;
using static Filiz.SkyTextures;

namespace Filiz
{
    /// <summary>Egik 2.5D kamera icin prosedurel piksel gokyuzu: gradyan kubbe, gunes/ay, yildizlar, bulutlar, ufuk siluetleri.</summary>
    public class SkyBackdrop : MonoBehaviour
    {
        const float DomeR = 108f, DomeY0 = -2f, DomeY1 = 25f;
        const float StarR = 103f, OrbR = 100f, CloudR0 = 90f, CloudR1 = 95f;
        const int StarN = 52, CloudN = 12;
        // bulut baslangic azimutlari (derece): görünür yay ~8..82; günes/ay azi 60-80 civarinda bos kalsin
        static readonly float[] CloudAz0 = { -10f, 2f, 14f, 26f, 37f, 48f, 58f, 93f, 104f, 114f, 124f, 134f };
        static readonly float[] CloudAspect = { 32f / 14f, 26f / 12f, 36f / 13f };
        static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        public bool Ready { get; private set; }
        public int StarCount { get { return stars != null ? stars.Length : 0; } }
        public int CloudCount { get { return clouds != null ? clouds.Length : 0; } }

        GameBootstrap game;
        Camera cam;
        Transform skyRoot;
        Material skyMat;
        Material[] cloudMats;
        Texture2D gradTex;
        Color32[] gradPx;
        float gradHour = -999f;
        bool gradRot;
        Renderer sunR, moonR, silNearR, silMidR, silFarR;
        Transform[] stars, clouds;
        Renderer[] starR, cloudR;
        float[] starPhase, starSpeed, starSize, starAz, starEl;
        float[] cloudAz, cloudEl, cloudRad, cloudSpeed, cloudSize;
        int[] cloudVar;
        float camY;
        static Mesh quad;

        public void Init(GameBootstrap g, Camera c)
        {
            game = g;
            cam = c;
            skyRoot = new GameObject("SkyRoot").transform;
            skyRoot.SetParent(transform, false);
            skyMat = new Material(Resources.Load<Shader>("Shaders/FilizSkyTex"));
            Material spriteMat = new Material(Resources.Load<Shader>("Shaders/FilizSkySprite"));
            cloudMats = new[]
            {
                new Material(spriteMat) { mainTexture = MakeCloudTex(0) },
                new Material(spriteMat) { mainTexture = MakeCloudTex(1) },
                new Material(spriteMat) { mainTexture = MakeCloudTex(2) }
            };

            gradPx = new Color32[16 * 64];
            gradTex = new Texture2D(16, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            skyMat.SetTexture("_MainTex", gradTex);
            UpdateGradient(12f, false);

            BuildDome();
            sunR = MakeSprite("Sun", new Material(spriteMat) { mainTexture = MakeSunTex() }, 5.4f);
            moonR = MakeSprite("Moon", new Material(spriteMat) { mainTexture = MakeMoonTex() }, 4.4f);

            Material starMat = new Material(spriteMat) { mainTexture = MakeStarTex() };
            stars = new Transform[StarN]; starR = new Renderer[StarN];
            starPhase = new float[StarN]; starSpeed = new float[StarN]; starSize = new float[StarN];
            starAz = new float[StarN]; starEl = new float[StarN];
            for (int i = 0; i < StarN; i++)
            {
                starR[i] = MakeSprite("Star" + i, starMat, 1f);
                stars[i] = starR[i].transform;
                starPhase[i] = Cfg.Hash01(i, 1, 7) * 6.28f;
                starSpeed[i] = 1.2f + Cfg.Hash01(i, 2, 7) * 2.6f;
                starSize[i] = 0.9f + Cfg.Hash01(i, 3, 7) * 0.9f;
                starAz[i] = Cfg.Hash01(i, 4, 7) * 92f;
                starEl[i] = 1.4f + Cfg.Hash01(i, 5, 7) * 6.2f;
            }

            clouds = new Transform[CloudN]; cloudR = new Renderer[CloudN]; cloudVar = new int[CloudN];
            cloudAz = new float[CloudN]; cloudEl = new float[CloudN]; cloudRad = new float[CloudN];
            cloudSpeed = new float[CloudN]; cloudSize = new float[CloudN];
            for (int i = 0; i < CloudN; i++)
            {
                cloudVar[i] = i % 3;
                cloudR[i] = MakeSprite("Cloud" + i, cloudMats[cloudVar[i]], 1f);
                clouds[i] = cloudR[i].transform;
                cloudAz[i] = CloudAz0[i % CloudAz0.Length] + (Cfg.Hash01(i, 6, 9) - 0.5f) * 3f;
                cloudEl[i] = 3.0f + Cfg.Hash01(i, 7, 9) * 3.0f;
                cloudRad[i] = Mathf.Lerp(CloudR0, CloudR1, Cfg.Hash01(i, 8, 9));
                cloudSpeed[i] = 0.3f + Cfg.Hash01(i, 9, 9) * 0.4f;
                cloudSize[i] = 14f + Cfg.Hash01(i, 10, 9) * 11f;
            }

            silNearR = BuildPineLine("SilNear", 78f, 112, 11, 31);
            silMidR = BuildPineLine("SilMid", 88f, 88, 47, 53);
            silFarR = BuildMountains("SilFar", 98f, 104, 6.2f, 8.4f, 11f, 23);
            Ready = true;
        }

        Renderer MakeSprite(string name, Material mat, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(skyRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = SpriteQuad();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.transform.localScale = new Vector3(size, size, 1f);
            go.transform.localRotation = cam.transform.rotation;
            MatLib.Set(mr, Color.white);
            return mr;
        }

        static Mesh SpriteQuad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "SkySpriteQuad" };
            quad.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            quad.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            quad.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            quad.RecalculateBounds();
            return quad;
        }

        void BuildDome()
        {
            int segs = 48;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var col = new List<Color>();
            for (int i = 0; i <= segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * DomeR;
                v.Add(d + Vector3.up * DomeY0);
                v.Add(d + Vector3.up * DomeY1);
                float u = (float)i / segs * 0.999f;
                uv.Add(new Vector2(u, (DomeY0 + 1f) / 26f));
                uv.Add(new Vector2(u, (DomeY1 + 1f) / 26f));
                col.Add(Color.white); col.Add(Color.white);
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 2;
                t.Add(b); t.Add(b + 1); t.Add(b + 3);
                t.Add(b); t.Add(b + 3); t.Add(b + 2);
            }
            var m = new Mesh { name = "SkyDome" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0); m.RecalculateBounds();
            var go = new GameObject("Dome");
            go.transform.SetParent(skyRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = skyMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            MatLib.Set(mr, Color.white);
        }

        /// <summary>Uzak halka: kademeli (piramit adimli) dag silueti.</summary>
        Renderer BuildMountains(string name, float radius, int segs, float hMin, float hMax, float depth, int seed)
        {
            var b = new MeshKit.Builder();
            for (int i = 0; i < segs; i++)
            {
                float a = (i + 0.5f) / segs * Mathf.PI * 2f;
                float n = 0.5f + 0.5f * Mathf.Sin(a * 2.3f + seed) * 0.5f + 0.32f * Mathf.Sin(a * 5.1f + seed * 1.7f) + 0.22f * Mathf.Sin(a * 11f + seed * 0.6f);
                float h = Mathf.Lerp(hMin, hMax, Mathf.Clamp01(n + (Cfg.Hash01(i, seed, 3) - 0.5f) * 0.2f));
                float w = 2f * Mathf.PI * radius / segs * 1.2f;
                float yaw = -(a * Mathf.Rad2Deg + 90f);
                Vector3 c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                b.Box(new Vector3(c.x, h * 0.5f, c.z), new Vector3(w, h, depth), Color.white, yaw);
                b.Box(new Vector3(c.x, h + h * 0.16f, c.z), new Vector3(w * 0.6f, h * 0.32f, depth * 0.72f), Color.white, yaw);
                b.Box(new Vector3(c.x, h + h * 0.42f, c.z), new Vector3(w * 0.28f, h * 0.22f, depth * 0.45f), Color.white, yaw);
            }
            return MeshKit.MeshObject(name, transform, b.Build(name), Vector3.zero, MatLib.Unlit, Color.white, null, false).GetComponent<Renderer>();
        }

        /// <summary>Yakin/orta halka: alcak tepe sirti + basamakli cam tepesi siluetleri.</summary>
        Renderer BuildPineLine(string name, float radius, int segs, float seed, int salt)
        {
            var b = new MeshKit.Builder();
            for (int i = 0; i < segs; i++)
            {
                float a = (i + 0.5f) / segs * Mathf.PI * 2f;
                float ah = 4.84f + 0.12f * Mathf.Sin(a * 4f + salt) + (Cfg.Hash01(i, salt, 3) - 0.5f) * 0.1f;
                float w = 2f * Mathf.PI * radius / segs * 1.4f;
                float yaw = -(a * Mathf.Rad2Deg + 90f);
                Vector3 c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                b.Box(new Vector3(c.x, ah * 0.5f, c.z), new Vector3(w, ah, 4.2f), Color.white, yaw);
            }
            for (int i = 0; i < segs; i++)
            {
                if (Cfg.Hash01(i, salt, 7) < 0.14f) continue; // dogal araliklar
                float a = (i + 0.5f + (Cfg.Hash01(i, salt, 8) - 0.5f) * 0.55f) / segs * Mathf.PI * 2f;
                float rad = radius + (Cfg.Hash01(i, salt, 9) - 0.5f) * 3f;
                float top = 5.3f + Cfg.Hash01(i, salt, 10) * 1.15f + 0.2f * Mathf.Sin(a * 6f + seed);
                float yaw = -(a * Mathf.Rad2Deg + 90f);
                Vector3 c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad;
                float bw = 1.0f + Cfg.Hash01(i, salt, 11) * 0.8f;
                b.Box(new Vector3(c.x, 0.5f * (top - 0.55f), c.z), new Vector3(bw * 1.45f, top - 0.55f, 1.7f), Color.white, yaw);
                b.Box(new Vector3(c.x, top - 0.28f, c.z), new Vector3(bw, 0.62f, 1.25f), Color.white, yaw);
                b.Box(new Vector3(c.x, top + 0.12f, c.z), new Vector3(bw * 0.55f, 0.44f, 0.9f), Color.white, yaw);
            }
            return MeshKit.MeshObject(name, transform, b.Build(name), Vector3.zero, MatLib.Unlit, Color.white, null, false).GetComponent<Renderer>();
        }

        void UpdateGradient(float hour, bool rot)
        {
            gradHour = hour;
            gradRot = rot;
            Pal p = PalAt(hour, rot);
            for (int r = 0; r < 64; r++)
            {
                float v = r / 63f;
                for (int c = 0; c < 16; c++)
                {
                    float b = (Bayer[(r & 3) * 4 + (c & 3)] + 0.5f) / 16f - 0.5f;
                    gradPx[r * 16 + c] = Gradient(p, v + b * 0.75f / 63f);
                }
            }
            gradTex.SetPixels32(gradPx);
            gradTex.Apply(false);
        }

        Vector3 LocalSky(float azDeg, float elevDeg, float radius)
        {
            float az = azDeg * Mathf.Deg2Rad, el = elevDeg * Mathf.Deg2Rad, ch = Mathf.Cos(el);
            return new Vector3(Mathf.Cos(az) * ch * radius, camY + Mathf.Sin(el) * radius, Mathf.Sin(az) * ch * radius);
        }

        void Update()
        {
            if (!Ready || game == null || game.Clock == null || cam == null) return;
            DayNight clock = game.Clock;
            float hour = clock.hour;
            bool rot = game.RotMode;
            float t = Time.time, dt = Time.deltaTime;
            Vector3 cp = cam.transform.position;
            camY = cp.y;
            skyRoot.position = new Vector3(cp.x, 0f, cp.z);
            Quaternion camRot = cam.transform.rotation;

            if (gradRot != rot || gradHour < 0f || Mathf.Abs(Mathf.DeltaAngle(gradHour * 15f, hour * 15f)) > 0.25f)
                UpdateGradient(hour, rot);

            Color horCol = PalAt(hour, rot).hor;

            // günes (gündüz yayi) ve ay (gece yayi)
            float sp = Mathf.Clamp01((hour - 6.2f) / 13.6f);
            float sunA = Mathf.Clamp01((hour - 5.35f) / 0.7f) * Mathf.Clamp01((20.55f - hour) / 0.7f);
            Toggle(sunR, sunA > 0.01f, () =>
            {
                sunR.transform.localPosition = LocalSky(Mathf.Lerp(74f, 12f, sp), 1.6f + Mathf.Sin(Mathf.PI * sp) * 4.5f, OrbR);
                sunR.transform.localRotation = camRot;
                Color sc = Color.Lerp(Cfg.Hex("ff9a4a"), Cfg.Hex("fff3d0"), Mathf.Clamp01(Mathf.Sin(Mathf.PI * sp) * 1.7f));
                sc.a = sunA;
                MatLib.Set(sunR, sc);
            });
            float nt = hour >= 20.2f ? hour - 20.2f : hour + 3.8f;
            float mp = Mathf.Clamp01(nt / 10f);
            float moonA = Mathf.Max(Mathf.Clamp01((hour - 19.85f) / 0.7f), Mathf.Clamp01((6.25f - hour) / 0.7f));
            Toggle(moonR, moonA > 0.01f, () =>
            {
                moonR.transform.localPosition = LocalSky(Mathf.Lerp(74f, 12f, mp), 1.7f + Mathf.Sin(Mathf.PI * mp) * 4.4f, OrbR);
                moonR.transform.localRotation = camRot;
                MatLib.Set(moonR, rot ? new Color(0.96f, 0.86f, 1f, moonA) : new Color(0.88f, 0.92f, 1f, moonA));
            });

            // yildizlar (gece / alacakaranlik): parildama
            float starVis = Mathf.Clamp01((clock.NightAmount - 0.3f) / 0.55f);
            bool showStars = starVis > 0.01f;
            if (showStars)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (!stars[i].gameObject.activeSelf) stars[i].gameObject.SetActive(true);
                    float tw = 0.5f + 0.5f * Mathf.Sin(t * starSpeed[i] + starPhase[i]);
                    MatLib.Set(starR[i], new Color(1f, 0.98f, 0.9f, starVis * (0.45f + 0.55f * tw)));
                    float sz = starSize[i] * (0.8f + 0.35f * tw);
                    stars[i].localScale = new Vector3(sz, sz, 1f);
                    stars[i].localPosition = LocalSky(starAz[i], starEl[i], StarR);
                }
            }
            else if (stars[0].gameObject.activeSelf)
            {
                for (int i = 0; i < stars.Length; i++) stars[i].gameObject.SetActive(false);
            }

            // süzülen piksel bulutlari
            Color ct = CloudTint(hour, rot);
            for (int i = 0; i < clouds.Length; i++)
            {
                cloudAz[i] -= cloudSpeed[i] * dt;
                if (cloudAz[i] < -18f)
                {
                    cloudAz[i] = 104f + Cfg.Hash01(i, 41, (int)(t * 7f)) * 8f;
                    cloudEl[i] = 3.0f + Cfg.Hash01(i, 42, (int)(t * 3f)) * 3.0f;
                }
                clouds[i].localPosition = LocalSky(cloudAz[i], cloudEl[i], cloudRad[i]);
                clouds[i].localScale = new Vector3(cloudSize[i], cloudSize[i] / CloudAspect[cloudVar[i]], 1f);
                MatLib.Set(cloudR[i], ct);
            }

            // ufuk siluetleri: taban renk + ufka dogru kademeli pus
            Color sb = SilBase(hour, rot);
            MatLib.Set(silNearR, Color.Lerp(sb, horCol, 0.28f));
            MatLib.Set(silMidR, Color.Lerp(sb, horCol, 0.46f));
            MatLib.Set(silFarR, Color.Lerp(sb, horCol, 0.64f));
        }

        static void Toggle(Renderer r, bool on, System.Action whenOn)
        {
            if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
            if (on) whenOn();
        }
    }
}
