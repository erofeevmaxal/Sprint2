using Sprint2.Match;
using UnityEngine;

namespace Sprint2.Presentation.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed partial class MatchSounds : MonoBehaviour
    {
        [Header("Controls")]
        public AudioClip HintPopup;
        public AudioClip Click;
        public AudioClip Card;
        public AudioClip Block;
        public AudioClip MarkerRemoved;
        public AudioClip Rejected;
        public AudioClip Assigned;

        [Header("Arena")]
        public AudioClip Signal;
        public AudioClip Deploy;
        public AudioClip Shot;
        public AudioClip Splash;
        public AudioClip Hit;
        public AudioClip Destroyed;

        [Header("Results")]
        public AudioClip Victory;
        public AudioClip Defeat;
        public AudioClip Draw;

        private AudioSource source;
        private int blockFrame = -1;
        private ArenaEvents previous;
        private float nextSignal;
        private float nextShot;
        private float nextSplash;
        private float nextHit;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            ApplyVolume();
        }

        internal void ApplyVolume()
        {
            source.volume = SoundLevels.Effects.Gain;
            Music.volume = Mathf.Min(Music.volume, SoundLevels.Music.Gain * .24f);
        }

        private float nextHint;

        internal void PlayHint()
        {
            if (Time.unscaledTime < nextHint) return;
            nextHint = Time.unscaledTime + .2f;
            source.PlayOneShot(HintPopup, .42f);
        }

        internal void SelectCard() => source.PlayOneShot(Card, 0.83f);
        internal void ClickButton()
        {
            if (blockFrame != Time.frameCount) source.PlayOneShot(Click, 0.3f);
        }

        internal void PlaceBlock() => PlayEdit(Block);
        internal void RemoveMarker() => PlayEdit(MarkerRemoved);

        private void PlayEdit(AudioClip clip)
        {
            blockFrame = Time.frameCount;
            source.PlayOneShot(clip, 0.77f);
        }

        internal void RejectProgram() => source.PlayOneShot(Rejected, 0.73f);
        internal void AssignProgram() => source.PlayOneShot(Assigned, 0.86f);

        internal void GiveSignal(bool manual = false)
        {
            if (!manual && Time.unscaledTime < nextSignal) return;
            nextSignal = Time.unscaledTime + 0.18f;
            source.PlayOneShot(Signal, 0.65f);
        }

        internal void PlayArena(in ArenaEvents current)
        {
            if (current.Deployments != previous.Deployments) source.PlayOneShot(Deploy);
            if (current.Shots != previous.Shots) PlayBurst(Shot, 0.61f, ref nextShot);
            if (current.Splashes != previous.Splashes) PlayBurst(Splash, 0.68f, ref nextSplash);
            if (current.RobotHits != previous.RobotHits) PlayBurst(Hit, 0.67f, ref nextHit);
            if (current.RobotLosses != previous.RobotLosses) source.PlayOneShot(Destroyed, 0.91f);

            previous = current;
        }

        private void PlayBurst(AudioClip clip, float gain, ref float next)
        {
            if (Time.unscaledTime < next) return;
            source.PlayOneShot(clip, gain);
            next = Time.unscaledTime + 0.075f;
        }

        internal void PlayResult(int winner, int player)
        {
            if (winner == 0) source.PlayOneShot(Draw, 0.83f);
            else if (winner == (player == 0 ? 1 : -1)) source.PlayOneShot(Victory, 0.92f);
            else source.PlayOneShot(Defeat, 0.82f);
        }
    }
}
