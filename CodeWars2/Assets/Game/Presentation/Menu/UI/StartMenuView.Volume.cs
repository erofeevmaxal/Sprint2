using Sprint2.Presentation.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Sprint2.Presentation.Menu
{
    public sealed partial class StartMenuView
    {
        public Button MusicDown, MusicUp, EffectsDown, EffectsUp;
        public Text MusicLevel, EffectsLevel;

        private void BindVolume(AudioSource click)
        {
            float baseVolume = click.volume;
            click.volume = baseVolume * SoundLevels.Effects.Gain;
            Bind(SoundLevels.Music, MusicLevel, MusicDown, MusicUp);
            Bind(SoundLevels.Effects, EffectsLevel, EffectsDown, EffectsUp);

            void Bind(SoundLevels level, Text label, Button down, Button up)
            {
                label.text = level.Caption;
                down.onClick.AddListener(() => Change(-1));
                up.onClick.AddListener(() => Change(1));

                void Change(int step)
                {
                    level.Adjust(step);
                    label.text = level.Caption;
                    click.volume = baseVolume * SoundLevels.Effects.Gain;
                }
            }
        }
    }
}
