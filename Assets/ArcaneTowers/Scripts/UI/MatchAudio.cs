using UnityEngine;

namespace ArcaneTowers
{
    public class MatchAudio : MonoBehaviour
    {
        private AudioSource source;
        private AudioSource music;
        private AudioClip selectClip;
        private AudioClip playClip;
        private AudioClip resultClip;
        private GameManager match;
        private CardSystem cards;

        public void Initialize(GameManager manager, CardSystem cardSystem)
        {
            match = manager;
            cards = cardSystem;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0.55f;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.spatialBlend = 0;
            music.loop = true;
            music.volume = 0.22f;
            music.clip = Resources.Load<AudioClip>("Audio/ArenaMusic");
            if (music.clip != null) music.Play();
            selectClip = Resources.Load<AudioClip>("Audio/Select");
            playClip = Resources.Load<AudioClip>("Audio/PlayCard");
            resultClip = Resources.Load<AudioClip>("Audio/Result");
            if (cards != null) cards.Changed += CardPlayed;
            if (match != null) match.Finished += MatchFinished;
        }

        public void Select() => Play(selectClip);
        private void CardPlayed() => Play(playClip);
        private void MatchFinished(MatchResult result)
        {
            if (music != null) music.Stop();
            Play(resultClip);
        }

        private void Play(AudioClip clip)
        {
            if (source != null && clip != null) source.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            if (cards != null) cards.Changed -= CardPlayed;
            if (match != null) match.Finished -= MatchFinished;
        }
    }
}