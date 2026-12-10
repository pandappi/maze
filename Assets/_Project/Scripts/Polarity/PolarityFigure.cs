using UnityEngine;

namespace MazeParty.Polarity
{
    internal sealed class PolarityFigure
    {
        public readonly CrewMember Member;
        public readonly Transform Model;
        public readonly Transform Muzzle;

        private readonly Transform leftEar;
        private readonly Transform rightEar;
        private readonly Transform scarf;
        private readonly GameObject smileFace;
        private readonly GameObject leapFace;
        private readonly GameObject dizzyFace;
        private GameObject currentFace;
        private float earPitch;
        private float earVelocity;
        private readonly Transform leftLeg;
        private readonly Transform rightLeg;
        private readonly Transform leftArm;
        private readonly Transform rightArm;
        private readonly MeshRenderer badge;
        private readonly GameObject northLetter;
        private readonly GameObject southLetter;
        private Pole displayedPole;
        private float walkCycle;
        private float walking;
        private readonly GameObject shadow;
        private readonly GameObject wave;
        private readonly MeshRenderer waveRenderer;
        private readonly AudioSource sound;
        private readonly PolarityArena arena;
        private readonly Transform root;
        private float pulseTime;
        private float landingTime;
        private float fastestFall;

        public PolarityFigure(Transform root, CrewMember member, PolarityArena arena)
        {
            Member = member;
            this.root = root;
            this.arena = arena;
            sound = root.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0.85f;
            sound.minDistance = 5f;
            sound.maxDistance = 28f;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.dopplerLevel = 0f;
            wave = arena.Ring("Takeoff wave", arena.Root, arena.NeutralMarker);
            waveRenderer = wave.GetComponent<MeshRenderer>();
            wave.SetActive(false);
            shadow = PolarityArena.Piece("Contact shadow", PrimitiveType.Quad, arena.Root, Vector3.zero,
                Vector3.one, arena.ContactShadow);
            shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            // Keep the visual pivot at the capsule centre for airborne tumbles.
            Model = Joint("Crew Figure", root, Vector3.up * 0.85f);
            Transform avatar = Object.Instantiate(PolarityCrew.Prefab(member), Model, false).transform;
            avatar.localPosition = Vector3.down * 0.85f;
            leftLeg = avatar.Find("Left hip");
            rightLeg = avatar.Find("Right hip");
            leftArm = avatar.Find("Left arm");
            rightArm = avatar.Find("Right arm");
            leftEar = avatar.Find("Head/Left ear");
            rightEar = avatar.Find("Head/Right ear");
            scarf = avatar.Find(member switch
            {
                CrewMember.Bear => "Pack strap", CrewMember.Tiger => "Jacket sash", _ => "Scarf ends"
            });
            Transform head = avatar.Find("Head");
            smileFace = head.Find("Smile").gameObject;
            leapFace = head.Find("Leap").gameObject;
            dizzyFace = head.Find("Dizzy").gameObject;
            currentFace = smileFace;
            Muzzle = Joint("Shot Origin", root, new Vector3(0.42f, 1.19f, 0.69f));

            Transform pack = avatar.Find("Tunic");
            northLetter = pack.Find("Badge N").gameObject;
            southLetter = pack.Find("Badge S").gameObject;
            Vector3 badgeCenter = northLetter.transform.localPosition + Vector3.forward * 0.018f;
            badge = PolarityArena.Piece("Local Pole Badge", PrimitiveType.Sphere, pack,
                badgeCenter, new Vector3(0.208f, 0.198f, 0.016f), arena.NeutralMarker)
                .GetComponent<MeshRenderer>();
            badge.gameObject.SetActive(false);
        }

        public void ShowPole(Pole pole, Material material)
        {
            if (displayedPole == pole)
            {
                return;
            }

            displayedPole = pole;
            bool visible = pole != Pole.Neutral;
            badge.gameObject.SetActive(visible);
            northLetter.SetActive(pole == Pole.North);
            southLetter.SetActive(pole == Pole.South);
            if (visible)
            {
                badge.sharedMaterial = material;
            }
        }

        public void TakeOff(Vector3 point, Pole pole)
        {
            wave.transform.position = point + Vector3.up * 0.035f;
            wave.transform.localScale = Vector3.one * 0.45f;
            waveRenderer.sharedMaterial = arena.Marker(pole);
            wave.SetActive(true);
            pulseTime = 0.30f;
            landingTime = 0f;
            sound.PlayOneShot(arena.RepulseSound, 0.7f);
        }

        public void UpdateContact(float verticalSpeed, bool grounded, float dt)
        {
            if (Physics.Raycast(root.position + Vector3.up * 0.16f, Vector3.down, out RaycastHit hit, 25f,
                PolarityArena.EnvironmentMask, QueryTriggerInteraction.Ignore))
            {
                shadow.SetActive(true);
                shadow.transform.position = hit.point + Vector3.up * 0.020f;
                float width = Mathf.Lerp(1.12f, 0.48f, Mathf.Clamp01(hit.distance / 6f));
                shadow.transform.localScale = new Vector3(width, width * 0.86f, 1f);
            }
            else
            {
                shadow.SetActive(false);
            }

            if (!grounded)
            {
                fastestFall = Mathf.Min(fastestFall, verticalSpeed);
            }
            else
            {
                if (fastestFall < -2.5f)
                {
                    landingTime = 0.18f;
                    sound.PlayOneShot(arena.LandSound, Mathf.Clamp(-fastestFall / 12f, 0.35f, 0.9f));
                }
                fastestFall = 0f;
            }

            pulseTime = Mathf.Max(0f, pulseTime - dt);
            landingTime = Mathf.Max(0f, landingTime - dt);
            if (wave.activeSelf)
            {
                float t = 1f - pulseTime / 0.30f;
                wave.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.85f, 1f - (1f - t) * (1f - t));
                wave.SetActive(pulseTime > 0f);
            }
        }

        public void Animate(float speed, bool grounded, bool tumbling, float dt)
        {
            GameObject face = tumbling ? dizzyFace : grounded ? smileFace : leapFace;
            if (currentFace != face)
            {
                currentFace.SetActive(false);
                face.SetActive(true);
                currentFace = face;
            }

            walking = Mathf.MoveTowards(walking, grounded ? Mathf.Clamp01(speed / 4f) : 0f, dt * 9f);
            walkCycle = Mathf.Repeat(walkCycle + (grounded && speed < 0.1f ? 0f : dt * (6f + speed)), Mathf.PI * 2f);
            float stride = Mathf.Sin(walkCycle);
            float flail = tumbling ? Mathf.Sin(walkCycle * 2f) * 36f : 0f;
            float airborne = grounded ? 0f : 1f;

            float extend = pulseTime / 0.30f;
            float crouch = Mathf.Sin(Mathf.PI * landingTime / 0.18f);
            float height = 1f + 0.13f * extend - 0.16f * crouch;
            Model.localScale = new Vector3(1f / Mathf.Sqrt(height), height, 1f / Mathf.Sqrt(height));
            Model.localPosition = Vector3.up * (0.85f * height);
            leftLeg.localRotation = Quaternion.Euler(36f * stride * walking - 24f * airborne + flail + 22f * extend - 20f * crouch, 0f, -6f);
            rightLeg.localRotation = Quaternion.Euler(-36f * stride * walking + 18f * airborne - flail - 16f * extend - 20f * crouch, 0f, 6f);
            leftArm.localRotation = Quaternion.Euler(-27f * stride * walking - 38f * airborne + flail, 0f, -24f * airborne);
            rightArm.localRotation = Quaternion.Euler(flail, 0f, tumbling ? 26f : 0f);

            // Ears trail backwards on launch, then spring forward as the paws take the landing.
            float bounce = (Mathf.Cos(walkCycle * 2f) * 5f - 6f) * walking;
            float targetPitch = bounce - 17f * airborne - 29f * extend + 30f * crouch;
            if (dt > 0f)
            {
                earPitch = Mathf.SmoothDamp(earPitch, targetPitch, ref earVelocity, 0.075f, 650f, dt);
            }
            leftEar.localRotation = Quaternion.Euler(earPitch + stride * 3f * walking, 0f, 4f * crouch);
            rightEar.localRotation = Quaternion.Euler(earPitch - stride * 3f * walking, 0f, -6f * crouch);
            scarf.localRotation = Quaternion.Euler(8f * walking + 18f * airborne + 10f * extend, 0f, stride * walking * 7f);
        }

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            Transform result = new GameObject(name).transform;
            result.SetParent(parent, false);
            result.localPosition = position;
            return result;
        }
    }
}
