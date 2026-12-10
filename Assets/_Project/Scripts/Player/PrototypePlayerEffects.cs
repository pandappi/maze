using System.Collections;
using MazeParty.Config;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeParty.Player
{
    public enum PrototypeActionState
    {
        Grounded,
        PortalSink = 4,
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
        private Quaternion visualStartLocalRotation;
        private readonly Transform[] flailParts = new Transform[4];
        private readonly Quaternion[] flailPartStartRotations = new Quaternion[4];
        private Material portalMaterial;
        private Material facePanelMaterial;
        private Material faceLightMaterial;
        private MazePrototypeSettings RuntimeSettings
        {
            get
            {
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<MazePrototypeSettings>();
                }

                return settings;
            }
        }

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
            visualStartLocalRotation = visualPivot.localRotation;
            EnsureFlailParts();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                UpdateProtectionVisual();
                return;
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                TryBlackHoleMove();
            }

            UpdateProtectionVisual();
        }

        public void TryBlackHoleMove()
        {
            if (IsBusy)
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

        private IEnumerator BlackHoleRoutine(Vector3 destination)
        {
            characterController.enabled = false;
            MazePrototypeSettings activeSettings = RuntimeSettings;
            GameObject entrancePortal = CreatePortalDisk(transform.position, onGround: true);

            yield return AnimateVertical(
                PrototypeActionState.PortalSink,
                0f,
                -1.5f,
                activeSettings.sinkSeconds,
                spin: false);

            State = PrototypeActionState.PortalHidden;
            SetVisualActive(false);
            yield return new WaitForSeconds(activeSettings.hiddenSeconds);
            Destroy(entrancePortal);

            transform.position = destination;
            GameObject exitPortal = CreatePortalDisk(destination + Vector3.up * activeSettings.launchHeight, onGround: false);
            SetVisualActive(true);
            visualPivot.localPosition = visualStartLocalPosition + Vector3.up * activeSettings.launchHeight;

            yield return FreeFallRoutine(
                PrototypeActionState.PortalFall,
                activeSettings.launchHeight,
                activeSettings.launchGravity,
                spin: true);

            Destroy(exitPortal);

            yield return FinishLanding();
        }

        private IEnumerator FreeFallRoutine(
            PrototypeActionState state,
            float startHeight,
            float gravity,
            bool spin)
        {
            State = state;
            float safeGravity = Mathf.Max(0.001f, gravity);
            float height = Mathf.Max(0f, startHeight);
            float verticalSpeed = 0f;

            while (height > 0f)
            {
                verticalSpeed += safeGravity * Time.deltaTime;
                height = Mathf.Max(0f, height - verticalSpeed * Time.deltaTime);
                visualPivot.localPosition = visualStartLocalPosition + Vector3.up * height;

                if (spin)
                {
                    PlayAirborneFlail();
                }

                yield return null;
            }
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

                if (state == PrototypeActionState.PortalSink)
                {
                    PlayBlackHoleSinkFlap();
                }
                else if (spin)
                {
                    PlayAirborneFlail();
                }

                yield return null;
            }
        }

        private void PlayAirborneFlail()
        {
            visualPivot.Rotate(
                new Vector3(1f, 0.18f, 0.1f).normalized,
                RuntimeSettings.spinDegreesPerSecond * Time.deltaTime,
                Space.Self);

            float wave = Time.time * 16f;
            for (int i = 0; i < flailParts.Length; i++)
            {
                Transform part = flailParts[i];
                if (part == null)
                {
                    continue;
                }

                float swing = Mathf.Sin(wave + i * 1.7f) * 70f;
                float twist = Mathf.Cos(wave * 0.75f + i) * 35f;
                float side = i < 2 ? 1f : -1f;
                part.localRotation = flailPartStartRotations[i] * Quaternion.Euler(swing, twist * side, 0f);
            }
        }

        private void PlayBlackHoleSinkFlap()
        {
            float flap = Mathf.Sin(Time.time * 22f) * 24f;
            for (int i = 0; i < flailParts.Length; i++)
            {
                Transform part = flailParts[i];
                if (part == null)
                {
                    continue;
                }

                if (i < 2)
                {
                    float side = i == 0 ? -1f : 1f;
                    part.localRotation = Quaternion.Euler(0f, 0f, side * (150f + flap));
                }
                else
                {
                    part.localRotation = flailPartStartRotations[i];
                }
            }
        }

        private void EnsureFlailParts()
        {
            if (visualPivot == null || flailParts[0] != null)
            {
                return;
            }

            Renderer bodyRenderer = visualPivot.GetComponent<Renderer>();
            Material bodyMaterial = bodyRenderer != null ? bodyRenderer.sharedMaterial : null;
            if (bodyRenderer != null)
            {
                bodyRenderer.enabled = false;
            }

            CreateBodyPart("Flat Round Body", PrimitiveType.Cylinder, new Vector3(0f, -0.02f, 0f), new Vector3(0.5f, 0.35f, 0.5f), Quaternion.identity, bodyMaterial);
            CreateBodyPart("Round Head Dome", PrimitiveType.Sphere, new Vector3(0f, 0.38f, 0f), new Vector3(0.5f, 0.36f, 0.5f), Quaternion.identity, bodyMaterial);
            flailParts[0] = CreateBodyPart("Left Round Arm", PrimitiveType.Capsule, new Vector3(-0.58f, 0.08f, 0f), new Vector3(0.17f, 0.4f, 0.17f), Quaternion.Euler(0f, 0f, -32f), bodyMaterial);
            flailParts[1] = CreateBodyPart("Right Round Arm", PrimitiveType.Capsule, new Vector3(0.58f, 0.08f, 0f), new Vector3(0.17f, 0.4f, 0.17f), Quaternion.Euler(0f, 0f, 32f), bodyMaterial);
            flailParts[2] = CreateBodyPart("Left Leg", PrimitiveType.Capsule, new Vector3(-0.22f, -0.68f, 0f), new Vector3(0.2f, 0.34f, 0.2f), Quaternion.Euler(0f, 0f, 3f), bodyMaterial);
            flailParts[3] = CreateBodyPart("Right Leg", PrimitiveType.Capsule, new Vector3(0.22f, -0.68f, 0f), new Vector3(0.2f, 0.34f, 0.2f), Quaternion.Euler(0f, 0f, -3f), bodyMaterial);
            CreateLcdFace();

            for (int i = 0; i < flailParts.Length; i++)
            {
                flailPartStartRotations[i] = flailParts[i].localRotation;
            }
        }

        private Transform CreateBodyPart(
            string name,
            PrimitiveType primitiveType,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = name;
            part.transform.SetParent(visualPivot);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;

            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            return part.transform;
        }

        private void CreateLcdFace()
        {
            CreateBodyPart(
                "LCD Face Panel",
                PrimitiveType.Cube,
                new Vector3(0f, 0.22f, 0.51f),
                new Vector3(0.48f, 0.26f, 0.035f),
                Quaternion.identity,
                GetFacePanelMaterial());

            CreateFacePixel("Left Eye", new Vector3(-0.11f, 0.27f, 0.535f), new Vector3(0.065f, 0.04f, 0.02f));
            CreateFacePixel("Right Eye", new Vector3(0.11f, 0.27f, 0.535f), new Vector3(0.065f, 0.04f, 0.02f));
            CreateFacePixel("Smile", new Vector3(0f, 0.17f, 0.535f), new Vector3(0.2f, 0.03f, 0.02f));
        }

        private void CreateFacePixel(string name, Vector3 localPosition, Vector3 localScale)
        {
            CreateBodyPart(
                name,
                PrimitiveType.Cube,
                localPosition,
                localScale,
                Quaternion.identity,
                GetFaceLightMaterial());
        }

        private Material GetFacePanelMaterial()
        {
            if (facePanelMaterial == null)
            {
                facePanelMaterial = CreateRuntimeMaterial(new Color(0.02f, 0.035f, 0.04f));
            }

            return facePanelMaterial;
        }

        private Material GetFaceLightMaterial()
        {
            if (faceLightMaterial == null)
            {
                faceLightMaterial = CreateRuntimeMaterial(new Color(0.35f, 1f, 0.85f));
            }

            return faceLightMaterial;
        }

        private Material CreateRuntimeMaterial(Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Diffuse");
            }

            Material material = new Material(shader);
            material.color = color;
            return material;
        }

        private GameObject CreatePortalDisk(Vector3 position, bool onGround)
        {
            GameObject disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disk.name = onGround ? "Black Hole Entrance" : "Black Hole Exit";
            disk.transform.position = position + (onGround ? Vector3.up * 0.025f : Vector3.zero);
            disk.transform.localScale = new Vector3(
                RuntimeSettings.portalDiskRadius,
                0.025f,
                RuntimeSettings.portalDiskRadius);

            if (!onGround)
            {
                disk.transform.rotation = Quaternion.Euler(180f, 0f, 0f);
            }

            Collider collider = disk.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = disk.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetPortalMaterial();
            }

            disk.AddComponent<PrototypePortalDisk>();
            return disk;
        }

        private Material GetPortalMaterial()
        {
            if (portalMaterial != null)
            {
                return portalMaterial;
            }

            Shader shader = Shader.Find("Standard");
            portalMaterial = new Material(shader);
            portalMaterial.color = Color.black;
            return portalMaterial;
        }

        private IEnumerator FinishLanding()
        {
            visualPivot.localPosition = visualStartLocalPosition;
            visualPivot.localRotation = visualStartLocalRotation;
            ResetFlailParts();

            State = PrototypeActionState.LandingRecovery;
            MazePrototypeSettings activeSettings = RuntimeSettings;
            protectionEndsAt = Time.time + activeSettings.landingProtectionSeconds;
            yield return new WaitForSeconds(activeSettings.landingRecoverySeconds);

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

        private void ResetFlailParts()
        {
            for (int i = 0; i < flailParts.Length; i++)
            {
                if (flailParts[i] != null)
                {
                    flailParts[i].localRotation = flailPartStartRotations[i];
                }
            }
        }
    }
}
