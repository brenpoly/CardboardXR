using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace CardboardXR.Demos.Basketball
{
    // The demo checks the swept scoring segment earlier in each physics tick. Updating the previous
    // position afterwards preserves that segment even for fast throws that cross the rim in one step.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable), typeof(SphereCollider))]
    public class BasketballBall : MonoBehaviour
    {
        Rigidbody m_Body;
        XRGrabInteractable m_Grab;
        Vector3 m_Spawn;
        Quaternion m_SpawnRotation;
        Vector3 m_Previous;
        bool m_Armed;
        float m_ThrownAt = float.NegativeInfinity;

        public event Action<Vector3> Scored;
        public Rigidbody Body => m_Body;

        void Awake()
        {
            m_Body = GetComponent<Rigidbody>();
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Spawn = transform.position;
            m_SpawnRotation = transform.rotation;
            m_Previous = transform.position;
        }

        void OnEnable()
        {
            m_Grab.selectEntered.AddListener(OnGrabbed);
            m_Grab.selectExited.AddListener(OnReleased);
            m_Previous = transform.position;
        }

        void OnDisable()
        {
            m_Grab.selectEntered.RemoveListener(OnGrabbed);
            m_Grab.selectExited.RemoveListener(OnReleased);
        }

        void OnGrabbed(SelectEnterEventArgs _) => m_Armed = false;

        void OnReleased(SelectExitEventArgs args)
        {
            if (args.isCanceled)
            {
                m_Armed = false;
                return;
            }
            // XRI writes the measured detach velocity just after this callback. FixedUpdate clamps it
            // for a short window, once it has actually arrived.
            m_ThrownAt = Time.time;
            m_Armed = true;
        }

        void FixedUpdate()
        {
            var current = m_Body.position;
            if (!m_Grab.isSelected && Time.time - m_ThrownAt < 0.2f)
            {
                m_Body.linearVelocity = BasketballRules.ClampThrow(m_Body.linearVelocity);
                if (m_Body.angularVelocity.sqrMagnitude > 30f * 30f)
                    m_Body.angularVelocity = m_Body.angularVelocity.normalized * 30f;
            }
            if (!m_Grab.isSelected && current.y < BasketballRules.LostDepth)
            {
                ResetBall();
                return;
            }
            m_Previous = current;
        }

        public bool CheckScore(Vector3 rimCenter, float scoringRadius)
        {
            var current = m_Body.position;
            if (!m_Armed || !BasketballRules.TryScore(m_Previous, current, m_Body.linearVelocity,
                    rimCenter, scoringRadius, out var crossing))
                return false;
            m_Armed = false;
            Scored?.Invoke(crossing);
            return true;
        }

        public void ResetBall()
        {
            m_Grab.enabled = false;
            m_Body.position = m_Spawn;
            m_Body.rotation = m_SpawnRotation;
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
            m_Body.Sleep();
            m_Previous = m_Spawn;
            m_Armed = false;
            m_Grab.enabled = true;
        }
    }
}
