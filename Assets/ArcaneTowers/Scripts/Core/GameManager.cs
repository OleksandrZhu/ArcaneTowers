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
        [SerializeField] private Health[] playerStructures;
        [SerializeField] private Health[] computerStructures;
        public float TimeRemaining { get; private set; }
        public MatchState State { get; private set; }
        public MatchResult Result { get; private set; }
        public event Action<MatchResult> Finished;

        public bool IsFortress(Health health) =>
            health != null &&
            ((playerStructures != null && playerStructures.Length > 0 && playerStructures[0] == health) ||
             (computerStructures != null && computerStructures.Length > 0 && computerStructures[0] == health));

        private void Start()
        {
            if (!UnitCollisionLayers.IsConfigured())
                throw new InvalidOperationException("GroundUnits/AirUnits Physics collision settings are invalid.");
            Time.timeScale = 1f;
            TimeRemaining = duration;
            State = MatchState.Playing;
            Result = MatchResult.None;
        }

        private void Update()
        {
            if (State != MatchState.Playing) return;
            TimeRemaining = Mathf.Max(0, TimeRemaining - Time.deltaTime);
            bool playerLost = playerStructures.Length > 0 && playerStructures[0] != null && playerStructures[0].CurrentHp <= 0;
            bool computerLost = computerStructures.Length > 0 && computerStructures[0] != null && computerStructures[0].CurrentHp <= 0;
            if (playerLost || computerLost)
                Finish(playerLost && computerLost ? MatchResult.Draw : playerLost ? MatchResult.Defeat : MatchResult.Victory);
            else if (TimeRemaining <= 0)
                Finish(CompareStructures());
        }

        private MatchResult CompareStructures()
        {
            int playerDown = 0, computerDown = 0, playerHp = 0, computerHp = 0;
            foreach (var h in playerStructures)
                if (h != null) { playerHp += h.CurrentHp; if (h.CurrentHp <= 0) playerDown++; }
            foreach (var h in computerStructures)
                if (h != null) { computerHp += h.CurrentHp; if (h.CurrentHp <= 0) computerDown++; }
            if (computerDown != playerDown) return computerDown > playerDown ? MatchResult.Victory : MatchResult.Defeat;
            if (playerHp != computerHp) return playerHp > computerHp ? MatchResult.Victory : MatchResult.Defeat;
            return MatchResult.Draw;
        }

        public void Finish(MatchResult result)
        {
            if (State != MatchState.Playing || result == MatchResult.None) return;
            State = MatchState.Finished;
            Time.timeScale = 0f;
            Result = result;
            Finished?.Invoke(result);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
