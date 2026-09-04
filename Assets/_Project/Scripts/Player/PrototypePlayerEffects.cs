using System.Collections;
using MazeParty.Config;
using UnityEngine;

namespace MazeParty.Player
{
    public enum PrototypeActionState
    {
        Grounded,
        LaunchRise,
        LaunchObserve,
        LaunchFall,
        PortalSink,
        PortalHidden,
        PortalFall,
        LandingRecovery
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypePlayerEffects : MonoBehaviour
    {
        [SerializeField] private MazePrototypeSettings settings;
        [SerializeField] private Transform visualPivot;
        [SerializeField] private Renderer statusRenderer;
        [SerializeField] private Transform[] portalAnchors;

        private CharacterController characterController;
        private Coroutine activeRoutine;
        private float protectionEndsAt;
        private Vector3 visualStartLocalPosition;

        public PrototypeActionState State { get; private set; } = PrototypeActionState.Grounded;
        public bool CanMove => State == PrototypeActionState.Grounded;
        public bool IsBusy => State != PrototypeActionState.Grounded;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (visualPivot == null)
            {
                visualPivot = transform;
            }

            visualStartLocalPosition = visualPivot.localPosition;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.L))
            {
                TryLaunchInPlace();
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                TryBlackHoleMove();
            }

            UpdateProtectionVisual();
        }

        public void TryLaunchInPlace()
        {
            if (settings == null || IsBusy || Time.time < protectionEndsAt)
            {
                return;
            }

            StartEffect(LaunchRoutine(transform.position));
        }

        public void TryBlackHoleMove()
        {
            if (settings == null || IsBusy)
            {
                return;
            }

            Transform destination = PickPortalAnchor();
            if (destination == null)
            {
                return;
            }

            StartEffect(BlackHoleRoutine(destination.position));
        }

        private void StartEffect(IEnumerator routine)
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
            }

            activeRoutine = StartCoroutine(routine);
        }

        private IEnumerator LaunchRoutine(Vector3 groundPosition)
        {
            characterController.enabled = false;
            transform.position = groundPosition;

            yield return AnimateVertical(
                PrototypeActionState.LaunchRise,
                0f,
                settings.launchHeight,
                settings.launchRiseSeconds,
                spin: true);

            yield return AnimateVertical(
                PrototypeActionState.LaunchObserve,
                settings.launchHeight,
                settings.launchHeight,
                settings.launchObserveSeconds,
                spin: true);

            yield return AnimateVertical(
                PrototypeActionState.LaunchFall,
                settings.launchHeight,
                0f,
                settings.launchFallSeconds,
                spin: false);

            yield return FinishLanding();
        }

        private IEnumerator BlackHoleRoutine(Vector3 destination)
        {
            characterController.enabled = false;

            yield return AnimateVertical(
                PrototypeActionState.PortalSink,
                0f,
                -1.5f,
                settings.sinkSeconds,
                spin: true);

            State = PrototypeActionState.PortalHidden;
            SetVisualActive(false);
            yield return new WaitForSeconds(settings.hiddenSeconds);

            transform.position = destination;
            SetVisualActive(true);
            visualPivot.localPosition = visualStartLocalPosition + Vector3.up * settings.portalFallHeight;

            yield return AnimateVertical(
                PrototypeActionState.PortalFall,
                settings.portalFallHeight,
                0f,
                settings.portalFallSeconds,
                spin: false);

            yield return FinishLanding();
        }

        private IEnumerator AnimateVertical(
            PrototypeActionState state,
            float fromHeight,
            float toHeight,
            float seconds,
            bool spin)
        {
            State = state;
            float elapsed = 0f;
            float safeSeconds = Mathf.Max(seconds, 0.0001f);

            while (elapsed < safeSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeSeconds);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                float height = Mathf.Lerp(fromHeight, toHeight, eased);

                visualPivot.localPosition = visualStartLocalPosition + Vector3.up * height;

                if (spin)
                {
                    float degrees = 360f * settings.launchSpinTurns * t;
                    visualPivot.localRotation = Quaternion.Euler(0f, degrees, 0f);
                }

                yield return null;
            }
        }

        private IEnumerator FinishLanding()
        {
            visualPivot.localPosition = visualStartLocalPosition;
            visualPivot.localRotation = Quaternion.identity;

            State = PrototypeActionState.LandingRecovery;
            protectionEndsAt = Time.time + settings.landingProtectionSeconds;
            yield return new WaitForSeconds(settings.landingRecoverySeconds);

            characterController.enabled = true;
            State = PrototypeActionState.Grounded;
            activeRoutine = null;
        }

        private Transform PickPortalAnchor()
        {
            if (portalAnchors == null || portalAnchors.Length == 0)
            {
                return null;
            }

            Transform best = null;
            float bestDistance = 0f;
            Vector3 current = transform.position;

            foreach (Transform anchor in portalAnchors)
            {
                if (anchor == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(current, anchor.position);
                if (best == null || distance > bestDistance)
                {
                    best = anchor;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private void SetVisualActive(bool active)
        {
            if (visualPivot != null)
            {
                visualPivot.gameObject.SetActive(active);
            }
        }

        private void UpdateProtectionVisual()
        {
            if (statusRenderer == null)
            {
                return;
            }

            statusRenderer.enabled = Time.time < protectionEndsAt;
        }
    }
}
