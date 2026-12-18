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
        public Color WeatherAmbientTint = new Color(0.84f, 0.89f, 0.98f);
        public float WeatherOvercast;
        public float LightningFlash;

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
                sun.color = Color.Lerp(Cfg.Hex("ffc68c"), Cfg.Hex("fff5df"), Mathf.SmoothStep(0f, 0.55f, elev));
                sun.intensity = Mathf.Lerp(0.18f, 1.18f, Mathf.SmoothStep(0f, 0.5f, elev)) * Mathf.Clamp01(dayLight * 1.6f + 0.12f);
                sun.intensity *= Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(WeatherOvercast));
                sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(15f, 64f, elev), 20f + 180f * f, 0f);
            }
            else
            {
                sun.color = Cfg.Hex("93a6e6");
                sun.intensity = 0.4f;
                sun.transform.rotation = Quaternion.Euler(54f, 210f, 0f);
            }

            Color ambDay = new Color(0.76f, 0.74f, 0.66f);
            Color ambNight = new Color(0.22f, 0.25f, 0.44f);
            Color ambDusk = new Color(0.74f, 0.48f, 0.36f);
            Color amb = Color.Lerp(ambNight, ambDay, dayLight);
            amb = Color.Lerp(amb, ambDusk, twilight * 0.45f);
            amb = Color.Lerp(amb, WeatherAmbientTint, Mathf.Clamp01(WeatherOvercast));
            amb = Color.Lerp(amb, new Color(0.92f, 0.95f, 1f), Mathf.Clamp01(LightningFlash) * 0.32f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = amb;

            // TASK-04A: pure 2D top-down ortho modunda mesafe sisi yok
            RenderSettings.fog = false;
        }
    }
}
