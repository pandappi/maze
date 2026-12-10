using System.Collections.Generic;
using UnityEngine;

namespace MazeParty.Polarity
{
    internal sealed class PolarityShot
    {
        public readonly PolarityPlayer Owner;
        public readonly Pole Pole;
        public readonly GameObject Visual;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Remaining;

        public PolarityShot(PolarityPlayer owner, Pole pole, GameObject visual, Vector3 position, Vector3 velocity, float remaining)
        {
            Owner = owner;
            Pole = pole;
            Visual = visual;
            Position = position;
            Velocity = velocity;
            Remaining = remaining;
        }

        public static bool Advance(ref Vector3 position, ref Vector3 velocity, float interval, PolaritySettings settings,
            Rigidbody owner, RaycastHit[] hits, out RaycastHit hit)
        {
            Vector3 gravity = Vector3.down * settings.shotGravity;
            Vector3 step = velocity * interval + gravity * (interval * interval * 0.5f);
            velocity += gravity * interval;
            int count = Physics.SphereCastNonAlloc(position, settings.shotRadius, step.normalized, hits,
                step.magnitude, PolarityArena.ShotMask, QueryTriggerInteraction.Ignore);
            hit = default;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = hits[i];
                if (candidate.rigidbody == owner || candidate.distance >= closest)
                {
                    continue;
                }
                closest = candidate.distance;
                hit = candidate;
            }

            if (hit.collider != null)
            {
                position += step.normalized * hit.distance;
                return true;
            }

            position += step;
            return false;
        }
    }

    internal sealed class PolarityField
    {
        public readonly PolarityPlayer Owner;
        public readonly Pole Pole;
        public readonly GameObject Visual;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        public readonly bool OnFloor;
        public readonly GameObject StepMarker;
        public readonly float Expires;
        public readonly HashSet<PolarityPlayer> Affected = new();
        public readonly HashSet<PolarityPlayer> ProtectedTouches = new();
        public readonly HashSet<PolarityKey> AffectedKeys = new();

        public PolarityField(PolarityPlayer owner, Pole pole, GameObject visual, Vector3 point, Vector3 normal,
            float expires, bool onFloor, GameObject stepMarker)
        {
            Owner = owner;
            Pole = pole;
            Visual = visual;
            Point = point;
            Normal = normal;
            OnFloor = onFloor;
            StepMarker = stepMarker;
            Expires = expires;
        }
    }
}
