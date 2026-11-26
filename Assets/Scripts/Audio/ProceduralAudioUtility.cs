using UnityEngine;

namespace FinalOhmsLaw.Audio
{
    public static class ProceduralAudioUtility
    {
        private static AudioClip _plugSnapClip;
        private static AudioClip _switchClackClip;
        private static AudioClip _knobTickClip;
        private static AudioClip _hoverClip;
        private static AudioClip _errorClip;
        private static AudioClip _confirmationClip;

        public static AudioClip GetPlugSnapClip()
        {
            if (_plugSnapClip == null)
            {
                _plugSnapClip = CreateClickClip("PlugSnap", 1200f, 0.045f, 0.35f);
            }
            return _plugSnapClip;
        }

        public static AudioClip GetErrorClip()
        {
            if (_errorClip == null)
            {
                _errorClip = CreatePureToneClip("ErrorBuzzer", 220f, 0.15f, 0.30f);
            }
            return _errorClip;
        }

        public static AudioClip GetConfirmationClip()
        {
            if (_confirmationClip == null)
            {
                _confirmationClip = CreatePureToneClip("ConfirmChime", 1320f, 0.08f, 0.25f);
            }
            return _confirmationClip;
        }

        public static AudioClip GetSwitchClackClip()
        {
            if (_switchClackClip == null)
            {
                _switchClackClip = CreateHeavyClickClip("SwitchClack", 450f, 0.08f, 0.5f);
            }
            return _switchClackClip;
        }

        public static AudioClip GetKnobTickClip()
        {
            if (_knobTickClip == null)
            {
                _knobTickClip = CreateClickClip("KnobTick", 2400f, 0.015f, 0.2f);
            }
            return _knobTickClip;
        }

        public static AudioClip GetHoverClip()
        {
            if (_hoverClip == null)
            {
                _hoverClip = CreatePureToneClip("HoverTone", 880f, 0.05f, 0.15f);
            }
            return _hoverClip;
        }

        public static void PlayClipAt(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, volume);
        }

        private static AudioClip CreateClickClip(string name, float freq, float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * 80f);
                float noise = (Random.value * 2f - 1f) * 0.4f;
                float sine = Mathf.Sin(2f * Mathf.PI * freq * t);
                samples[i] = (sine * 0.6f + noise) * decay * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateHeavyClickClip(string name, float freq, float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float decay = Mathf.Exp(-t * 35f);
                float sine = Mathf.Sin(2f * Mathf.PI * freq * (1f - t * 5f) * t);
                float noise = (Random.value * 2f - 1f) * 0.3f;
                samples[i] = (sine + noise) * decay * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreatePureToneClip(string name, float freq, float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Sin(Mathf.PI * (t / duration));
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
