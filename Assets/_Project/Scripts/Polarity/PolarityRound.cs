using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MazeParty.Polarity
{
    internal enum RoundPhase { Explore, Announcement, KeyActive, LastAnnouncement, LastActive, Result }

    internal sealed class PolarityKey
    {
        public readonly Rigidbody Body;
        public PolarityPlayer Holder;
        public Pole Pole;
        public float PickupAt;
        public float ProtectedUntil;
        public Vector3 SafePosition;
        private readonly Collider collider;
        private readonly MeshRenderer mesh;
        private readonly PolarityArena arena;
        private readonly PhysicsMaterial bounce;

        public PolarityKey(PolarityArena arena, Vector3 point, Pole pole, bool onGround = false)
        {
            this.arena = arena;
            Pole = pole;
            SafePosition = point + Vector3.up * 0.45f;
            GameObject obj = arena.CreateKey(point + Vector3.up * (onGround ? 0.22f : 8f), pole);
            collider = obj.GetComponent<Collider>();
            bounce = new PhysicsMaterial("Key Bounce") { bounciness = 0.31f };
            collider.sharedMaterial = bounce;
            mesh = obj.GetComponent<MeshRenderer>();
            Body = obj.AddComponent<Rigidbody>();
            Body.mass = 1f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.angularVelocity = onGround ? Vector3.zero : new Vector3(3f, 2f, 1f);
        }

        public Vector3 Position => Holder == null ? Body.position : Holder.Center;

        public void Remove()
        {
            Body.gameObject.SetActive(false);
            Object.Destroy(Body.gameObject);
            Object.Destroy(bounce);
        }

        public void PickUp(PolarityPlayer player, float now, PolaritySettings settings)
        {
            Holder = player;
            Pole = PolarityRound.Opposite(player.Pole);
            ProtectedUntil = now + settings.keyPickupProtection;
            collider.enabled = false;
            Body.isKinematic = true;
            mesh.sharedMaterial = arena.Marker(Pole);
            FollowHolder();
        }

        public void FollowHolder()
        {
            Transform holder = Holder.Body.transform;
            Body.transform.SetPositionAndRotation(Holder.Feet + Vector3.up * 1.42f - holder.forward * 0.31f,
                holder.rotation * Quaternion.Euler(0f, 0f, 27f));
        }

        public void Drop(Vector3 impulse, float now, bool lastKey, PolaritySettings settings)
        {
            Vector3 inherited = Holder.Body.linearVelocity * 0.35f;
            Body.position = Holder.Center + Vector3.up * 0.15f;
            Holder = null;
            Body.isKinematic = false;
            Body.linearVelocity = Vector3.ClampMagnitude(inherited + impulse, settings.horizontalSpeedLimit);
            Body.angularVelocity = new Vector3(4f, 6f, 3f);
            collider.enabled = true;
            PickupAt = now + settings.keyDropLock;
            if (lastKey)
            {
                Pole = Pole.Neutral;
                mesh.sharedMaterial = arena.Marker(Pole);
            }
        }

        public void Recover()
        {
            Vector3 pos = Body.position;
            if (pos.y < -2f || Mathf.Abs(pos.x) > arena.HalfSize || Mathf.Abs(pos.z) > arena.HalfSize)
            {
                Body.position = SafePosition;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            else if (Physics.Raycast(pos, Vector3.down, 0.4f, PolarityArena.FloorMask))
            {
                SafePosition = pos + Vector3.up * 0.15f;
            }
        }
    }

    internal sealed class PolarityRound
    {
        private readonly PolarityArena arena;
        private readonly PolaritySettings settings;
        private readonly PolarityPlayer[] players;
        private readonly System.Random random;
        private readonly bool quick;
        private readonly float[] stationReadyAt;
        private Vector3 announcedDrop;
        private Pole announcedPole;
        private float deadline;
        private bool firstKey = true;

        public RoundPhase Phase { get; private set; }
        public PolarityKey Key { get; private set; }
        public PolarityPlayer Winner { get; private set; }
        public float PhaseEnds { get; private set; }
        public bool IsLast => Phase == RoundPhase.LastAnnouncement || Phase == RoundPhase.LastActive;
        public float RoundEnds => deadline;
        public event Action LastKeyStarted;
        public bool HasTarget => Phase != RoundPhase.Explore && Phase != RoundPhase.Result;
        public Vector3 Target => Key == null ? announcedDrop : Key.Position;
        public Pole TargetPole => Key == null ? announcedPole : Key.Pole;

        public PolarityRound(PolarityArena arena, PolaritySettings settings, PolarityPlayer[] players, int seed,
            bool quick, float now)
        {
            this.arena = arena;
            this.settings = settings;
            this.players = players;
            this.quick = quick;
            random = new System.Random(seed);
            stationReadyAt = new float[arena.Stations.Length];
            deadline = now + (quick ? 90f : settings.roundDuration);
            Phase = RoundPhase.Explore;
            PhaseEnds = now + settings.firstExplore;
            if (quick)
            {
                Announce(now, false);
                Key = new PolarityKey(arena, announcedDrop, announcedPole, onGround: true);
                Phase = RoundPhase.KeyActive;
                PhaseEnds = now + settings.keyDuration;
            }
        }

        public void Advance(float now)
        {
            if (Phase == RoundPhase.Result)
            {
                return;
            }

            if (!IsLast && now >= deadline)
            {
                RemoveKey();
                Announce(now, true);
                foreach (PolarityPlayer player in players)
                {
                    player.SetLastKey();
                }
                LastKeyStarted?.Invoke();
                return;
            }

            if (now >= PhaseEnds)
            {
                switch (Phase)
                {
                    case RoundPhase.Explore:
                        Announce(now, false);
                        break;
                    case RoundPhase.Announcement:
                    case RoundPhase.LastAnnouncement:
                        bool last = IsLast;
                        Key = new PolarityKey(arena, announcedDrop, announcedPole);
                        Phase = last ? RoundPhase.LastActive : RoundPhase.KeyActive;
                        PhaseEnds = now + (last ? settings.lastKeyDuration : settings.keyDuration);
                        break;
                    case RoundPhase.KeyActive:
                        RemoveKey();
                        Phase = RoundPhase.Explore;
                        PhaseEnds = now + (quick ? 3f : settings.nextExplore);
                        break;
                    case RoundPhase.LastActive:
                        Finish(null);
                        break;
                }
            }

            if (Key != null)
            {
                if (Key.Holder != null)
                {
                    Key.FollowHolder();
                }
                else
                {
                    Key.Recover();
                    TryPickup(now);
                }
            }
        }

        public void Interact(PolarityPlayer player, float now)
        {
            if (Phase == RoundPhase.Result || !player.CanInteract(now))
            {
                return;
            }

            if (Key?.Holder == player && now < PhaseEnds && (IsLast || now < deadline)
                && NearExit(player))
            {
                Finish(player);
                return;
            }

            int station = NearbyStation(player);
            if (station < 0 || now < stationReadyAt[station])
            {
                return;
            }

            stationReadyAt[station] = now + settings.stationCooldown;
            player.Pole = Opposite(player.Pole);
            if (Key?.Holder == player)
            {
                Key.Drop(player.Body.transform.right * 3.2f + Vector3.up * 1.25f, now, IsLast, settings);
            }
        }

        public string Prompt(PolarityPlayer player, float now)
        {
            if (!player.CanInteract(now))
            {
                return string.Empty;
            }

            if (NearExit(player))
            {
                return Key?.Holder == player ? "E  탈출하기" : "출구 · 열쇠 필요";
            }

            int station = NearbyStation(player);
            return station < 0 ? string.Empty : now < stationReadyAt[station]
                ? $"극 반전까지 {Mathf.CeilToInt(stationReadyAt[station] - now)}초"
                : "E  내 극 반전";
        }

        public void TrySteal(PolarityField field, PolarityPlayer player, Vector3 forceDirection, float strength, float now)
        {
            if (Key?.Holder != player || field.Owner == player || Key.ProtectedUntil > now)
            {
                return;
            }

            bool keyRepel = Key.Pole == field.Pole;
            Vector3 impulse = forceDirection * (keyRepel ? settings.keyRepulsion : -settings.keyAttraction)
                * (strength * settings.keyImpulseMultiplier);
            PolarityKey key = Key;
            key.Drop(impulse, now, IsLast, settings);
            field.AffectedKeys.Add(key);
        }

        public static Pole Opposite(Pole value) => value == Pole.North ? Pole.South : Pole.North;

        private bool NearExit(PolarityPlayer player)
        {
            foreach (Vector3 point in arena.Exits)
            {
                if (CanReach(player, point, settings.exitRadius))
                {
                    return true;
                }
            }
            return false;
        }

        private int NearbyStation(PolarityPlayer player)
        {
            for (int i = 0; i < arena.Stations.Length; i++)
            {
                if (CanReach(player, arena.Stations[i], settings.exitRadius))
                {
                    return i;
                }
            }
            return -1;
        }

        private static bool CanReach(PolarityPlayer player, Vector3 point, float range) =>
            (player.Feet - point).sqrMagnitude <= range * range
            && !Physics.Linecast(player.Center, point + Vector3.up * 0.5f, PolarityArena.WallMask);

        private void TryPickup(float now)
        {
            if (now < Key.PickupAt)
            {
                return;
            }

            foreach (PolarityPlayer player in players)
            {
                Vector3 keyPosition = Key.Body.position;
                Vector3 pickupPoint = player.Feet;
                pickupPoint.y = Mathf.Clamp(keyPosition.y, pickupPoint.y + 0.18f, pickupPoint.y + 1.60f);
                if ((Key.Pole != Pole.Neutral && Key.Pole == player.Pole)
                    || keyPosition.y < 0.02f
                    || (pickupPoint - keyPosition).sqrMagnitude > settings.keyPickupRadius * settings.keyPickupRadius
                    || Physics.Linecast(pickupPoint, keyPosition, PolarityArena.WallMask))
                {
                    continue;
                }

                Key.PickUp(player, now, settings);
                return;
            }
        }

        private void Announce(float now, bool last)
        {
            announcedDrop = quick && !last ? arena.Drops[0] : arena.Drops[random.Next(arena.Drops.Length)];
            announcedPole = last ? Pole.Neutral : Opposite(quick && firstKey
                ? players[0].Pole : players[random.Next(players.Length)].Pole);
            firstKey = false;
            Phase = last ? RoundPhase.LastAnnouncement : RoundPhase.Announcement;
            PhaseEnds = now + (quick ? 1.5f : settings.announcement);
        }

        private void Finish(PolarityPlayer winner)
        {
            Winner = winner;
            Phase = RoundPhase.Result;
            RemoveKey();
        }

        public void RemoveKey()
        {
            if (Key != null)
            {
                Key.Remove();
                Key = null;
            }
        }
    }
}
