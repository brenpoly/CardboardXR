using CardboardXR.Demos;
using CardboardXR.UI;
using TMPro;
using UnityEngine;

namespace CardboardXR.Demos.Basketball
{
    public class BasketballDemo : Demo
    {
        [SerializeField] Transform m_RimCenter;
        [SerializeField] BasketballBall[] m_Balls;

        TMP_Text m_ScoreText;
        int m_Score;

        void Awake()
        {
            var board = M3.Canvas("Basketball Scoreboard", transform, new Vector2(320f, 112f), 3.5f,
                new Color(0.035f, 0.045f, 0.06f, 0.96f), 18f);
            board.SetPositionAndRotation(m_RimCenter.position + new Vector3(0f, 0.78f, 0.34f),
                Quaternion.Euler(0f, 180f, 0f));
            M3.Text("Title", board, "BASKETBALL", M3Theme.Type.LabelLarge, new Vector2(0f, 28f),
                new Vector2(290f, 30f), new Color(0.92f, 0.95f, 1f));
            m_ScoreText = M3.Text("Score", board, "0", M3Theme.Type.HeadlineSmall, new Vector2(0f, -18f),
                new Vector2(290f, 58f), new Color(1f, 0.64f, 0.15f));
        }

        public override void OnDemoEnter(CoreServices core)
        {
            m_Score = 0;
            UpdateScore();
            foreach (var ball in m_Balls)
                ball.ResetBall();
        }

        void FixedUpdate()
        {
            if (m_RimCenter == null)
                return;
            // The ball centre must clear the ring tube and its own radius, not merely cross the
            // rim's outer circle.
            var scoringRadius = BasketballRules.RimRadius - BasketballRules.BallRadius - 0.005f;
            foreach (var ball in m_Balls)
            {
                if (ball != null && ball.CheckScore(m_RimCenter.position, scoringRadius))
                {
                    m_Score++;
                    UpdateScore();
                }
            }
        }

        void UpdateScore()
        {
            if (m_ScoreText != null)
                m_ScoreText.text = m_Score.ToString();
        }
    }
}
