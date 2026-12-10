using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MazeParty.Polarity
{
    public sealed partial class PolarityPrototype
    {
        private PolarityLan lan;
        private string address = "127.0.0.1";
        private string connectionMessage = string.Empty;
        private bool hasSnapshot;
        private float nextSnapshot;
        private RoundPhase clientPhase;
        private bool clientHasTarget;
        private bool clientAirShotUsed;
        private bool clientGrounded;
        private bool clientTumbling;
        private bool clientOtherGrounded;
        private bool clientOtherTumbling;
        private bool clientHasKey;
        private int clientAmmo;
        private int clientWinner;
        private float clientRoundLeft;
        private float clientPhaseLeft;
        private string clientPrompt = string.Empty;
        private Pole clientKeyPole;
        private Vector3 clientKeyDirection;
        private readonly byte[] clientLaunchCounts = new byte[2];
        private readonly Vector3[] clientPositions = new Vector3[2];
        private readonly Vector3[] clientVelocities = new Vector3[2];
        private readonly Quaternion[] clientRotations = new Quaternion[2];
        private readonly Quaternion[] clientModelRotations = new Quaternion[2];
        private readonly List<GameObject> clientShots = new();
        private readonly List<GameObject> clientFields = new();
        private GameObject clientKey;

        private void StartLan(bool host)
        {
            if (lan == null)
            {
                lan = new PolarityLan();
                lan.Connected += () =>
                {
                    nextSnapshot = 0f;
                    StartRound(true);
                };
                lan.Disconnected += () =>
                {
                    if (this != null)
                    {
                        // Defer shutdown until Netcode finishes dispatching its callback.
                        connectionMessage = "Other player disconnected.";
                        endLan = true;
                    }
                };
                lan.StateReceived += ReadSnapshot;
            }

            hasSnapshot = false;
            if (!lan.Start(host, host ? "127.0.0.1" : address, selectedMember))
            {
                connectionMessage = "Could not connect. Check the IPv4 address or try another host.";
                return;
            }
            connectionMessage = host ? "Waiting for another player (UDP 7777)" : "Connecting...";
            Time.timeScale = 1f;
            SetInputCaptured(false);
        }

        private bool endLan;

        private void UpdateLan()
        {
            if (endLan)
            {
                endLan = false;
                StopLan();
                return;
            }

            if (lan?.Joining == true && !hasSnapshot && Time.unscaledTime - lan.StartedAt > 14f)
            {
                connectionMessage = "Connection timed out.";
                StopLan();
            }
        }

        private void StopLan()
        {
            lan.Stop();
            hasSnapshot = false;
            clientShots.Clear();
            clientFields.Clear();
            clientKey = null;
            OpenLobby();
        }

        private void SendClientInput()
        {
            if (!hasSnapshot || !lan.Ready || clientPhase == RoundPhase.Result)
            {
                return;
            }

            lan.SendInput(new LanInput
            {
                Move = paused ? Vector2.zero : move,
                Yaw = cameraRig.Yaw,
                Pitch = cameraRig.Pitch,
                Jump = !paused && jump,
                Sprint = !paused && sprint,
                Interact = !paused && interact,
                Shot = paused ? Pole.Neutral : requestedShot
            });
            jump = interact = false;
            requestedShot = Pole.Neutral;
        }

        private void SendSnapshot()
        {
            if (lan?.Hosting != true || !lan.Ready || Time.unscaledTime < nextSnapshot)
            {
                return;
            }

            nextSnapshot = Time.unscaledTime + 0.05f;
            using var writer = new FastBufferWriter(1150, Allocator.Temp);
            writer.WriteValueSafe(seed);
            writer.WriteValueSafe((byte)players[0].Figure.Member);
            writer.WriteValueSafe((byte)players[1].Figure.Member);
            writer.WriteValueSafe((byte)round.Phase);
            writer.WriteValueSafe((byte)(round.Winner == null ? 0 : round.Winner == local ? 1 : 2));
            writer.WriteValueSafe(Mathf.Max(0f, round.PhaseEnds - now));
            writer.WriteValueSafe(Mathf.Max(0f, round.RoundEnds - now));
            writer.WriteValueSafe((byte)opponent.Pole);
            writer.WriteValueSafe((byte)Mathf.Clamp(opponent.Ammo, 0, byte.MaxValue));
            writer.WriteValueSafe(opponent.Grounded);
            writer.WriteValueSafe(opponent.AirShotUsed);
            writer.WriteValueSafe(opponent.Tumbled);
            writer.WriteValueSafe(local.Grounded);
            writer.WriteValueSafe(local.Tumbled);
            writer.WriteValueSafe(round.Key?.Holder == opponent);
            writer.WriteValueSafe(new FixedString64Bytes(round.Prompt(opponent, now)));
            writer.WriteValueSafe(round.HasTarget);
            if (round.HasTarget)
            {
                writer.WriteValueSafe((byte)round.TargetPole);
                writer.WriteValueSafe(round.Key == null ? round.Target : indicatedKey);
            }
            foreach (PolarityPlayer player in players)
            {
                writer.WriteValueSafe(player.Body.position);
                writer.WriteValueSafe(player.Body.rotation);
                writer.WriteValueSafe(player.Model.localRotation);
                writer.WriteValueSafe(player.Body.linearVelocity);
                writer.WriteValueSafe(player.LaunchCount);
                writer.WriteValueSafe(player.LaunchPoint);
                writer.WriteValueSafe((byte)player.LaunchPole);
            }
            writer.WriteValueSafe(round.Key != null);
            if (round.Key != null)
            {
                writer.WriteValueSafe(round.Key.Body.transform.position);
                writer.WriteValueSafe(round.Key.Body.transform.rotation);
                writer.WriteValueSafe((byte)round.Key.Pole);
            }
            int shotCount = Mathf.Min(shots.Count, 40);
            writer.WriteValueSafe((byte)shotCount);
            for (int i = 0; i < shotCount; i++)
            {
                writer.WriteValueSafe(shots[i].Position);
                writer.WriteValueSafe((byte)shots[i].Pole);
            }
            int fieldCount = Mathf.Min(fields.Count, 16);
            writer.WriteValueSafe((byte)fieldCount);
            for (int i = 0; i < fieldCount; i++)
            {
                writer.WriteValueSafe(fields[i].Point);
                writer.WriteValueSafe((byte)fields[i].Pole);
                writer.WriteValueSafe(fields[i].OnFloor && fields[i].Owner == opponent
                    && fields[i].Pole == opponent.Pole && !fields[i].Affected.Contains(opponent));
            }
            lan.SendState(writer);
        }

        private void ReadSnapshot(FastBufferReader reader)
        {
            reader.ReadValueSafe(out int roundSeed);
            reader.ReadValueSafe(out byte first);
            reader.ReadValueSafe(out byte second);
            if (!PolarityCrew.IsValid(first) || !PolarityCrew.IsValid(second)) return;
            bool newRound = !hasSnapshot || seed != roundSeed;
            if (newRound)
            {
                clientShots.Clear();
                clientFields.Clear();
                clientKey = null;
                BuildRound(true, roundSeed, true, (CrewMember)first, (CrewMember)second);
                foreach (PolarityPlayer player in players)
                {
                    player.Body.isKinematic = true;
                }
                (local, opponent) = (opponent, local);
                hasSnapshot = true;
            }

            reader.ReadValueSafe(out byte phase);
            clientPhase = (RoundPhase)phase;
            reader.ReadValueSafe(out byte winner);
            clientWinner = winner;
            reader.ReadValueSafe(out clientPhaseLeft);
            reader.ReadValueSafe(out clientRoundLeft);
            reader.ReadValueSafe(out byte pole);
            local.Pole = (Pole)pole;
            reader.ReadValueSafe(out byte ammo);
            clientAmmo = ammo;
            reader.ReadValueSafe(out clientGrounded);
            reader.ReadValueSafe(out clientAirShotUsed);
            reader.ReadValueSafe(out clientTumbling);
            reader.ReadValueSafe(out clientOtherGrounded);
            reader.ReadValueSafe(out clientOtherTumbling);
            reader.ReadValueSafe(out clientHasKey);
            reader.ReadValueSafe(out FixedString64Bytes prompt);
            clientPrompt = prompt.ToString();
            reader.ReadValueSafe(out clientHasTarget);
            if (clientHasTarget)
            {
                reader.ReadValueSafe(out byte keyPole);
                clientKeyPole = (Pole)keyPole;
                reader.ReadValueSafe(out clientKeyDirection);
            }
            for (int i = 0; i < players.Length; i++)
            {
                reader.ReadValueSafe(out clientPositions[i]);
                reader.ReadValueSafe(out clientRotations[i]);
                reader.ReadValueSafe(out clientModelRotations[i]);
                reader.ReadValueSafe(out clientVelocities[i]);
                reader.ReadValueSafe(out byte launchCount);
                reader.ReadValueSafe(out Vector3 launchPoint);
                reader.ReadValueSafe(out byte launchPole);
                if (!newRound && launchCount != clientLaunchCounts[i])
                {
                    players[i].Figure.TakeOff(launchPoint, (Pole)launchPole);
                }
                clientLaunchCounts[i] = launchCount;
                if (newRound)
                {
                    players[i].Body.position = clientPositions[i];
                    players[i].Body.rotation = clientRotations[i];
                    players[i].Model.localRotation = clientModelRotations[i];
                }
            }
            reader.ReadValueSafe(out bool activeKey);
            if (activeKey)
            {
                reader.ReadValueSafe(out Vector3 position);
                reader.ReadValueSafe(out Quaternion rotation);
                reader.ReadValueSafe(out byte keyColor);
                clientKey ??= arena.CreateKey(position, (Pole)keyColor);
                clientKey.SetActive(true);
                clientKey.transform.SetPositionAndRotation(position, rotation);
                clientKey.GetComponent<MeshRenderer>().sharedMaterial = arena.Marker((Pole)keyColor);
            }
            else if (clientKey != null)
            {
                clientKey.SetActive(false);
            }

            ReadVisuals(reader, clientShots, false);
            ReadVisuals(reader, clientFields, true);

            if (clientPhase == RoundPhase.Result && !paused)
            {
                SetInputCaptured(false);
            }
        }

        private void ReadVisuals(FastBufferReader reader, List<GameObject> visuals, bool field)
        {
            reader.ReadValueSafe(out byte count);
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out Vector3 position);
                reader.ReadValueSafe(out byte pole);
                float radius = field ? settings.fieldRadius : settings.shotRadius;
                Material material = field ? ((Pole)pole == Pole.North ? arena.NorthField : arena.SouthField)
                    : arena.Marker((Pole)pole);
                if (i == visuals.Count)
                {
                    visuals.Add(PolarityArena.Piece(field ? "Remote Field" : "Remote Shot", PrimitiveType.Sphere,
                        arena.Root, position, Vector3.one * (radius * 2f), material));
                }
                GameObject item = visuals[i];
                item.SetActive(true);
                item.transform.position = position;
                item.GetComponent<MeshRenderer>().sharedMaterial = material;
                if (field)
                {
                    reader.ReadValueSafe(out bool showStepMarker);
                    if (showStepMarker)
                    {
                        item.GetComponent<MeshRenderer>().sharedMaterial = arena.Preview;
                    }
                    if (item.transform.childCount > 0)
                    {
                        item.transform.GetChild(0).gameObject.SetActive(showStepMarker);
                    }
                    else if (showStepMarker)
                    {
                        CreateStepMarker(item.transform);
                    }
                }
            }
            for (int i = count; i < visuals.Count; i++)
            {
                visuals[i].SetActive(false);
            }
        }

        private void RenderClientPlayers()
        {
            if (!hasSnapshot)
            {
                return;
            }

            float alpha = 1f - Mathf.Exp(-22f * Time.deltaTime);
            for (int i = 0; i < players.Length; i++)
            {
                Rigidbody body = players[i].Body;
                body.position = Vector3.Lerp(body.position, clientPositions[i], alpha);
                body.rotation = Quaternion.Slerp(body.rotation, clientRotations[i], alpha);
                players[i].Model.localRotation = Quaternion.Slerp(players[i].Model.localRotation, clientModelRotations[i], alpha);
            }
        }

        private void DrawLanMenu()
        {
            showDiagnostics = GUILayout.Toggle(showDiagnostics, "Show diagnostics (F3)");
            if (lan?.Running == true)
            {
                GUILayout.Label(lan.Hosting && lan.Ready ? "LAN round" : connectionMessage);
                if (lan.Hosting && lan.Ready && round.Phase == RoundPhase.Result
                    && GUILayout.Button("Next LAN round"))
                {
                    nextSnapshot = 0f;
                    StartRound(true);
                }
                if (lan.Ready && hasSnapshot && clientPhase != RoundPhase.Result && lan.Joining
                    && GUILayout.Button("Resume"))
                {
                    SetInputCaptured(true);
                }
                if (lan.Hosting && lan.Ready && round.Phase != RoundPhase.Result && GUILayout.Button("Resume"))
                {
                    SetInputCaptured(true);
                }
                if (GUILayout.Button("Leave LAN"))
                {
                    StopLan();
                }
                return;
            }

            if (connectionMessage.Length > 0)
            {
                GUILayout.Label(connectionMessage);
            }
            if (GUILayout.Button("Host LAN"))
            {
                StartLan(true);
            }
            GUILayout.Label("Host IPv4 address");
            address = GUILayout.TextField(address, 20);
            if (GUILayout.Button("Join LAN"))
            {
                StartLan(false);
            }
        }

        private void DrawClientGui()
        {
            if (hasSnapshot && !paused && clientPhase != RoundPhase.Result)
            {
                DrawPlayHud(true);
                return;
            }
            GUILayout.BeginArea(new Rect((Screen.width - 350f) * 0.5f, (Screen.height - 180f) * 0.5f, 350f, 180f), GUI.skin.box);
            if (hasSnapshot && clientPhase == RoundPhase.Result)
            {
                GUILayout.Label(clientWinner == 0 ? "No winner" : clientWinner == 2 ? "You escaped" : "Host escaped");
            }
            DrawLanMenu();
            GUILayout.EndArea();
        }
    }
}
