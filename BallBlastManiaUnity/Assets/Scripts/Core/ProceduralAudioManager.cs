using BallBlastMania.Data;
using UnityEngine;

namespace BallBlastMania.Core
{
    /// <summary>
    /// Procedural Web/Mobile/Desktop-safe Audio synthesizer so every action has
    /// punchy arcade feedback with zero external audio asset dependencies.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        private AudioSource _sfxSource;
        private AudioClip _fireClip;
        private AudioClip _hitClip;
        private AudioClip _critClip;
        private AudioClip _shatterClip;
        private AudioClip _coinClip;
        private AudioClip _powerUpClip;
        private AudioClip _winClip;
        private AudioClip _loseClip;
        private AudioClip _upgradeClip;

        private float _lastFireTime;
        private float _lastHitTime;

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _fireClip = SynthesizeTone("Fire", 0.065f, 320f, 110f, 0.22f, true);
            _hitClip = SynthesizeTone("Hit", 0.045f, 640f, 480f, 0.14f, false);
            _critClip = SynthesizeChime("Crit", 0.14f, new[] { 880f, 1320f }, 0.25f);
            _shatterClip = SynthesizeShatter("Shatter", 0.26f, 0.38f);
            _coinClip = SynthesizeChime("Coin", 0.13f, new[] { 1046f, 1568f }, 0.20f);
            _powerUpClip = SynthesizeChime("PowerUp", 0.28f, new[] { 523f, 659f, 784f, 1046f }, 0.28f);
            _winClip = SynthesizeChime("Win", 0.55f, new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.34f);
            _loseClip = SynthesizeChime("Lose", 0.45f, new[] { 440f, 349f, 293f, 220f }, 0.32f);
            _upgradeClip = SynthesizeChime("Upgrade", 0.24f, new[] { 659f, 880f, 1175f, 1568f }, 0.30f);
        }

        public void PlayFire()
        {
            if (!SaveManager.SoundEnabled || Time.time - _lastFireTime < 0.045f) return;
            _lastFireTime = Time.time;
            _sfxSource.pitch = Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(_fireClip, 0.55f);
        }

        public void PlayHit(bool isCrit)
        {
            if (!SaveManager.SoundEnabled) return;
            if (isCrit)
            {
                _sfxSource.pitch = Random.Range(0.95f, 1.12f);
                _sfxSource.PlayOneShot(_critClip, 0.7f);
                return;
            }
            if (Time.time - _lastHitTime < 0.035f) return;
            _lastHitTime = Time.time;
            _sfxSource.pitch = Random.Range(0.9f, 1.15f);
            _sfxSource.PlayOneShot(_hitClip, 0.42f);
        }

        public void PlayShatter(bool isBoss = false)
        {
            if (!SaveManager.SoundEnabled) return;
            _sfxSource.pitch = isBoss ? 0.72f : Random.Range(0.88f, 1.15f);
            _sfxSource.PlayOneShot(_shatterClip, isBoss ? 0.95f : 0.72f);
        }

        public void PlayCoin(int combo = 1)
        {
            if (!SaveManager.SoundEnabled) return;
            _sfxSource.pitch = Mathf.Clamp(0.95f + combo * 0.04f, 0.95f, 1.45f);
            _sfxSource.PlayOneShot(_coinClip, 0.55f);
        }

        public void PlayPowerUp()
        {
            if (!SaveManager.SoundEnabled) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_powerUpClip, 0.75f);
        }

        public void PlayWin()
        {
            if (!SaveManager.SoundEnabled) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_winClip, 0.85f);
        }

        public void PlayLose()
        {
            if (!SaveManager.SoundEnabled) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_loseClip, 0.85f);
        }

        public void PlayUpgrade()
        {
            if (!SaveManager.SoundEnabled) return;
            _sfxSource.pitch = 1.05f;
            _sfxSource.PlayOneShot(_upgradeClip, 0.85f);
        }

        private static AudioClip SynthesizeTone(string name, float duration, float startFreq, float endFreq, float volume, bool addNoise)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sr;
                float env = (1f - t) * (1f - t);
                float sig = Mathf.Sin(phase);
                if (addNoise) sig = sig * 0.75f + (Random.value * 2f - 1f) * 0.25f;
                data[i] = sig * env * volume;
            }
            var clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeShatter(string name, float duration, float volume)
        {
            const int sr = 22050;
            int samples = Mathf.RoundToInt(sr * duration);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(160f, 38f, t);
                phase += 2f * Mathf.PI * freq / sr;
                float boom = Mathf.Sin(phase) * Mathf.Exp(-t * 5.5f);
                float crunch = (Random.value * 2f - 1f) * Mathf.Exp(-t * 8.0f) * 0.65f;
                data[i] = Mathf.Clamp((boom + crunch) * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeChime(string name, float duration, float[] notes, float volume)
        {
            const int sr = 22050;
            int samples = Mathf.RoundToInt(sr * duration);
            float[] data = new float[samples];
            int perNote = Mathf.Max(1, samples / notes.Length);
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int start = n * perNote;
                int end = Mathf.Min(samples, start + perNote + sr / 20);
                for (int i = start; i < end; i++)
                {
                    float localT = (float)(i - start) / Mathf.Max(1, end - start);
                    float env = Mathf.Sin(Mathf.Min(1f, localT * 8f) * Mathf.PI * 0.5f) * (1f - localT);
                    data[i] += Mathf.Sin(2f * Mathf.PI * freq * (i - start) / sr) * env * volume;
                }
            }
            var clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
