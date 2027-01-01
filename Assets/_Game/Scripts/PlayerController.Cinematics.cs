using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class PlayerController
    {
        private Transform deskPhone;
        private Vector3 approachStart;
        private Quaternion approachFacing;

        internal void AnswerDeskPhone(Transform phone)
        {
            deskPhone = phone;
            approachStart = transform.position;
            approachFacing = transform.rotation;
            SetPhonePose(PhonePoseMode.DrawAndAnswer);
        }

        private void ApproachDesk()
        {
            float t = PhonePhase(PhonePoseAge, .27f, 1.08f);
            Vector3 end = deskPhone.position + new Vector3(-.53f, 0f, .27f);
            end.y = approachStart.y;
            Vector3 next = Vector3.Lerp(approachStart, end, t);
            Vector3 step = next - transform.position;
            transform.position = next;
            FaceTravel(Quaternion.Slerp(approachFacing, Quaternion.LookRotation(Vector3.right),
                PhonePhase(PhonePoseAge, .08f, .61f)) * Vector3.forward);
            bodyModel.sharedMesh = PhonePoseAge < 1.18f
                ? travelerRig.Advance(next, step, transform.eulerAngles.y, false, false, Time.deltaTime)
                : travelerRig.LookAtPhone(PhoneHeadRotation);
        }

        internal void SetPhonePose(PhonePoseMode mode)
        {
            if (mode != PhonePoseMode.DrawAndAnswer) deskPhone = null;
            lowerPhoneFromEar = mode == PhonePoseMode.LookAtScreen && HasAnsweredPhone;
            phonePoseMode = mode;
            phonePoseStarted = Time.time;
            if (mode == PhonePoseMode.None && phoneRenderer != null)
                phoneRenderer.enabled = false;
        }

        private float PhonePoseAge => Mathf.Max(0f, Time.time - phonePoseStarted);
        private float PhoneLookDuration => lowerPhoneFromEar ? .56f : .75f;
        private Quaternion PhoneHeadRotation
        {
            get
            {
                if (deskPhone != null)
                {
                    float tilt = PhonePhase(PhonePoseAge, 1.18f, 1.51f) * (1f - PhonePhase(PhonePoseAge, 1.73f, 2.38f));
                    return Quaternion.Euler(30f * tilt, 18f * tilt, 0f);
                }
                float look = PhonePhase(PhonePoseAge, PhoneLookDuration * .24f, PhoneLookDuration);
                return Quaternion.Euler(24f * look, 17f * look, 0f);
            }
        }

        internal bool TryGetPhoneHandPose(Vector3 restingWrist, out Vector3 wrist, out Pose phone, out float grip)
        {
            wrist = restingWrist;
            phone = Pose.identity;
            grip = 0f;
            if (phonePoseMode == PhonePoseMode.None)
                return false;

            float age = PhonePoseAge;
            if (phonePoseMode == PhonePoseMode.DrawAndAnswer)
            {
                Pose lifted = new(new Vector3(.234f, .093f, .205f),
                    Quaternion.LookRotation(new Vector3(-.9f, .28f, -.32f), Vector3.up));
                Pose desk = new(BodyVisual.InverseTransformPoint(deskPhone.position),
                    Quaternion.Inverse(BodyVisual.rotation) * deskPhone.rotation);
                if (age < PhoneDrawStart)
                {
                    float reach = PhonePhase(age, .94f, 1.60f);
                    grip = PhonePhase(age, 1.48f, PhoneDrawStart);
                    wrist = Vector3.Lerp(restingWrist, desk.position + desk.rotation * ArenaModels.PhoneGripWrist, reach)
                        + Vector3.up * (.12f * Mathf.Sin(Mathf.PI * reach));
                    phone = desk;
                    return true;
                }

                phone = age < PhoneLiftStart
                    ? MovePhone(desk, new Vector3(.24f, .05f, .43f), lifted,
                        PhonePhase(age, PhoneDrawStart, PhoneLiftStart))
                    : MovePhone(lifted, new Vector3(.242f, .336f, .155f), PhoneAtEar,
                        PhonePhase(age, PhoneLiftStart, PhoneAnswerTime));
            }
            else
            {
                float progress = PhonePhase(age, 0f, PhoneLookDuration);
                phone = lowerPhoneFromEar
                    ? MovePhone(PhoneAtEar, new Vector3(.23f, .32f, .28f), PhoneInView, progress)
                    : MovePhone(PhonePocket, new Vector3(.25f, .04f, .18f), PhoneInView, progress);
                grip = lowerPhoneFromEar ? 1f : PhonePhase(age, 0f, .16f);
                wrist = Vector3.Lerp(restingWrist, phone.position + phone.rotation * ArenaModels.PhoneGripWrist, grip);
                return true;
            }

            grip = 1f;
            wrist = phone.position + phone.rotation * ArenaModels.PhoneGripWrist;
            return true;
        }

        private static float PhonePhase(float age, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, age));

        private static Pose MovePhone(Pose start, Vector3 through, Pose end, float t) =>
            new(Vector3.Lerp(Vector3.Lerp(start.position, through, t), Vector3.Lerp(through, end.position, t), t),
                Quaternion.Slerp(start.rotation, end.rotation, t));

        internal void UpdatePhoneVisual(Pose? phone)
        {
            if (phoneVisual == null || phoneRenderer == null) return;
            phoneRenderer.enabled = phone.HasValue && PhonePoseAge >=
                (phonePoseMode == PhonePoseMode.DrawAndAnswer ? PhoneDrawStart : lowerPhoneFromEar ? 0f : .16f);
            if (deskPhone != null && phoneRenderer.enabled && deskPhone.gameObject.activeSelf)
                deskPhone.gameObject.SetActive(false);
            if (phone.HasValue)
                phoneVisual.SetLocalPositionAndRotation(phone.Value.position, phone.Value.rotation);
        }

        private void SetBedShoesVisible(bool visible, Vector3 standPoint, Quaternion facing)
        {
            if (!visible)
            {
                if (bedShoesVisual != null) bedShoesVisual.SetActive(false);
                return;
            }
            if (bedShoesVisual == null && bodyModel != null)
            {
                bedShoesVisual = new GameObject("Taken-off shoes", typeof(MeshFilter), typeof(MeshRenderer));
                bedShoesVisual.GetComponent<MeshFilter>().sharedMesh = ArenaModels.TakenOffShoes;
                var mr = bedShoesVisual.GetComponent<MeshRenderer>();
                mr.sharedMaterial = bodyModel.GetComponent<MeshRenderer>()?.sharedMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (bedShoesVisual == null) return;
            bedShoesVisual.SetActive(true);
            bedShoesVisual.transform.SetPositionAndRotation(
                new Vector3(standPoint.x, standPoint.y - 1.0f, standPoint.z), facing);
        }

        internal void StartLyingInBed(ArenaDistrict.RestSpot spot)
        {
            ResetMovement();
            previousStandingPoint = spot.StandPoint;
            restStartPosition = spot.StandPoint;
            restStartRotation = Quaternion.LookRotation(spot.Forward);
            restExitPoint = spot.StandPoint;
            furniture = spot;
            restPhase = RestPhase.Resting;
            restProgress = 1f;
            bedLyingElapsed = 3.5f;
            FaceTravel(spot.Forward);
            transform.SetPositionAndRotation(spot.Position, Quaternion.LookRotation(spot.Forward));
            if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            UpdateBedPose(1f);
            SetBedShoesVisible(false, default, Quaternion.identity);
            SetFaceExpression(ArenaModels.FaceExpression.Sleeping);
        }

        internal void BeginWakeUp()
        {
            if (!furniture.HasValue || !TryStandUp() || bodyModel == null) return;
            wakeRig ??= new ArenaModels.WakeUpRig();
            IsWakingUp = true;
            SetBedShoesVisible(false, default, Quaternion.identity);
            UpdateWakeUp(0f);
        }

        internal void UpdateWakeUp(float age, float scan = 0f)
        {
            if (!IsWakingUp) return;
            if (age >= ArenaModels.WakeUpRig.Duration)
            {
                FinishWakeUp();
                return;
            }
            wakeRig.Pose(transform, furniture.Value, age, scan);
            LieBlend = Mathf.Clamp01(-WakePitch / 90f);
            bodyModel.sharedMesh = wakeRig.Mesh;
        }

        internal void FinishWakeUp()
        {
            if (!furniture.HasValue || !TryStandUp()) return;
            furniture.Value.Blanket?.FoldDown(1f, 1f);
            CompleteStandUp();
            SyncFaceOverlay();
        }

        private void CompleteStandUp()
        {
            IsWakingUp = false;
            transform.SetPositionAndRotation(restExitPoint, Quaternion.LookRotation(TravelFacing));
            if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
            furniture = null;
            restPhase = RestPhase.None;
            restProgress = SitBlend = LieBlend = BedMountBlend = 0f;
            bedLyingElapsed = 0f;
            SetBedShoesVisible(false, default, Quaternion.identity);
        }

        internal bool CanUseFurniture(ArenaDistrict.RestSpot spot)
        {
            if (IsResting || IsHiding || !IsGrounded || rollRemaining > 0f) return false;
            // Measure the actual first step, not the handle or the middle of the mattress.
            Vector3 step = spot.EdgePosition - transform.position;
            if (Mathf.Abs(step.y) > .5f) return false;
            step.y = 0f;
            return step.sqrMagnitude <= .9f * .9f && arena.IsPlayerSpaceFree(spot.Position);
        }

        internal void TryUseFurniture(ArenaDistrict.RestSpot spot)
        {
            if (!CanUseFurniture(spot)) return;
            previousStandingPoint = transform.position;
            restStartPosition = transform.position;
            restStartRotation = transform.rotation;
            restExitPoint = previousStandingPoint;
            FaceTravel(spot.Forward);
            furniture = spot;
            restPhase = RestPhase.Entering;
            restProgress = 0f;
            bedLyingElapsed = 0f;
            if (spot.Lying && (worn & Clothing.Shoes) != 0) SetBedShoesVisible(true, spot.StandPoint, Quaternion.LookRotation(spot.Forward));
            IsCrouching = false;
            IsSprinting = false;
            ArmSwing = 0f;
            rollRequested = jumpRequested = false;
            verticalSpeed = 0f;
            recoilRemaining = Vector3.zero;
        }

        internal bool TryStandUp()
        {
            if (!furniture.HasValue) return true;
            if (restPhase == RestPhase.Exiting) return true;
            Vector3 exit = previousStandingPoint;
            if (ArenaCover.Occupies(exit) || !arena.IsPlayerSpaceFree(exit))
            {
                exit = furniture.Value.StandPoint;
                if (ArenaCover.Occupies(exit) || !arena.IsPlayerSpaceFree(exit)) return false;
            }
            restExitPoint = exit;
            restPhase = RestPhase.Exiting;
            bedLyingElapsed = 0f;
            if (faceExpression == ArenaModels.FaceExpression.Sleeping)
                SetFaceExpression(ArenaModels.FaceExpression.Normal);
            return true;
        }

        private void UpdateRestTransition(float dt, Vector3 moveDirection)
        {
            if (IsWakingUp) return; // The opening beat owns the pose, including the initial sleep.
            if (restPhase == RestPhase.Resting && moveDirection.sqrMagnitude > .01f) TryStandUp();
            var spot = furniture.Value;
            if (restPhase == RestPhase.Entering)
            {
                float duration = spot.Lying ? LieTransitionDuration : SitTransitionDuration;
                restProgress = Mathf.Min(1f, restProgress + dt / duration);
                if (restProgress >= 1f) restPhase = RestPhase.Resting;
            }
            else if (restPhase == RestPhase.Resting && spot.Lying)
            {
                bedLyingElapsed += dt;
                if (bedLyingElapsed >= 3f && faceExpression == ArenaModels.FaceExpression.Normal)
                    SetFaceExpression(ArenaModels.FaceExpression.Sleeping);
            }
            else if (restPhase == RestPhase.Exiting)
            {
                float duration = spot.Lying ? StandFromLieDuration : StandFromSitDuration;
                restProgress = Mathf.Max(0f, restProgress - dt / duration);
                if (restProgress <= 0f)
                {
                    spot.Blanket?.SetBlend(0f);
                    CompleteStandUp();
                    return;
                }
            }

            Vector3 standPos = restPhase == RestPhase.Exiting ? restExitPoint : restStartPosition;
            Quaternion targetRot = Quaternion.LookRotation(spot.Forward);
            if (!spot.Lying)
            {
                float t = Mathf.SmoothStep(0f, 1f, restProgress);
                SitBlend = t;
                LieBlend = 0f;
                BedMountBlend = 0f;
                Vector3 pos = Vector3.Lerp(standPos, spot.Position, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * .06f;
                Quaternion rot = restPhase == RestPhase.Exiting ? targetRot : Quaternion.Slerp(restStartRotation, targetRot, t);
                transform.SetPositionAndRotation(pos, rot);
                if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(Mathf.Sin(t * Mathf.PI) * 14f, 0f, 0f));
                if (bodyModel != null) bodyModel.sharedMesh = poses.SitPose(t);
            }
            else
            {
                // 3 articulated stages with zero bed clipping:
                // 1) Sit on bed edge facing outward (legs outside bed)
                // 2) Pivot & swing tucked knees up over the mattress
                // 3) Recline torso flat onto pillow and stretch legs along the blanket
                Quaternion edgeRot = Quaternion.LookRotation(spot.EdgeForward);
                if (restProgress <= .35f)
                {
                    spot.Blanket?.SetBlend(0f);
                    float s1 = Mathf.SmoothStep(0f, 1f, restProgress / .35f);
                    SitBlend = s1;
                    LieBlend = 0f;
                    BedMountBlend = 0f;
                    Vector3 pos = Vector3.Lerp(standPos, spot.EdgePosition, s1);
                    pos.y += Mathf.Sin(s1 * Mathf.PI) * .08f;
                    Quaternion rot = restPhase == RestPhase.Exiting ? edgeRot : Quaternion.Slerp(restStartRotation, edgeRot, s1);
                    transform.SetPositionAndRotation(pos, rot);
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(Mathf.Sin(s1 * Mathf.PI) * 10f, 0f, 0f));
                    if (bodyModel != null) bodyModel.sharedMesh = poses.SitPose(s1);
                }
                else if (restProgress <= .70f)
                {
                    float s2 = Mathf.SmoothStep(0f, 1f, (restProgress - .35f) / .35f);
                    SitBlend = 1f - s2;
                    BedMountBlend = s2;
                    Vector3 pos = Vector3.Lerp(spot.EdgePosition, spot.Position, s2);
                    pos.y += Mathf.Sin(s2 * Mathf.PI) * .08f;
                    Quaternion rot = Quaternion.Slerp(edgeRot, targetRot, s2);
                    transform.SetPositionAndRotation(pos, rot);
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    UpdateBedPose(s2 * .5f);
                }
                else
                {
                    float s3 = Mathf.SmoothStep(0f, 1f, (restProgress - .70f) / .30f);
                    SitBlend = 0f;
                    BedMountBlend = 1f - s3;
                    transform.SetPositionAndRotation(spot.Position, targetRot);
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    UpdateBedPose(.5f + s3 * .5f);
                }
            }
        }

        private void UpdateBedPose(float progress)
        {
            furniture?.Blanket?.SetBlend(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, .96f, progress)));
            if (bodyModel == null) return;
            bodyModel.sharedMesh = poses.BedPose(progress, out float recline);
            LieBlend = recline;
        }

        internal void SetArena(EncounterSession session)
        {
            arena = session;
            var renderers = GetComponentsInChildren<Renderer>(true);
            shadowCasters = new (Renderer, UnityEngine.Rendering.ShadowCastingMode)[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                shadowCasters[i] = (renderers[i], renderers[i].shadowCastingMode);
        }

        internal void SetIndoorShadows(bool indoors)
        {
            if (indoorShadows == indoors || shadowCasters == null) return;
            indoorShadows = indoors;
            foreach (var (renderer, mode) in shadowCasters)
                if (renderer != null)
                    renderer.shadowCastingMode = indoors ? UnityEngine.Rendering.ShadowCastingMode.Off : mode;
        }

        private Quaternion lobbyHead;

        private void LookAroundLobby(float time)
        {
            IsSprinting = false;
            rollRequested = jumpRequested = false;
            gaitTravel = Vector3.zero;
            ArmSwing = 0f;
            stanceRotation = Quaternion.identity;
            CrouchBlend = 0f;
            if (!arena.LookingAroundLobby || travelerRig == null)
            {
                lobbyHead = Quaternion.identity;
                if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
                return;
            }
            useStandingRig = true;
            if (time == 0f)
            {
                travelerRig.Reset(transform.position, transform.eulerAngles.y);
                BodyVisual.localPosition = Vector3.zero;
            }
            // Lead each glance with the head, then let the shoulders catch up.
            float Glance(float t) => -Phase(t, .10f, .62f) + 2f * Phase(t, .89f, 1.66f) - Phase(t, 1.93f, 2.32f);
            float gaze = Glance(time);
            lobbyHead = Quaternion.Euler(-3f * Mathf.Abs(gaze), 42f * gaze, -3f * gaze);
            bodyModel.sharedMesh = travelerRig.PoseUpperBody(Quaternion.Euler(0, 18f * Glance(time - .12f), 0), lobbyHead);
        }

    }
}
