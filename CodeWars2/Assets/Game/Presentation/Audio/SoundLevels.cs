using UnityEngine;

namespace Sprint2.Presentation.Audio
{
    internal sealed class SoundLevels
    {
        internal static readonly SoundLevels Music = new("Audio.Music", "Музыка");
        internal static readonly SoundLevels Effects = new("Audio.Effects", "Эффекты");

        private readonly string key;
        private readonly string label;
        private int percent;

        internal float Gain => percent / 100f;
        internal string Caption => $"{label}  {percent}%";

        private SoundLevels(string key, string label)
        {
            this.key = key;
            this.label = label;
            percent = PlayerPrefs.GetInt(key, 100);
        }

        internal void Adjust(int step)
        {
            percent = Mathf.Clamp(percent + step * 10, 0, 100);
            PlayerPrefs.SetInt(key, percent);
            PlayerPrefs.Save();
        }
    }
}
