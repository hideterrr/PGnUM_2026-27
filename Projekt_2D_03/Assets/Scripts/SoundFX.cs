using UnityEngine;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Procedural 2D sound effects generator so gameplay has immediate audio feedback
    /// without requiring external audio asset files.
    /// </summary>
    public static class SoundFX
    {
        private static AudioClip _collectClip;
        private static AudioClip _hurtClip;
        private static AudioClip _winClip;
        private static AudioClip _loseClip;

        public static void PlayCollect(AudioSource source)
        {
            if (source == null) return;
            if (_collectClip == null)
                _collectClip = CreateToneSequence("CollectFish", new[] { 660f, 880f, 1175f }, 0.07f, 0.22f);
            source.PlayOneShot(_collectClip);
        }

        public static void PlayHurt(AudioSource source)
        {
            if (source == null) return;
            if (_hurtClip == null)
                _hurtClip = CreateToneSequence("SeaLionHit", new[] { 300f, 210f, 140f }, 0.11f, 0.28f);
            source.PlayOneShot(_hurtClip);
        }

        public static void PlayWin(AudioSource source)
        {
            if (source == null) return;
            if (_winClip == null)
                _winClip = CreateToneSequence("WinFanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.25f);
            source.PlayOneShot(_winClip);
        }

        public static void PlayLose(AudioSource source)
        {
            if (source == null) return;
            if (_loseClip == null)
                _loseClip = CreateToneSequence("GameOver", new[] { 392f, 349.23f, 311.13f, 261.63f }, 0.16f, 0.25f);
            source.PlayOneShot(_loseClip);
        }

        private static AudioClip CreateToneSequence(string clipName, float[] freqs, float noteDuration, float volume)
        {
            const int sampleRate = 44100;
            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteDuration));
            int totalSamples = samplesPerNote * freqs.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                float freq = freqs[n];
                int offset = n * samplesPerNote;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / sampleRate;
                    float env = 1f - ((float)i / samplesPerNote);
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * volume;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
