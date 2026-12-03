using System;
using System.Collections.Generic;
using UnityEngine;

namespace RetroRunner.Audio
{
    /// <summary>
    /// Som do jogo: o motor (tom e volume seguem a velocidade) e os efeitos (clique, compra,
    /// turbo). Os sons são gerados por <see cref="SynthClips"/>; um arquivo em
    /// Resources/Audio/engine, click, purchase ou boost substitui o som gerado.
    ///
    /// O motor é baixo de propósito: o jogo fica horas aberto ao lado do trabalho.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public const string ResourceFolder = "Audio/";

        readonly List<AudioClip> generated = new List<AudioClip>();

        AudioSource engine;
        AudioLowPassFilter engineFilter;
        AudioSource effects;
        AudioClip click;
        AudioClip purchase;
        AudioClip boost;

        float engineLevel = 1f;
        float effectsLevel = 1f;
        float pitch = 0.75f;
        float loudness;
        float cutoff = 700f;

        public AudioSource Engine => engine;

        public static GameAudio Create(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            var audio = go.AddComponent<GameAudio>();
            audio.Build();
            return audio;
        }

        /// <param name="master">Volume geral, de 0 a 100.</param>
        /// <param name="engineVolume">Motor, de 0 a 100.</param>
        /// <param name="effectsVolume">Efeitos, de 0 a 100.</param>
        public void SetVolumes(int master, int engineVolume, int effectsVolume)
        {
            AudioListener.volume = Curve(master);
            engineLevel = Curve(engineVolume);
            effectsLevel = Curve(effectsVolume);
        }

        /// <summary>A cada quadro: leva o motor ao tom e volume da velocidade, aos poucos.</summary>
        public void Tick(float speed01, bool boosting, float deltaTime)
        {
            float boost01 = boosting ? 1f : 0f;
            float k = 1f - Mathf.Exp(-4f * deltaTime);
            pitch = Mathf.Lerp(pitch, Mathf.Lerp(0.75f, 2.3f, Mathf.Sqrt(Mathf.Clamp01(speed01))) + 0.12f * boost01, k);
            loudness = Mathf.Lerp(loudness, Mathf.Lerp(0.45f, 0.9f, speed01) + 0.1f * boost01, k);
            cutoff = Mathf.Lerp(cutoff, Mathf.Lerp(700f, 3800f, speed01) + 1200f * boost01, k);

            engine.pitch = pitch;
            engine.volume = engineLevel * loudness;
            engineFilter.cutoffFrequency = cutoff;
        }

        public void PlayClick() => Play(click, 0.45f);

        public void PlayPurchase() => Play(purchase, 0.8f);

        public void PlayBoost() => Play(boost, 0.7f);

        void Build()
        {
            // Precisa de um (e só um) ouvinte; a câmera da cena costuma ter.
            if (FindAnyObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();

            // Cada fonte num objeto próprio, para o filtro valer só para o motor.
            var engineObject = new GameObject("Engine");
            engineObject.transform.SetParent(transform, false);
            engine = CreateSource(engineObject);
            engine.clip = Load("engine", SynthClips.Engine);
            engine.loop = true;
            engine.volume = 0f;
            engineFilter = engineObject.AddComponent<AudioLowPassFilter>();
            engineFilter.cutoffFrequency = cutoff;
            engine.Play();

            var effectsObject = new GameObject("Effects");
            effectsObject.transform.SetParent(transform, false);
            effects = CreateSource(effectsObject);

            click = Load("click", SynthClips.Click);
            purchase = Load("purchase", SynthClips.Purchase);
            boost = Load("boost", SynthClips.Boost);
        }

        static AudioSource CreateSource(GameObject go)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        void Play(AudioClip clip, float gain)
        {
            if (clip != null && effectsLevel > 0f)
                effects.PlayOneShot(clip, gain * effectsLevel);
        }

        /// <summary>O arquivo em Resources/Audio, se existir; senão, o som gerado.</summary>
        AudioClip Load(string name, Func<float[]> synthesize)
        {
            var file = Resources.Load<AudioClip>(ResourceFolder + name);
            if (file != null)
                return file;

            float[] samples = synthesize();
            var clip = AudioClip.Create(name, samples.Length, 1, SynthClips.SampleRate, false);
            clip.SetData(samples, 0);
            generated.Add(clip);
            return clip;
        }

        /// <summary>Volume percebido: a curva ao quadrado deixa o controle mais natural.</summary>
        static float Curve(int percent)
        {
            float value = Mathf.Clamp01(percent / 100f);
            return value * value;
        }

        void OnDestroy()
        {
            foreach (var clip in generated)
            {
                if (clip != null)
                    Destroy(clip);
            }
            generated.Clear();
        }
    }
}
