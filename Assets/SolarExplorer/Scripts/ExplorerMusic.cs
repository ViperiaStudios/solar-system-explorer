using UnityEngine;

namespace SolarExplorer
{
    // Lives on the explorer itself so switching between maps never restarts the music.
    [DisallowMultipleComponent]
    public sealed class ExplorerMusic : MonoBehaviour
    {
        public const string Folder = "Music/Nocturnal Mod";
        private readonly System.Random random = new System.Random();
        private readonly AudioSource[] players = new AudioSource[2];
        private AudioClip[] tracks;
        private int cursor, nextPlayer;
        private double nextStart;

        private void Awake()
        {
            tracks = Resources.LoadAll<AudioClip>(Folder);
            if (tracks.Length == 0)
            {
                Debug.LogWarning("No music found in Resources/" + Folder);
                enabled = false;
                return;
            }
            cursor = tracks.Length;
            for (int i = 0; i < players.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0;
                source.volume = .5f;
                players[i] = source;
            }
        }

        private void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += RestartAudio;
            nextStart = 0;
        }

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= RestartAudio;
            foreach (var player in players) if (player != null) player.Stop();
        }

        private void RestartAudio(bool deviceChanged)
        {
            // A device change can reset the audio clock and invalidate scheduled starts.
            foreach (var player in players) player.Stop();
            nextStart = 0;
        }

        private void Update()
        {
            double now = AudioSettings.dspTime;
            if (nextStart > now + 1.5) return;

            // Prepare the next stream on the idle source while the current song finishes.
            var player = players[nextPlayer];
            var clip = NextTrack();
            // A reshuffle can put the same clip back on this source after one other song.
            player.Stop();
            player.clip = clip;
            player.timeSamples = 0;
            if (nextStart <= now) nextStart = now + .15;
            player.PlayScheduled(nextStart);
            nextStart += (double)clip.samples / clip.frequency;
            nextPlayer = 1 - nextPlayer;
        }

        private AudioClip NextTrack()
        {
            if (cursor == tracks.Length)
            {
                var previous = players[1-nextPlayer].clip;
                for (int i = tracks.Length - 1; i > 0; i--)
                    Swap(i, random.Next(i + 1));
                if (tracks.Length > 1 && tracks[0] == previous)
                    Swap(0, random.Next(1, tracks.Length));
                cursor = 0;
            }
            return tracks[cursor++];
        }

        private void Swap(int a, int b)
        {
            var track = tracks[a];
            tracks[a] = tracks[b];
            tracks[b] = track;
        }
    }
}
