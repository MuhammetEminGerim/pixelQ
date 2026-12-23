using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public class AudioDirector : MonoBehaviour
    {
        GameBootstrap game;
        AudioSource musicA, musicB, sfx, xpSfx;
        bool aActive = true;
        string currentTrack = "";
        float fade = 1f; // 0 = A duyuluyor, 1 = B duyuluyor
        float switchSpeed = 1f / 2.5f;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        const float MusicVol = 0.62f;
        const float SfxVol = 0.65f;

        public void Init(GameBootstrap g)
        {
            game = g;
            musicA = MakeSource("MusicA", true);
            musicB = MakeSource("MusicB", true);
            sfx = MakeSource("Sfx", false);
            xpSfx = MakeSource("XpSfx", false);

            string[] names = { "day", "night", "night_rot", "battle_theme", "boss_theme",
                "click", "chop", "till", "plant", "water", "harvest", "place", "hit", "sleep", "grow", "hurt",
                "xp_gem", "levelup", "lightning", "fireball", "chest", "boss_roar",
                "evolution", "achievement", "dash_whoosh", "crit_hit" };
            for (int i = 0; i < names.Length; i++)
            {
                AudioClip c = Resources.Load<AudioClip>("Audio/" + names[i]);
                if (c != null) clips[names[i]] = c;
            }
            Debug.Log("[Filiz] Audio clips loaded: " + clips.Count + " / " + names.Length);
        }

        AudioSource MakeSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = loop ? 64 : 128;
            return s;
        }

        public void Sfx(string name, float vol = 1f)
        {
            AudioClip c;
            if (sfx == null || !clips.TryGetValue(name, out c)) return;
            sfx.PlayOneShot(c, SfxVol * vol * Mathf.Clamp01(Settings.sfx));
        }

        public void SfxPitched(string name, float vol, float pitch)
        {
            AudioClip c;
            if (xpSfx == null || !clips.TryGetValue(name, out c)) return;
            xpSfx.pitch = Mathf.Clamp(pitch, 0.7f, 1.85f);
            xpSfx.PlayOneShot(c, SfxVol * vol * Mathf.Clamp01(Settings.sfx));
        }

        string DesiredTrack()
        {
            if (game.State == GameState.Title) return "day";
            if (game.Run != null && game.Run.Active)
            {
                if (game.Zombies != null && game.Zombies.HasActiveBoss && clips.ContainsKey("boss_theme")) return "boss_theme";
                if (clips.ContainsKey("battle_theme")) return "battle_theme";
            }
            bool night = game.Clock != null && game.Clock.IsNight;
            if (!night) return "day";
            if (game.RotMode && clips.ContainsKey("night_rot")) return "night_rot";
            return "night";
        }

        void Update()
        {
            if (game == null) return;
            string want = DesiredTrack();
            if (want != currentTrack)
            {
                AudioClip c;
                if (clips.TryGetValue(want, out c))
                {
                    currentTrack = want;
                    aActive = !aActive;
                    AudioSource next = aActive ? musicA : musicB;
                    next.clip = c;
                    next.time = 0f;
                    next.Play();
                }
            }

            float target = aActive ? 0f : 1f;
            fade = Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime * switchSpeed);
            float duck = game.State == GameState.Paused ? 0.55f : 1f;
            float fadeIn = (game.State == GameState.Title) ? 0.8f : 1f;
            float mv = MusicVol * Mathf.Clamp01(Settings.music);
            float vOld = (aActive ? 1f - fade : fade) * mv * duck * fadeIn;
            float vNew = (aActive ? fade : 1f - fade) * mv * duck * fadeIn * (game.State == GameState.Sleeping || game.State == GameState.Summary ? 0.75f : 1f);
            if (!aActive) { musicA.volume = vOld; musicB.volume = vNew; }
            else { musicB.volume = vOld; musicA.volume = vNew; }
        }
    }
}
