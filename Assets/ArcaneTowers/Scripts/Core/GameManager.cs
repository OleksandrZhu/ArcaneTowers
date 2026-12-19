using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers
{
    public enum MatchState { Playing, Finished }
    public enum MatchResult { None, Victory, Defeat, Draw }

    public class GameManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private float duration = 240f;
        public float TimeRemaining { get; private set; }
        public MatchState State { get; private set; }
        public MatchResult Result { get; private set; }
        public event Action<MatchResult> Finished;

        private void Start()
        {
            TimeRemaining = duration;
            State = MatchState.Playing;
            Result = MatchResult.None;
        }

        private void Update()
        {
            if (State != MatchState.Playing) return;
            TimeRemaining = Mathf.Max(0, TimeRemaining - Time.deltaTime);
        }

        public void Finish(MatchResult result)
        {
            if (State != MatchState.Playing || result == MatchResult.None) return;
            State = MatchState.Finished;
            Result = result;
            Finished?.Invoke(result);
        }

        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
