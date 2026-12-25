using System.Collections.Generic;
using UnityEngine;

namespace GravityCourier
{
    /// Nhạc nền và hiệu ứng. File trong Resources/Sound do art/sound.py tổng hợp ra.
    public sealed class Sound : MonoBehaviour
    {
        const float MusicVolume = 0.5f;
        const float FadeTime = 0.8f;

        static Sound instance;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource music, effects, engine, boost;
        string wantedMusic;
        int engineFrame = -10;
        bool boosting;

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("music", 1) == 1;
            set { PlayerPrefs.SetInt("music", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool EffectsOn
        {
            get => PlayerPrefs.GetInt("effects", 1) == 1;
            set { PlayerPrefs.SetInt("effects", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        void Awake()
        {
            instance = this;
            music = Source(true);
            engine = Source(true);
            boost = Source(true);
            effects = Source(false);
            engine.clip = Clip("engine");
            boost.clip = Clip("boost");
            engine.Play();
            boost.Play();
        }

        public static void Play(string name, float volume = 1f, float delay = 0f, float semitones = 0f)
        {
            if (!EffectsOn) return;
            if (delay <= 0f && semitones == 0f)
            {
                instance.effects.PlayOneShot(instance.Clip(name), volume);
                return;
            }
            // PlayOneShot dùng chung cao độ của nguồn, nên tiếng đổi cao độ cần nguồn riêng.
            AudioClip clip = instance.Clip(name);
            AudioSource source = instance.Source(false);
            source.clip = clip;
            source.volume = volume;
            source.pitch = Mathf.Pow(2f, semitones / 12f);
            source.PlayDelayed(delay);
            Destroy(source, delay + clip.length / source.pitch + 0.1f);
        }

        public static void Music(string name) => instance.wantedMusic = name;

        /// Gọi mỗi khung hình lúc đang bay; ngừng gọi thì tiếng máy tự nhỏ dần.
        public static void Engine(float speed, bool boosting)
        {
            instance.engineFrame = Time.frameCount;
            instance.boosting = boosting;
            instance.engine.pitch = Mathf.Lerp(0.85f, 1.5f, speed / 10f);
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime;
            bool running = EffectsOn && Time.frameCount - engineFrame <= 1;
            engine.volume = Mathf.MoveTowards(engine.volume, running ? 0.28f : 0f, step * 3f);
            boost.volume = Mathf.MoveTowards(boost.volume, running && boosting ? 0.45f : 0f, step * 5f);

            bool playing = music.clip != null && music.clip.name == wantedMusic;
            float target = playing && MusicOn ? MusicVolume * (Time.timeScale == 0f ? 0.4f : 1f) : 0f;
            music.volume = Mathf.MoveTowards(music.volume, target, step * MusicVolume / FadeTime);
            if (playing || music.volume > 0f || wantedMusic == null) return;
            music.clip = Clip(wantedMusic);
            music.Play();
        }

        AudioSource Source(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out AudioClip clip)) clips[name] = clip = Resources.Load<AudioClip>("Sound/" + name);
            return clip;
        }
    }
}
