using UnityEngine;

namespace MazeParty.Polarity
{
    internal enum Pole { Neutral, North, South }

    internal sealed class PolarityPlayer
    {
        private readonly PolaritySettings settings;
        private int floorTicks;
        private float ledgeTime;
        private float slideUntil;
        private Vector3 slideDirection;
        private float slowedUntil;
        private float attractionCoastUntil;
        private float protectedUntil;
        private float recoveryUntil;
        private Vector3 safePosition;

        public readonly Rigidbody Body;
        public readonly PolarityFigure Figure;
        public Transform Model => Figure.Model;
        public Transform Muzzle => Figure.Muzzle;

        public byte LaunchCount { get; private set; }
        public Vector3 LaunchPoint { get; private set; }
        public Pole LaunchPole { get; private set; }
        public Pole Pole { get; set; }
        public bool Grounded { get; private set; }
        public bool Tumbled { get; private set; }
        public bool AirShotUsed { get; private set; }
        public int Ammo { get; private set; }
        public Vector3 Center => Body.worldCenterOfMass;
        public Vector3 Feet => Body.position;

        private bool lastKey;
        private float nextFire;
        private float rechargeAt;

        public PolarityPlayer(Rigidbody body, PolarityFigure figure, Pole pole, PolaritySettings settings)
        {
            Body = body;
            Figure = figure;
            Pole = pole;
            this.settings = settings;
            safePosition = body.position;
            Ammo = settings.ammoCapacity;
        }

        public void SetLastKey()
        {
            lastKey = true;
            Ammo = 1;
        }

        public bool CanFire(float now)
        {
            return now >= nextFire && Ammo > 0 && !Tumbled && now >= recoveryUntil
                && (Grounded || !AirShotUsed);
        }

        public void SpendShot(float now)
        {
            if (Ammo == settings.ammoCapacity)
            {
                rechargeAt = now + settings.ammoRecharge;
            }

            Ammo--;
            nextFire = now + settings.fireInterval;
            AirShotUsed |= !Grounded;
        }

        public void Simulate(Vector3 move, float yaw, bool sprint, bool jump, float now, float dt, int groundMask, int wallMask, float arenaHalfSize)
        {
            Vector3 velocity = Body.linearVelocity;
            // Wait for settled floor contact. A descending capsule can still be hit before touchdown.
            bool floorContact = Mathf.Abs(velocity.y) <= 0.5f && OnSurface(groundMask);
            floorTicks = floorContact ? Mathf.Min(2, floorTicks + 1) : 0;
            bool onFloor = floorTicks == 2;
            if (onFloor && !Grounded && Tumbled)
            {
                Tumbled = false;
                recoveryUntil = now + settings.landingRecovery;
            }

            Grounded = onFloor;
            if (Grounded)
            {
                slideUntil = 0f;
                ledgeTime = 0f;
                safePosition = Feet;
                if (now >= recoveryUntil)
                {
                    AirShotUsed = false;
                }
            }

            if (!lastKey && Ammo < settings.ammoCapacity && now >= rechargeAt)
            {
                Ammo++;
                rechargeAt = now + settings.ammoRecharge;
            }

            if (Feet.y < -3f || Mathf.Abs(Feet.x) > arenaHalfSize + 0.5f || Mathf.Abs(Feet.z) > arenaHalfSize + 0.5f)
            {
                ReturnToFloor();
                return;
            }

            bool hasControl = !Tumbled && now >= recoveryUntil;
            if (hasControl)
            {
                Body.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
                float speed = sprint ? settings.sprintSpeed : settings.walkSpeed;
                speed *= now < slowedUntil ? 1f - settings.slowdown : 1f;
                Vector3 lateral = Vector3.ProjectOnPlane(velocity, Vector3.up);
                if (Grounded && now < attractionCoastUntil)
                {
                    // Give the pull time to carry the player before ground movement takes over.
                    lateral += move * settings.airAcceleration * dt;
                }
                else if (Grounded && (lateral.magnitude <= speed + 0.5f || now < slowedUntil || move.sqrMagnitude < 0.01f))
                {
                    lateral = Vector3.MoveTowards(lateral, move * speed, settings.groundAcceleration * dt);
                }
                else
                {
                    Vector3 influence = move * settings.airAcceleration * dt;
                    if (Vector3.Dot(lateral, influence) <= 0f || lateral.magnitude < speed)
                    {
                        lateral += influence;
                    }
                }

                velocity = lateral + Vector3.up * velocity.y;
                if (Grounded && jump)
                {
                    velocity.y = Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * settings.jumpHeight);
                    Grounded = false;
                    floorTicks = 0;
                }
            }

            if (!Grounded && velocity.y <= 0.2f)
            {
                // The rim can support the side of the capsule even after its centre clears the wall.
                if (Physics.SphereCast(Feet + Vector3.up * 0.40f, 0.27f, Vector3.down,
                    out RaycastHit ledge, 0.36f, wallMask, QueryTriggerInteraction.Ignore) && ledge.normal.y > 0.15f)
                {
                    if (now >= slideUntil)
                    {
                        slideDirection = DownFromLedge(ledge.collider.bounds, Feet, arenaHalfSize);
                    }
                    slideUntil = now + 0.18f;
                    ledgeTime += dt;
                    if (ledgeTime >= 1.25f)
                    {
                        // A junction can block both the capsule and its slide. Use its last safe floor.
                        ReturnToFloor();
                        return;
                    }
                }
                if (now < slideUntil)
                {
                    velocity += slideDirection * Mathf.Max(0f, 3.6f - Vector3.Dot(velocity, slideDirection));
                }
                else
                {
                    ledgeTime = 0f;
                }
            }

            Body.linearVelocity = LimitVelocity(velocity);
            if (Tumbled)
            {
                Model.Rotate(430f * dt, 0f, 105f * dt, Space.Self);
            }
            else
            {
                Model.localRotation = Quaternion.RotateTowards(Model.localRotation, Quaternion.identity, 720f * dt);
            }
        }

        public bool CanInteract(float now) => Grounded && !Tumbled && now >= recoveryUntil;

        public bool AcceptsField(float now) => now >= protectedUntil;

        public void LaunchAlongGroundVelocity()
        {
            Vector3 travel = Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up);
            if (travel.sqrMagnitude < 0.01f)
            {
                travel = Vector3.zero;
            }
            Body.linearVelocity = LimitVelocity(travel * settings.selfLaunchSpeedMultiplier
                + Vector3.up * settings.selfLaunchLift);
            Grounded = false;
            floorTicks = 0;
            LaunchPoint = Feet;
            LaunchPole = Pole;
            LaunchCount = unchecked((byte)(LaunchCount + 1));
            Figure.TakeOff(LaunchPoint, LaunchPole);
        }

        public void ApplyField(Vector3 impulse, bool repel, bool external, float now)
        {
            bool airHit = repel && !Grounded;
            if (airHit)
            {
                Tumbled = true;
                floorTicks = 0;
            }
            if (external || airHit)
            {
                protectedUntil = now + settings.hitProtection;
            }

            if (!repel)
            {
                slowedUntil = now + settings.slowdownDuration;
                attractionCoastUntil = now + settings.attractionCoast;
            }

            Vector3 velocity = Body.linearVelocity;
            if (repel && Grounded && impulse.sqrMagnitude > 0f)
            {
                impulse.y = Mathf.Max(impulse.y, settings.groundRepulsionLift);
                Vector3 outward = Vector3.ProjectOnPlane(impulse, Vector3.up).normalized;
                float inwardSpeed = Mathf.Min(Vector3.Dot(velocity, outward), 0f);
                velocity -= outward * inwardSpeed;
            }
            Body.linearVelocity = LimitVelocity(velocity + impulse);
            if (repel && impulse.y > 0.2f)
            {
                Grounded = false;
                floorTicks = 0;
            }
        }

        private static Vector3 DownFromLedge(Bounds wall, Vector3 feet, float halfSize)
        {
            const float edgeBand = 0.8f;
            Vector3 inward = Vector3.zero;
            if (Mathf.Abs(feet.x) >= halfSize - edgeBand) inward.x = -Mathf.Sign(feet.x);
            if (Mathf.Abs(feet.z) >= halfSize - edgeBand) inward.z = -Mathf.Sign(feet.z);

            Vector3 offset = feet - wall.center;
            float clearanceX = wall.extents.x - Mathf.Abs(offset.x);
            float clearanceZ = wall.extents.z - Mathf.Abs(offset.z);
            if (clearanceX < clearanceZ)
            {
                if (inward.x == 0f) inward.x = Mathf.Sign(offset.x);
            }
            else if (inward.z == 0f)
            {
                inward.z = Mathf.Sign(offset.z);
            }
            return inward.normalized;
        }

        private void ReturnToFloor()
        {
            Body.position = safePosition;
            Body.linearVelocity = Vector3.zero;
            floorTicks = 0;
            slideUntil = ledgeTime = 0f;
        }

        private bool OnSurface(int mask) =>
            Physics.SphereCast(Feet + Vector3.up * 0.36f, 0.26f, Vector3.down, out _, 0.125f, mask,
                QueryTriggerInteraction.Ignore);

        private Vector3 LimitVelocity(Vector3 velocity)
        {
            Vector3 lateral = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity, Vector3.up), settings.horizontalSpeedLimit);
            return lateral + Vector3.up * Mathf.Min(velocity.y, settings.upwardSpeedLimit);
        }
    }
}
