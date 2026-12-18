using UnityEngine;

namespace Filiz
{
    /// <summary>Basit havuzlanmis minik kup parçaciklar. Unlit + emission ile parlak durur.</summary>
    public class Particles : MonoBehaviour
    {
        public static Particles I;

        class P
        {
            public GameObject go;
            public Renderer r;
            public Vector3 vel;
            public float life, maxLife, size, gravity;
            public Color col;
            public bool active;
        }

        P[] pool;
        int cursor;

        public void Init(int count = 110)
        {
            I = this;
            pool = new P[count];
            Transform holder = new GameObject("Pool").transform;
            holder.SetParent(transform, false);
            for (int i = 0; i < count; i++)
            {
                // TASK-04A: flat sprite dust decal (zero 3D box cubes)
                var go = MeshKit.MeshObject("p", holder, MeshKit.Quad, Vector3.zero, MatLib.Unlit, Color.black, null, false);
                go.SetActive(false);
                pool[i] = new P { go = go, r = go.GetComponent<Renderer>() };
            }
        }

        public static void Emit(Vector3 pos, Color col, int count, float speed, float life, float size = 0.09f, float gravity = 6f, float up = 2.2f)
        {
            if (I != null) I.Spawn(pos, col, count, speed, life, size, gravity, up);
        }

        public void Spawn(Vector3 pos, Color col, int count, float speed, float life, float size = 0.09f, float gravity = 6f, float up = 2.2f)
        {
            if (pool == null) return;
            for (int n = 0; n < count; n++)
            {
                P p = pool[cursor];
                cursor = (cursor + 1) % pool.Length;
                p.active = true;
                p.maxLife = p.life = life * Random.Range(0.7f, 1.15f);
                p.size = size * Random.Range(0.7f, 1.25f);
                p.gravity = gravity;
                p.col = col;
                p.go.SetActive(true);
                p.go.transform.position = pos + new Vector3(Random.Range(-0.16f, 0.16f), 0.12f, Random.Range(-0.16f, 0.16f));
                Vector2 c = Random.insideUnitCircle;
                if (c.sqrMagnitude > 1f) c.Normalize();
                p.vel = new Vector3(c.x * speed, Random.Range(0.45f, 1f) * up, c.y * speed);
                p.go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                p.go.transform.localScale = new Vector3(p.size, 1f, p.size);
                MatLib.Set(p.r, Color.black, col);
            }
        }

        void Update()
        {
            if (pool == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Length; i++)
            {
                P p = pool[i];
                if (!p.active) continue;
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.active = false;
                    p.go.SetActive(false);
                    continue;
                }
                p.vel.y -= p.gravity * dt;
                p.go.transform.position += p.vel * dt;
                float k = p.life / p.maxLife;
                float ps = p.size * (0.35f + 0.65f * k);
                p.go.transform.localScale = new Vector3(ps, 1f, ps);
                MatLib.Set(p.r, Color.black, p.col * (0.35f + 0.65f * k));
            }
        }
    }
}
