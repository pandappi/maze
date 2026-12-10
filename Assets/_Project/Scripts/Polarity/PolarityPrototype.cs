using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MazeParty.Polarity
{
    public sealed partial class PolarityPrototype : MonoBehaviour
    {
        [SerializeField] private PolaritySettings settings;

        private PolarityArena arena;
        private PolarityRound round;
        private PolarityPlayer[] players;
        private PolarityPlayer local;
        private PolarityPlayer opponent;
        private PolarityCamera cameraRig;
        private readonly List<PolarityShot> shots = new();
        private readonly List<PolarityField> fields = new();
        private readonly RaycastHit[] castHits = new RaycastHit[48];
        private readonly GameObject[] previewDots = new GameObject[23];
        private GameObject previewField;
        private GameObject previewStep;
        private GameObject localLanding;
        private GameObject opponentLanding;
        private Vector2 move;
        private bool sprint;
        private bool jump;
        private bool interact;
        private Pole requestedShot;
        private bool requestedTrainingShot;

        private bool paused;
        private bool randomMaze;
        private bool dualController;
        private int seed;
        private float opponentYaw;
        private bool opponentJump;
        private bool opponentInteract;
        private Pole opponentShot;
        private float nextTrainingShot;
        private float now;
        private Vector3 indicatedKey;
        private float nextKeyUpdate;
        private PolarityKey shownKey;
        private GUIStyle reticle;
        private bool showDiagnostics;
        private bool stepReady;
        private bool[] exitsSeen;
        private bool ownsSettings;

        private void Start()
        {
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PolaritySettings>();
                ownsSettings = true;
            }

            int saved = PlayerPrefs.GetInt(CrewPreference, 0);
            selectedMember = PolarityCrew.IsValid(saved) ? (CrewMember)saved : CrewMember.Rabbit;
            OpenLobby();
        }

        private void StartRound(bool playFullRound)
        {
            CrewMember second = lan?.Hosting == true ? lan.RemoteMember : (CrewMember)(((int)selectedMember + 1) % 3);
            BuildRound(playFullRound, UnityEngine.Random.Range(1, int.MaxValue), true, selectedMember, second);
        }

        private void ClearRound()
        {
            if (arena == null) return;
            ClearShotsAndFields();
            round.RemoveKey();
            arena.Root.gameObject.SetActive(false);
            Destroy(arena.Root.gameObject);
            arena.Dispose();
            arena = null;
            round = null;
            cameraRig = null;
        }

        private void BuildRound(bool playFullRound, int roundSeed, bool capture, CrewMember first, CrewMember second)
        {
            CloseLobby();
            ClearRound();
            randomMaze = playFullRound;
            seed = roundSeed;
            nextKeyUpdate = 0f;
            shownKey = null;
            now = 0f;
            stepReady = false;
            nextTrainingShot = 1.8f;
            move = Vector2.zero;
            jump = interact = false;
            requestedShot = Pole.Neutral;
            requestedTrainingShot = false;
            arena = new PolarityArena(transform, seed, randomMaze, settings.fieldOpacity);
            Pole initial = UnityEngine.Random.value < 0.5f ? Pole.North : Pole.South;
            local = arena.CreatePlayer(0, "Player 1", initial, settings, first);
            opponent = arena.CreatePlayer(1, "Player 2", PolarityRound.Opposite(initial), settings, second);
            players = new[] { local, opponent };
            round = new PolarityRound(arena, settings, players, seed, !randomMaze, now);
            round.LastKeyStarted += ClearShotsAndFields;
            cameraRig = new PolarityCamera(GetComponentInChildren<Camera>());
            cameraRig.Follow(local.Feet, PolarityArena.EnvironmentMask, 0f);
            indicatedKey = round.Target;
            opponentYaw = 180f;
            opponentJump = opponentInteract = false;
            opponentShot = Pole.Neutral;
            exitsSeen = new bool[arena.Exits.Length];

            for (int i = 0; i < previewDots.Length; i++)
            {
                previewDots[i] = PolarityArena.Piece("Aim Dot", PrimitiveType.Sphere, arena.Root, Vector3.zero,
                    Vector3.one * 0.075f, arena.NeutralMarker);
                previewDots[i].SetActive(false);
            }
            previewField = PolarityArena.Piece("Predicted Field", PrimitiveType.Sphere, arena.Root, Vector3.zero,
                Vector3.one * (settings.fieldRadius * 2f), arena.Preview);
            previewField.SetActive(false);
            previewStep = CreateStepMarker(previewField.transform);
            localLanding = CreateLandingMarker();
            opponentLanding = CreateLandingMarker();
            SetInputCaptured(capture);
            Physics.SyncTransforms();
        }

        private GameObject CreateLandingMarker() => PolarityArena.Piece("Landing Marker", PrimitiveType.Cylinder,
            arena.Root, Vector3.zero, new Vector3(0.75f, 0.008f, 0.75f), arena.NeutralMarker);

        private void Update()
        {
            UpdateLan();
            if (lobby != null) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard?.f3Key.wasPressedThisFrame == true)
            {
                showDiagnostics = !showDiagnostics;
            }
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                if (round.Phase != RoundPhase.Result)
                {
                    SetInputCaptured(paused);
                }
                return;
            }

            if (round.Phase == RoundPhase.Result)
            {
                return;
            }
            if (paused)
            {
                return;
            }

            if (keyboard != null)
            {
                move = Vector2.ClampMagnitude(new Vector2(
                    Pressed(keyboard.dKey.isPressed) - Pressed(keyboard.aKey.isPressed),
                    Pressed(keyboard.wKey.isPressed) - Pressed(keyboard.sKey.isPressed)), 1f);
                sprint = keyboard.leftShiftKey.isPressed;
                jump |= keyboard.spaceKey.wasPressedThisFrame;
                interact |= keyboard.eKey.wasPressedThisFrame;
                requestedTrainingShot |= !randomMaze && keyboard.fKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                cameraRig.Look(mouse.delta.ReadValue(), settings.cameraSensitivity);
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    requestedShot = Pole.North;
                }
                else if (mouse.rightButton.wasPressedThisFrame)
                {
                    requestedShot = Pole.South;
                }
            }
            Gamepad pad = dualController ? Gamepad.current : null;
            if (pad != null)
            {
                opponentJump |= pad.buttonSouth.wasPressedThisFrame;
                opponentInteract |= pad.buttonWest.wasPressedThisFrame;
                if (pad.leftShoulder.wasPressedThisFrame)
                {
                    opponentShot = Pole.North;
                }
                else if (pad.rightShoulder.wasPressedThisFrame)
                {
                    opponentShot = Pole.South;
                }
            }
        }

        private void FixedUpdate()
        {
            if (lobby != null) return;
            if (lan?.Joining == true)
            {
                SendClientInput();
                return;
            }
            if (round == null || (paused && lan?.Hosting != true) || (lan?.Hosting == true && !lan.Ready))
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            now += dt;
            round.Advance(now);
            if (round.Phase == RoundPhase.Result)
            {
                ClearShotsAndFields();
                if (!paused)
                {
                    SetInputCaptured(false);
                }
                SendSnapshot();
                return;
            }

            Quaternion yaw = Quaternion.Euler(0f, cameraRig.Yaw, 0f);
            local.Simulate(yaw * new Vector3(move.x, 0f, move.y), cameraRig.Yaw, sprint, jump,
                now, dt, PolarityArena.FloorMask, PolarityArena.WallSupportMask, arena.HalfSize);
            jump = false;
            SimulateOpponent(dt);
            if (requestedTrainingShot)
            {
                Vector3 origin = ShotOrigin(local);
                Vector3 feetImpact = local.Feet + Vector3.ProjectOnPlane(local.Body.transform.forward, Vector3.up) * 0.25f;
                if (local.Grounded && local.CanFire(now))
                {
                    Fire(local, local.Pole, (feetImpact - origin).normalized);
                }
                requestedTrainingShot = false;
            }
            else if (requestedShot != Pole.Neutral)
            {
                Vector3 direction = AimDirection(local, cameraRig.Yaw, cameraRig.Pitch, ShotOrigin(local));
                Fire(local, requestedShot, direction);
            }
            requestedShot = Pole.Neutral;

            SimulateShots(dt);
            SimulateFields();
            if (interact)
            {
                round.Interact(local, now);
                interact = false;
            }
            ShowKeyDirection();
            SendSnapshot();
            DiscoverExits();
        }

        private void DiscoverExits()
        {
            for (int i = 0; i < exitsSeen.Length; i++)
            {
                Vector3 exit = arena.Exits[i] + Vector3.up * 1.1f;
                if (!exitsSeen[i] && (exit - local.Center).sqrMagnitude <= 64f
                    && !Physics.Linecast(local.Center, exit, PolarityArena.WallMask))
                {
                    exitsSeen[i] = true;
                }
            }
        }

        private void LateUpdate()
        {
            if (lobby != null)
            {
                UpdateLobbyPreview();
                return;
            }
            if (cameraRig == null)
            {
                return;
            }

            if (lan?.Joining == true)
            {
                RenderClientPlayers();
            }
            cameraRig.Follow(local.Body.transform.position, PolarityArena.EnvironmentMask, Time.deltaTime);
            local.Figure.ShowPole(local.Pole, arena.Marker(local.Pole));
            UpdateAimPreview();
            bool remote = lan?.Joining == true && hasSnapshot;
            PresentPlayer(local, remote ? clientVelocities[1] : local.Body.linearVelocity,
                remote ? clientGrounded : local.Grounded, remote ? clientTumbling : local.Tumbled, localLanding);
            PresentPlayer(opponent, remote ? clientVelocities[0] : opponent.Body.linearVelocity,
                remote ? clientOtherGrounded : opponent.Grounded, remote ? clientOtherTumbling : opponent.Tumbled, opponentLanding);
            if (remote)
            {
                DiscoverExits();
            }
            foreach (TextMesh label in arena.Labels)
            {
                label.transform.rotation = cameraRig.View.transform.rotation;
            }
        }

        private void PresentPlayer(PolarityPlayer player, Vector3 velocity, bool grounded, bool tumbling, GameObject landing)
        {
            UpdateLandingMarker(player.Feet, velocity, grounded, landing);
            player.Figure.UpdateContact(velocity.y, grounded, Time.deltaTime);
            player.Figure.Animate(HorizontalSpeed(velocity), grounded, tumbling, Time.deltaTime);
        }

        private void SimulateOpponent(float dt)
        {
            if (lan?.Hosting == true)
            {
                LanInput remote = lan.TakeInput();
                Quaternion yaw = Quaternion.Euler(0f, remote.Yaw, 0f);
                opponent.Simulate(yaw * new Vector3(remote.Move.x, 0f, remote.Move.y), remote.Yaw, remote.Sprint,
                    remote.Jump, now, dt, PolarityArena.FloorMask, PolarityArena.WallSupportMask, arena.HalfSize);
                if (remote.Interact)
                {
                    round.Interact(opponent, now);
                }
                if (remote.Shot != Pole.Neutral)
                {
                    Fire(opponent, remote.Shot, AimDirection(opponent, remote.Yaw, remote.Pitch, ShotOrigin(opponent)));
                }
                return;
            }

            Gamepad pad = dualController ? Gamepad.current : null;
            Vector3 direction;
            bool otherJump = false;
            bool otherSprint = false;
            bool otherInteract = false;
            Pole shot = Pole.Neutral;
            Vector3 aimPoint = local.Center;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                direction = new Vector3(stick.x, 0f, stick.y);
                Vector2 aim = pad.rightStick.ReadValue();
                if (aim.sqrMagnitude > 0.12f)
                {
                    opponentYaw = Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg;
                }
                aimPoint = opponent.Muzzle.position + Quaternion.Euler(0f, opponentYaw, 0f) * Vector3.forward * 6f
                    + Vector3.down;
                otherJump = opponentJump;
                otherSprint = pad.leftStickButton.isPressed;
                otherInteract = opponentInteract;
                shot = opponentShot;
            }
            else
            {
                Vector3 target = round.Key?.Holder == opponent ? arena.Exits[ClosestExit(opponent.Feet)]
                    : round.Key != null && round.Key.Holder == null && round.Key.Pole != opponent.Pole
                        ? round.Key.Position : local.Feet;
                direction = Vector3.ProjectOnPlane(target - opponent.Feet, Vector3.up);
                float goalRange = round.Key?.Holder == opponent || (round.Key != null && round.Key.Holder == null) ? 0.65f : 5f;
                if (direction.sqrMagnitude > goalRange * goalRange && !randomMaze
                    && !Physics.Raycast(opponent.Center, direction.normalized, 0.8f, PolarityArena.WallMask))
                {
                    direction = direction.normalized * 0.72f;
                }
                else
                {
                    direction = Vector3.zero;
                }
                Vector3 look = local.Feet - opponent.Feet;
                opponentYaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                otherInteract = round.Key?.Holder == opponent;
                if (round.Key?.Holder == local && now >= nextTrainingShot
                    && (local.Center - opponent.Center).sqrMagnitude < 100f
                    && !Physics.Linecast(opponent.Center, local.Center, PolarityArena.WallMask))
                {
                    shot = UnityEngine.Random.value < 0.5f ? Pole.North : Pole.South;
                    nextTrainingShot = now + 2.6f;
                }
            }

            opponent.Simulate(direction, opponentYaw, otherSprint, otherJump, now, dt,
                PolarityArena.FloorMask, PolarityArena.WallSupportMask, arena.HalfSize);
            opponentJump = opponentInteract = false;
            opponentShot = Pole.Neutral;
            if (otherInteract)
            {
                round.Interact(opponent, now);
            }
            if (shot != Pole.Neutral)
            {
                Vector3 offset = aimPoint - opponent.Muzzle.position;
                float flight = offset.magnitude / settings.shotSpeed;
                Fire(opponent, shot, (offset + Vector3.up * (0.5f * settings.shotGravity * flight * flight)).normalized);
            }
        }

        private int ClosestExit(Vector3 point)
        {
            int closest = 0;
            for (int i = 1; i < arena.Exits.Length; i++)
            {
                if ((point - arena.Exits[i]).sqrMagnitude < (point - arena.Exits[closest]).sqrMagnitude)
                {
                    closest = i;
                }
            }
            return closest;
        }

        private void Fire(PolarityPlayer owner, Pole pole, Vector3 direction)
        {
            if (!owner.CanFire(now) || round.Phase == RoundPhase.Result)
            {
                return;
            }

            owner.SpendShot(now);
            Vector3 origin = ShotOrigin(owner);
            GameObject visual = PolarityArena.Piece("Polarity Shot", PrimitiveType.Sphere, arena.Root,
                origin, Vector3.one * (settings.shotRadius * 2f), arena.Marker(pole));
            shots.Add(new PolarityShot(owner, pole, visual, origin, direction * settings.shotSpeed, settings.shotLifetime));
        }

        private Vector3 ShotOrigin(PolarityPlayer owner)
        {
            Vector3 muzzle = owner.Muzzle.position;
            Vector3 shoulder = owner.Feet + Vector3.up * 1.06f;
            Vector3 offset = muzzle - shoulder;
            return Physics.SphereCast(shoulder, settings.shotRadius, offset.normalized, out RaycastHit wall,
                offset.magnitude, PolarityArena.EnvironmentMask, QueryTriggerInteraction.Ignore)
                ? shoulder + offset.normalized * Mathf.Max(0f, wall.distance - 0.04f)
                : muzzle;
        }

        private Vector3 AimDirection(PolarityPlayer player, float yaw, float pitch, Vector3 origin)
        {
            Ray ray = PolarityCamera.AimRay(player.Feet, yaw, pitch, PolarityArena.EnvironmentMask);
            int count = Physics.RaycastNonAlloc(ray, castHits, 60f, PolarityArena.ShotMask, QueryTriggerInteraction.Ignore);
            float closest = 60f;
            for (int i = 0; i < count; i++)
            {
                if (castHits[i].rigidbody != player.Body && castHits[i].distance < closest)
                {
                    closest = castHits[i].distance;
                }
            }
            Vector3 target = ray.GetPoint(closest);
            return closest >= 60f || Vector3.Dot(target - origin, ray.direction) < 0.05f
                ? ray.direction : (target - origin).normalized;
        }

        private void SimulateShots(float dt)
        {
            for (int i = 0; i < shots.Count;)
            {
                PolarityShot shot = shots[i];
                bool hitAnything = PolarityShot.Advance(ref shot.Position, ref shot.Velocity,
                    Mathf.Min(dt, shot.Remaining), settings, shot.Owner.Body, castHits, out RaycastHit hit);
                shot.Remaining -= dt;
                if (hitAnything)
                {
                    SpawnField(shot, hit);
                }
                if (hitAnything || shot.Remaining <= 0f || Mathf.Abs(shot.Position.x) > arena.HalfSize + 1f
                    || Mathf.Abs(shot.Position.z) > arena.HalfSize + 1f)
                {
                    Destroy(shot.Visual);
                    shots.RemoveAt(i);
                }
                else
                {
                    shot.Visual.transform.position = shot.Position;
                    i++;
                }
            }
        }

        private void SpawnField(PolarityShot shot, RaycastHit hit)
        {
            fields.RemoveAll(field =>
            {
                if (field.Expires > now)
                {
                    return false;
                }
                Destroy(field.Visual);
                return true;
            });
            Vector3 center = hit.point + hit.normal * 0.06f;
            float diameter = settings.fieldRadius * 2f;
            while (true)
            {
                int nearest = -1;
                float best = diameter * diameter;
                for (int i = 0; i < fields.Count; i++)
                {
                    PolarityField other = fields[i];
                    float distance = (other.Point - center).sqrMagnitude;
                    if (distance < best && !Physics.Linecast(center, other.Point, PolarityArena.WallMask))
                    {
                        best = distance;
                        nearest = i;
                    }
                }
                if (nearest < 0)
                {
                    break;
                }
                bool cancels = fields[nearest].Pole != shot.Pole;
                Destroy(fields[nearest].Visual);
                fields.RemoveAt(nearest);
                if (cancels)
                {
                    return;
                }
            }

            int oldest = -1;
            int owned = 0;
            for (int i = 0; i < fields.Count; i++)
            {
                if (fields[i].Owner == shot.Owner)
                {
                    if (oldest < 0)
                    {
                        oldest = i;
                    }
                    owned++;
                }
            }
            if (oldest >= 0 && owned >= settings.activeFieldsPerPlayer)
            {
                Destroy(fields[oldest].Visual);
                fields.RemoveAt(oldest);
            }
            Material tint = shot.Pole == Pole.North ? arena.NorthField : arena.SouthField;
            GameObject sphere = PolarityArena.Piece("Polarity Field", PrimitiveType.Sphere, arena.Root,
                center, Vector3.one * diameter, tint);
            PolarityArena.Piece("Field Core", PrimitiveType.Sphere, sphere.transform, Vector3.zero,
                Vector3.one * (0.19f / diameter), arena.Marker(shot.Pole));
            GameObject glyph = new GameObject("Pole Glyph");
            glyph.transform.SetParent(sphere.transform, false);
            glyph.transform.localPosition = Vector3.up * (0.22f / diameter);
            TextMesh text = glyph.AddComponent<TextMesh>();
            text.text = PoleName(shot.Pole);
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = 0.18f / diameter;
            text.fontSize = 48;
            text.color = shot.Pole == Pole.North ? new Color(1f, 0.42f, 0.46f) : new Color(0.38f, 0.68f, 1f);
            bool onFloor = hit.collider.gameObject.layer == PolarityArena.FloorLayer && hit.normal.y > 0.7f;
            GameObject marker = onFloor && shot.Owner == local ? CreateStepMarker(sphere.transform) : null;
            fields.Add(new PolarityField(shot.Owner, shot.Pole, sphere, center, hit.normal,
                now + settings.fieldLifetime, onFloor, marker));
        }

        private GameObject CreateStepMarker(Transform sphere)
        {
            GameObject ring = arena.Ring("Step Here", sphere, arena.NeutralMarker);
            ring.transform.localScale = Vector3.one * (settings.selfLaunchStepRadius / (2f * settings.fieldRadius));
            return ring;
        }

        private void SimulateFields()
        {
            stepReady = false;
            for (int i = 0; i < fields.Count;)
            {
                PolarityField field = fields[i];
                if (now >= field.Expires)
                {
                    Destroy(field.Visual);
                    fields.RemoveAt(i);
                    continue;
                }

                field.Visual.transform.GetChild(1).rotation = cameraRig.View.transform.rotation;
                foreach (PolarityPlayer player in players)
                {
                    Vector3 offset = player.Center - field.Point;
                    if (offset.sqrMagnitude > settings.fieldRadius * settings.fieldRadius)
                    {
                        field.ProtectedTouches.Remove(player);
                        continue;
                    }

                    if (field.Affected.Contains(player) || field.ProtectedTouches.Contains(player)
                        || Physics.Linecast(field.Point, player.Center, PolarityArena.WallMask))
                    {
                        continue;
                    }
                    if (!player.AcceptsField(now))
                    {
                        field.ProtectedTouches.Add(player);
                        continue;
                    }
                    bool repel = field.Pole == player.Pole;
                    if (repel && field.Owner == player && field.OnFloor && player.Grounded)
                    {
                        Vector3 toFeet = Vector3.ProjectOnPlane(player.Feet - field.Point, Vector3.up);
                        if (toFeet.sqrMagnitude <= settings.selfLaunchStepRadius * settings.selfLaunchStepRadius)
                        {
                            player.LaunchAlongGroundVelocity();
                            field.Affected.Add(player);
                        }
                        continue;
                    }
                    Vector3 force = offset.sqrMagnitude > 0.0001f ? offset.normalized : field.Normal;
                    float strength = Strength(offset);
                    round.TrySteal(field, player, force, strength, now);
                    float playerStrength = Mathf.Lerp(1f, 0.62f, offset.magnitude / settings.fieldRadius);
                    player.ApplyField(force * (repel ? settings.repulsion : -settings.attraction) * playerStrength,
                        repel, field.Owner != player, now);
                    field.Affected.Add(player);
                }

                if (field.StepMarker != null)
                {
                    bool ready = field.Pole == local.Pole && !field.Affected.Contains(local);
                    stepReady |= ready;
                    field.StepMarker.SetActive(ready);
                    field.Visual.GetComponent<MeshRenderer>().sharedMaterial = ready ? arena.Preview
                        : field.Pole == Pole.North ? arena.NorthField : arena.SouthField;
                }
                PolarityKey key = round.Key;
                if (key != null && key.Holder == null && key.Pole != Pole.Neutral && !field.AffectedKeys.Contains(key))
                {
                    Vector3 offset = key.Body.position - field.Point;
                    if (offset.sqrMagnitude <= settings.fieldRadius * settings.fieldRadius
                        && !Physics.Linecast(field.Point, key.Body.position, PolarityArena.WallMask))
                    {
                        Vector3 force = offset.sqrMagnitude > 0.0001f ? offset.normalized : field.Normal;
                        float power = field.Pole == key.Pole ? settings.keyRepulsion : -settings.keyAttraction;
                        key.Body.linearVelocity = Vector3.ClampMagnitude(key.Body.linearVelocity + force * power
                            * Strength(offset) * settings.keyImpulseMultiplier, settings.horizontalSpeedLimit);
                        key.Body.angularVelocity += new Vector3(3f, 5f, 2f);
                        field.AffectedKeys.Add(key);
                    }
                }
                i++;
            }
        }

        private float Strength(Vector3 offset) => Mathf.Lerp(1f, 0.32f, offset.magnitude / settings.fieldRadius);

        private void ClearShotsAndFields()
        {
            foreach (PolarityShot shot in shots)
            {
                Destroy(shot.Visual);
            }
            foreach (PolarityField field in fields)
            {
                Destroy(field.Visual);
            }
            shots.Clear();
            fields.Clear();
        }

        private void UpdateAimPreview()
        {
            bool show = !paused && (lan?.Joining == true ? hasSnapshot && !clientTumbling : !local.Tumbled);
            Vector3 origin = ShotOrigin(local);
            Vector3 position = origin;
            Vector3 velocity = show ? AimDirection(local, cameraRig.Yaw, cameraRig.Pitch, origin) * settings.shotSpeed : Vector3.zero;
            RaycastHit landing = default;
            float elapsed = 0f;
            for (int i = 0; i < previewDots.Length; i++)
            {
                if (show && landing.collider == null && elapsed < settings.shotLifetime)
                {
                    for (int step = 0; step < 3 && elapsed < settings.shotLifetime; step++)
                    {
                        float interval = Mathf.Min(Time.fixedDeltaTime, settings.shotLifetime - elapsed);
                        elapsed += interval;
                        if (PolarityShot.Advance(ref position, ref velocity, interval, settings, local.Body, castHits, out landing))
                        {
                            break;
                        }
                    }
                    previewDots[i].transform.position = position;
                    previewDots[i].SetActive(true);
                }
                else
                {
                    previewDots[i].SetActive(false);
                }
            }

            // Continue the same trajectory beyond the shown dots to find distant hits.
            while (show && landing.collider == null && elapsed < settings.shotLifetime)
            {
                float interval = Mathf.Min(Time.fixedDeltaTime, settings.shotLifetime - elapsed);
                elapsed += interval;
                if (PolarityShot.Advance(ref position, ref velocity, interval, settings, local.Body, castHits, out landing))
                {
                    break;
                }
            }
            previewField.SetActive(landing.collider != null);
            if (landing.collider != null)
            {
                previewField.transform.position = landing.point + landing.normal * 0.06f;
                bool onFloor = landing.collider.gameObject.layer == PolarityArena.FloorLayer && landing.normal.y > 0.7f;
                previewStep.SetActive(onFloor);
                previewField.GetComponent<MeshRenderer>().enabled = randomMaze || !onFloor;
            }
        }

        private void UpdateLandingMarker(Vector3 feet, Vector3 velocity, bool grounded, GameObject marker)
        {
            bool found = false;
            Vector3 position = feet;
            if (!grounded && (feet - local.Feet).sqrMagnitude < 900f)
            {
                for (int i = 0; i < 50; i++)
                {
                    const float interval = 0.045f;
                    Vector3 step = velocity * interval + Physics.gravity * (0.5f * interval * interval);
                    if (Physics.SphereCast(position + Vector3.up * 0.3f, 0.23f, step.normalized, out RaycastHit hit,
                        step.magnitude, PolarityArena.EnvironmentMask, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.gameObject.layer == PolarityArena.FloorLayer)
                        {
                            marker.transform.position = hit.point + Vector3.up * 0.03f;
                            found = true;
                            break;
                        }
                        position += step.normalized * Mathf.Max(0f, hit.distance - 0.015f);
                        velocity = Vector3.ProjectOnPlane(velocity, hit.normal);
                    }
                    else
                    {
                        position += step;
                    }
                    velocity += Physics.gravity * interval;
                }
            }
            marker.SetActive(found);
        }

        private void ShowKeyDirection()
        {
            if (!round.HasTarget)
            {
                return;
            }
            if (round.Key == null || shownKey != round.Key || now >= nextKeyUpdate)
            {
                indicatedKey = round.Target;
                shownKey = round.Key;
                nextKeyUpdate = now + 3f;
            }
        }

        private void SetInputCaptured(bool capture)
        {
            paused = !capture;
            if (!capture)
            {
                move = Vector2.zero;
                jump = interact = false;
                requestedShot = Pole.Neutral;
                requestedTrainingShot = false;
                opponentJump = opponentInteract = false;
                opponentShot = Pole.Neutral;
            }
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
            Time.timeScale = capture || lan?.Running == true ? 1f : 0f;
        }

        private void OnDestroy()
        {
            if (lan != null)
            {
                lan.Stop();
                Destroy(lan.Root);
            }
            CloseLobby();
            if (hudFont != null) Destroy(hudFont);
            round?.RemoveKey();
            arena?.Dispose();
            if (ownsSettings)
            {
                Destroy(settings);
            }
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnGUI()
        {
            if (lobby != null)
            {
                DrawLobby();
                return;
            }
            if (round == null)
            {
                return;
            }

            reticle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 };
            if (lan?.Joining == true)
            {
                DrawClientGui();
                return;
            }
            if (!paused && round.Phase != RoundPhase.Result)
            {
                DrawPlayHud(false);
                return;
            }

            GUILayout.BeginArea(new Rect((Screen.width - 350f) * 0.5f, (Screen.height - 300f) * 0.5f, 350f, 300f), GUI.skin.box);
            if (lan?.Running == true)
            {
                DrawLanMenu();
            }
            else
            {
                GUILayout.Label(round.Phase == RoundPhase.Result
                    ? round.Winner == null ? "No winner" : round.Winner == local ? "You escaped" : "Player 2 escaped"
                    : "Polarity Maze");
                if (round.Phase != RoundPhase.Result && GUILayout.Button("Resume"))
                {
                    SetInputCaptured(true);
                }
                if (GUILayout.Button("New training round"))
                {
                    StartRound(false);
                }
                if (GUILayout.Button("New 10-minute random maze"))
                {
                    StartRound(true);
                }
                if (GUILayout.Button("Main lobby / Characters"))
                {
                    OpenLobby();
                    GUILayout.EndArea();
                    return;
                }
                dualController = GUILayout.Toggle(dualController, "Use gamepad for Player 2 (shared view)");
                DrawLanMenu();
            }
            GUILayout.EndArea();
        }

        private void Indicator(Vector3 point, string label, Color color, float offset)
        {
            Vector3 view = cameraRig.View.transform.InverseTransformPoint(point);
            float angle = Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg;
            float x = Screen.width * 0.5f + Mathf.Clamp(angle / 100f, -1f, 1f) * (Screen.width * 0.48f - 36f);
            Color previous = GUI.color;
            GUI.color = color;
            GUI.Label(new Rect(x - 32f, 28f + offset, 64f, 24f), label, reticle);
            GUI.color = previous;
        }

        private void DrawKnownExits(bool hasKey)
        {
            if (!hasKey)
            {
                return;
            }
            for (int i = 0; i < exitsSeen.Length; i++)
            {
                if (exitsSeen[i])
                {
                    Indicator(arena.Exits[i], "EXIT", Color.cyan, 48f);
                }
            }
        }

        private static int Pressed(bool pressed) => pressed ? 1 : 0;

        private static float HorizontalSpeed(Vector3 velocity) => new Vector2(velocity.x, velocity.z).magnitude;
        private static string PoleName(Pole pole) => pole == Pole.North ? "N" : pole == Pole.South ? "S" : "Neutral";
    }
}
