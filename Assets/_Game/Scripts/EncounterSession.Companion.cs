using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private MeshFilter worker;
        private Transform workerFace;
        private float workerLook;
        private Material workerExpression;
        private TravelerRig workerRig;
        private TravelerArms workerArms;
        private bool joined, traded, aided, passenger, facingWorker;
        private float tradeGestureUntil;
        private readonly List<Vector3> footsteps = new(64);
        private Vector3 lastStep;
        private bool WorkerOnFoot => worker != null && worker.gameObject.activeSelf;
        private Vector3 WorkerAnchor => worker.transform.position + Vector3.up * .78f;

        private void ResetWorker(Vector3 start)
        {
            joined = traded = aided = passenger = facingWorker = false;
            tradeGestureUntil = 0f;
            footsteps.Clear();
            if (worker != null) worker.gameObject.SetActive(false);
            if (Campaign || CurrentTheme != ArenaDistrict.Theme.HarborMarket || district == null || Player.BodyVisual == null) return;
            // Arrival validation reserves a clear strip in front of each market spawn.
            for (int side = 1; side >= -1; side--)
            {
                Vector3 point = start + new Vector3(side * 1.15f, 0, 3.35f);
                point.y = StreetHeight(point) + 1f;
                if (!ArenaCover.CanTraverse(start, point) || ArenaCover.HasDrop(point, Ground)) continue;
                PlaceWorker(point, start);
                ShowInteractionTooltip("항구 직원  “저도 데려가 주세요!”");
                return;
            }
        }

        private void PlaceWorker(Vector3 point, Vector3 look)
        {
            if (worker == null)
            {
                var actor = new GameObject("Market volunteer", typeof(MeshFilter), typeof(MeshRenderer));
                actor.transform.SetParent(transform, false);
                var mat = Player.BodyVisual.GetComponent<MeshRenderer>().sharedMaterial;
                actor.GetComponent<MeshRenderer>().sharedMaterial = mat;
                worker = actor.GetComponent<MeshFilter>();
                workerArms = new TravelerArms(actor.transform, mat, dockWorker: true);
                workerRig = new TravelerRig(actor.transform, ArenaModels.DockWorker);
                var face = ArenaModels.AddTravelerFace(actor.transform, mat, ArenaModels.DockWorker.Face, "Volunteer face");
                workerExpression = face.sharedMaterial;
                workerFace = face.transform;
            }
            worker.gameObject.SetActive(true);
            Vector3 direction = Vector3.ProjectOnPlane(look - point, Vector3.up);
            worker.transform.SetPositionAndRotation(point, Quaternion.LookRotation(direction));
            workerRig.Reset(point, worker.transform.eulerAngles.y);
            workerLook = 0f;
            lastStep = look;
            footsteps.Clear();
            PoseWorker(Vector3.zero, 0f);
        }

        private bool CanTalkToWorker()
        {
            if (!WorkerOnFoot || traded || !Player.IsGrounded || Player.IsRolling) return false;
            Vector3 point = worker.transform.position;
            Vector3 position = Player.transform.position;
            return (point - position).sqrMagnitude <= ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach
                && IsLookingAtTarget(point + Vector3.up * .32f) && !ArenaCover.Blocks(position, point);
        }

        private void TalkToWorker()
        {
            if (!joined)
            {
                joined = true;
                lastStep = Player.transform.position;
                ShowInteractionTooltip("항구 직원 합류 · 위급할 때 한 번 치료해 줍니다");
            }
            else if (inventory.ExchangeBattery())
            {
                traded = true;
                tradeGestureUntil = Time.time + .75f;
                ShowInteractionTooltip("건전지 1개를 건네고 특수 구급함을 받았습니다.");
            }
            else ShowInteractionTooltip("특수 구급함을 받으려면 건전지 1개가 필요합니다.");
        }

        private void UpdateWorker(float dt)
        {
            if (passenger)
            {
                if (!Driving) TryLeavePassenger();
                return;
            }
            if (!WorkerOnFoot) return;
            Vector3 from = worker.transform.position;
            Vector3 player = Player.transform.position;
            Vector3 delta = player - from;
            Vector3 travel = Vector3.zero;
            if (joined && !Driving)
            {
                // Save actual turns while following. Never warp across a wall to catch up.
                if (Player.IsGrounded && (player - lastStep).sqrMagnitude > .36f)
                {
                    if (footsteps.Count == 64) footsteps.RemoveAt(0);
                    footsteps.Add(lastStep = player);
                }
                bool direct = ArenaCover.CanTraverse(from, player);
                if (direct) footsteps.Clear();
                else if (footsteps.Count > 1)
                {
                    // Skip ahead to the most recent directly reachable waypoint to avoid corner zigzags.
                    for (int i = footsteps.Count - 1; i > 0; i--)
                    {
                        if (!ArenaCover.CanTraverse(from, footsteps[i])) continue;
                        footsteps.RemoveRange(0, i);
                        break;
                    }
                }
                while (footsteps.Count > 0 && (footsteps[0] - from).sqrMagnitude < .36f)
                    footsteps.RemoveAt(0);
                Vector3 goal = !direct && footsteps.Count > 0 ? footsteps[0] : player;
                Vector3 path = Vector3.ProjectOnPlane(goal - from, Vector3.up);
                float gap = goal == player ? 1.55f : 0f;
                // Make room when the traveler reverses into their companion.
                if (delta.sqrMagnitude < 1.28f * 1.28f && Mathf.Abs(delta.y) < .5f)
                {
                    Vector3 away = Vector3.ProjectOnPlane(-delta, Vector3.up).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, away);
                    path = away * .45f + side;
                    if (!ArenaCover.CanTraverse(from, from + path)) path = away * .45f - side;
                    gap = 0f;
                }
                float speed = delta.sqrMagnitude > 10f ? 6.6f : 3.7f;
                float step = Mathf.Min(speed * Mathf.Min(.1f, dt), Mathf.Max(0, path.magnitude - gap));
                if (step > 0f)
                {
                    Vector3 next = ArenaCover.Move(from, path.normalized * step, GroundBounds, this, companion: true);
                    FollowStreet(from, ref next);
                    if (Mathf.Abs(next.y - from.y) < .10f && !ArenaCover.HasDrop(next, Ground) && !ArenaCover.Occupies(next))
                    {
                        worker.transform.position = next;
                        travel = next - from;
                    }
                }
                if (!aided && PlayerHealth.Current <= 35 && delta.sqrMagnitude <= 4f
                    && !ArenaCover.Blocks(from, player) && PlayerHealth.Heal(25))
                {
                    aided = true;
                    ShowInteractionTooltip("동료의 응급 처치 · 체력 +25");
                }
            }
            Vector3 facing = Vector3.ProjectOnPlane(travel.sqrMagnitude > .00001f ? travel : delta, Vector3.up);
            if (facing.sqrMagnitude > .00001f)
                worker.transform.rotation = Quaternion.RotateTowards(worker.transform.rotation, Quaternion.LookRotation(facing), dt * 420f);
            PoseWorker(travel, dt);
        }

        private void PoseWorker(Vector3 travel, float dt)
        {
            bool running = travel.magnitude > 4f * dt;
            worker.sharedMesh = dt > 0f ? workerRig.Advance(worker.transform.position, travel,
                worker.transform.eulerAngles.y, running, false, dt) : ArenaModels.DockWorker.Idle;
            var pose = dt > 0f ? workerRig.RunTorso : Pose.identity;
            var pivot = TravelerRig.Pivot;
            Quaternion look = Quaternion.identity;
            if (VisualTrial.Person && dt > 0f)
            {
                Vector3 direction = travel.sqrMagnitude > .00001f ? travel : Player.transform.position - worker.transform.position;
                float remaining = Vector3.SignedAngle(worker.transform.forward,
                    Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.up);
                workerLook = Mathf.MoveTowards(workerLook, Mathf.Clamp(remaining, -28f, 28f), dt * 550f);
                if (Mathf.Abs(workerLook) > .05f)
                {
                    look = Quaternion.Euler(0f, workerLook, 0f);
                    worker.sharedMesh = worker.sharedMesh == workerRig.Mesh
                        ? workerRig.TurnHead(look) : workerRig.PoseUpperBody(Quaternion.identity, look);
                }
            }
            Vector3 neck = TravelerRig.PhoneHeadPivot;
            workerFace.SetLocalPositionAndRotation(pivot + pose.position + pose.rotation * (neck - look * neck - pivot),
                pose.rotation * look);
            float swing = travel.sqrMagnitude > .00001f ? Mathf.Sin(workerRig.Phase * Mathf.PI * 2f) * .21f : 0f;
            Vector3 right = joined ? new Vector3(.255f, -.21f + swing * .32f, .11f + swing)
                : new Vector3(.33f + .10f * Mathf.Sin(Time.time * 5), .64f, .11f);
            if (Time.time < tradeGestureUntil)
            {
                float give = Mathf.Sin(Mathf.Clamp01(1f - (tradeGestureUntil - Time.time) / .75f) * Mathf.PI);
                right = Vector3.Lerp(right, new Vector3(.18f, .08f, .46f), give);
            }
            workerArms.Pose(right, new Vector3(-.255f, -.21f - swing * .32f, .11f - swing),
                0f, true, torsoOffset: pose.position, torsoTurn: pose.rotation);
        }

        private void TryLeavePassenger()
        {
            Vector3 origin = Player.transform.position;
            for (int i = 0; i < 8; i++)
            {
                Vector3 point = origin + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 1.55f;
                point.y = StreetHeight(point) + 1f;
                if (!ArenaCover.CanTraverse(origin, point) || !IsPlayerSpaceFree(point) || ArenaCover.HasDrop(point, Ground)) continue;
                passenger = false;
                PlaceWorker(point, origin);
                return;
            }
        }

        internal bool WorkerBlocksCar(Vector3 center, Quaternion rotation)
        {
            if (!WorkerOnFoot) return false;
            Vector3 local = Quaternion.Inverse(rotation) * (worker.transform.position - center);
            return Mathf.Abs(local.y - 1f) < 1.6f && Mathf.Abs(local.x) < 1f + ArenaCover.BodyRadius
                && Mathf.Abs(local.z) < 2f + ArenaCover.BodyRadius;
        }
    }
}
