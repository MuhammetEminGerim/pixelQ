using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    public class DayNight : MonoBehaviour
    {
        public float hour = Cfg.DayStart;
        public int day = 1;
        public float NightAmount { get; private set; }
        public float Twilight { get; private set; }

        Light sun;
        GameBootstrap game;

        public bool IsNight { get { return hour >= Cfg.Dusk || hour < Cfg.Dawn; } }

        public void Init(Light sunLight, GameBootstrap g)
        {
            sun = sunLight;
            game = g;
            Apply();
        }

        public void SetHour(float h)
        {
            hour = Mathf.Repeat(h, 24f);
            Apply();
        }

        public void Tick(float dt)
        {
            if (game.State != GameState.Playing) return;
            float prev = hour;
            float rate = (hour >= Cfg.Dawn && hour < Cfg.Dusk) ? 14f / Cfg.DayLength : 10f / Cfg.NightLength;
            hour += rate * dt;
            if (hour >= 24f) hour -= 24f;
            if (prev < Cfg.Dawn && hour >= Cfg.Dawn) NaturalDawn();
            Apply();
        }

        void NaturalDawn()
        {
            day++;
            hour = Cfg.Dawn + 0.01f;
            game.OnNewDay(false);
        }

        public void SleepToMorning()
        {
            day++;
            hour = Cfg.Dawn + 0.02f;
            game.OnNewDay(true);
            Apply();
        }

        static float Ramp(float a, float b, float x)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        }

        public void Apply()
        {
            float dayLight;
            if (hour < 5f || hour >= 20.5f) dayLight = 0f;
            else if (hour < 7f) dayLight = Ramp(5f, 7f, hour);
            else if (hour < 18.5f) dayLight = 1f;
            else dayLight = 1f - Ramp(18.5f, 20.5f, hour);

            float twilight = Mathf.Clamp01(1f - Mathf.Abs(hour - 6.2f) / 1.5f) + Mathf.Clamp01(1f - Mathf.Abs(hour - 19.3f) / 1.5f);
            twilight = Mathf.Clamp01(twilight);
            NightAmount = 1f - dayLight;
            Twilight = twilight;

            float f = Mathf.Clamp01((hour - Cfg.Dawn) / 14f);
            float elev = Mathf.Sin(Mathf.PI * f);
            if (hour > 5.5f && hour < 20.5f)
            {
                sun.color = Color.Lerp(Cfg.Hex("ffc48a"), Cfg.Hex("fff2dc"), Mathf.SmoothStep(0f, 0.55f, elev));
                sun.intensity = Mathf.Lerp(0.12f, 1.32f, Mathf.SmoothStep(0f, 0.5f, elev)) * Mathf.Clamp01(dayLight * 1.6f + 0.12f);
                sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(15f, 64f, elev), 20f + 180f * f, 0f);
            }
            else
            {
                sun.color = Cfg.Hex("93a6e6");
                sun.intensity = 0.4f;
                sun.transform.rotation = Quaternion.Euler(54f, 210f, 0f);
            }

            Color ambDay = new Color(0.55f, 0.6f, 0.68f);
            Color ambNight = new Color(0.2f, 0.24f, 0.42f);
            Color ambDusk = new Color(0.52f, 0.38f, 0.42f);
            Color amb = Color.Lerp(ambNight, ambDay, dayLight);
            amb = Color.Lerp(amb, ambDusk, twilight * 0.45f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = amb;

            // ufukla uyumlu hafif dogrusal mesafe sisi (gökyüzü kaplamasi unlit/no-fog oldugundan etkilenmez)
            float cd = game != null ? game.camDist : Cfg.CamDistDefault;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = cd + 18f;
            RenderSettings.fogEndDistance = cd + 120f;
            RenderSettings.fogColor = SkyPalette.HorizonAt(hour, game != null && game.RotMode);
        }
    }
}
