using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class PlayerController
    {
        private float takeoff, softLanding, crawlPhase;
        private bool jumping;
        internal int CrawlSide { get; private set; }
        internal float CrawlStride { get; private set; }
        internal float JumpTuck => jumping && fallDistance < 1.65f ? TravelerRig.JumpFold(verticalSpeed / JumpSpeed) : 0f;
        private float JumpCompression => takeoff > 0f ? .42f * (1f - takeoff / .10f)
            : .58f * Mathf.Sin(Mathf.PI * softLanding / .24f);

        private void ResetPhysicalActions()
        {
            takeoff = softLanding = crawlPhase = CrawlStride = 0f;
            jumping = false;
            StopItemGesture();
        }

        // Effects and inventory counts belong to the inventory transaction. Only queue
        // the matching gesture while the menu has the simulation paused.
        private readonly System.Collections.Generic.Queue<InventoryItem> gestures = new();
        private readonly Mesh[] itemMeshes = new Mesh[4];
        private MeshFilter heldItem;
        private InventoryItem? gesture;
        private float gestureTime;
        private Vector3 itemWrist, supportWrist;
        private float itemGrip;

        internal void QueueItemGesture(InventoryItem item)
        {
            if (item is InventoryItem.Water or InventoryItem.Snack or InventoryItem.Medkit or InventoryItem.TraumaKit)
                gestures.Enqueue(item);
        }

        private void StopItemGesture()
        {
            gestures.Clear();
            gesture = null;
            if (heldItem != null) heldItem.gameObject.SetActive(false);
        }

        private void DisposeItemVisual()
        {
            foreach (var mesh in itemMeshes) if (mesh != null) Destroy(mesh);
        }

        internal bool UpdateItemGesture(bool interrupted, bool firstPerson)
        {
            if (!gesture.HasValue && gestures.Count == 0) return false;
            if (!arena.IsRunning) return gesture.HasValue;
            if (interrupted || IsRolling || IsTraversing || IsHiding || IsResting || !IsGrounded || LandingWeight > 0f)
            {
                StopItemGesture();
                return false;
            }
            if (!gesture.HasValue)
            {
                gesture = gestures.Dequeue();
                gestureTime = 0f;
                if (heldItem == null)
                {
                    var obj = new GameObject("Held supply", typeof(MeshFilter), typeof(MeshRenderer));
                    obj.transform.SetParent(BodyVisual, false);
                    heldItem = obj.GetComponent<MeshFilter>();
                    obj.GetComponent<MeshRenderer>().sharedMaterial = BodyVisual.GetComponent<MeshRenderer>().sharedMaterial;
                }
                int i = gesture == InventoryItem.Water ? 0 : gesture == InventoryItem.Snack ? 1 :
                    gesture == InventoryItem.TraumaKit ? 3 : 2;
                if (itemMeshes[i] == null)
                    itemMeshes[i] = i == 0 ? ArenaModels.WaterBottle() : i == 1 ? ArenaModels.SnackBar() :
                        i == 2 ? ArenaModels.Medkit() : ArenaModels.HotelLoot(InventoryItem.TraumaKit);
                heldItem.sharedMesh = itemMeshes[i];
                heldItem.transform.localScale = Vector3.one * (i == 0 ? .83f : i == 1 ? .68f : .54f);
                heldItem.gameObject.SetActive(true);
            }
            bool water = gesture == InventoryItem.Water;
            bool treatment = gesture == InventoryItem.Medkit || gesture == InventoryItem.TraumaKit;
            gestureTime += Time.deltaTime;
            float t = gestureTime / (treatment ? 1.42f : water ? 1.24f : 1.04f);
            if (t >= 1f)
            {
                heldItem.gameObject.SetActive(false);
                gesture = null;
                return false;
            }
            itemGrip = Phase(t, 0f, .14f) * (1f - Phase(t, .86f, 1f));
            float raise = Phase(t, .08f, .40f) * (1f - Phase(t, .68f, .96f));
            float contact = Phase(t, .32f, .52f) * (1f - Phase(t, .60f, .77f));
            Vector3 offset = ArenaModels.CrouchTorsoOffset * CrouchPoseBlend;
            Vector3 start = new(.25f, -.10f, .23f);
            Vector3 center;
            Quaternion rotation;
            if (gesture == InventoryItem.TraumaKit)
            {
                // Brace the case across the chest and pull the fastening strap sideways.
                Vector3 target = firstPerson ? new Vector3(.012f, .39f, .48f) : new Vector3(.018f, .18f, .265f);
                float pull = Phase(t, .37f, .66f) * (1f - Phase(t, .68f, .86f));
                rotation = Quaternion.Euler(firstPerson ? -31f : 18f, 8f, 14f * raise);
                center = offset + Vector3.Lerp(start, target, raise);
                supportWrist = center + rotation * new Vector3(-.098f, -.042f, .015f);
                itemWrist = center + rotation * new Vector3(.105f - .155f * raise + .21f * pull, .074f, -.008f);
                center -= rotation * Vector3.up * .05f;
            }
            else if (treatment)
            {
                // Hold the kit at the left forearm, press twice and ease the hand away.
                Vector3 target = firstPerson ? new Vector3(-.06f, .385f, .475f) : new Vector3(-.10f, .115f, .255f);
                float press = contact * (.5f - .5f * Mathf.Cos(16f * Mathf.PI * t));
                center = offset + Vector3.Lerp(start, target, raise);
                rotation = Quaternion.Euler(firstPerson ? -24f : -8f, -12f, -12f * contact);
                supportWrist = center + rotation * new Vector3(-.075f, -.065f, .005f);
                itemWrist = center + rotation * new Vector3(.103f - .062f * contact, .018f + .103f * contact - .043f * press, -.02f);
                center -= rotation * Vector3.up * .05f;
            }
            else
            {
                Vector3 mouth = firstPerson ? new Vector3(.055f, .405f, .39f) : new Vector3(.012f, .425f, .115f);
                mouth.z += .18f * CrouchPoseBlend;
                rotation = water ? Quaternion.Euler(-54f * raise - 48f * contact, -16f, 0f)
                    : Quaternion.Euler(0f, -54f * raise, -30f * raise);
                Vector3 grip = offset + Vector3.Lerp(start,
                    mouth + rotation * (water ? Vector3.down * .115f : Vector3.right * .083f), raise);
                itemWrist = grip + new Vector3(.048f, -.026f, -.018f);
                supportWrist = grip + new Vector3(-.075f, -.09f, .01f);
                center = grip - rotation * Vector3.up * (water ? .123f : .031f);
            }
            heldItem.transform.SetLocalPositionAndRotation(center, rotation);
            return true;
        }

        internal void PoseItemHands(ref Vector3 right, ref Vector3 left, ref Vector2 grasp, bool holdingLight)
        {
            right = Vector3.Lerp(right, itemWrist, itemGrip);
            grasp.x = itemGrip;
            if (holdingLight) return;
            left = Vector3.Lerp(left, supportWrist, itemGrip);
            grasp.y = itemGrip * .58f;
        }

        private void ToggleProne()
        {
            if (IsProne) { ExitHide(); return; }
            if (!CanStartObstacle || takeoff > 0f || jumpRequested || rollRequested || LandingWeight > 0f) return;
            if (!FitsProne(transform.position, TravelFacing))
            {
                arena.ShowInteractionTooltip("엎드릴 공간이 부족합니다.");
                return;
            }
            hideMode = HideMode.Crawl;
            hidePhase = RestPhase.Entering;
            hideProgress = crawlPhase = CrawlStride = CrouchBlend = ArmSwing = 0f;
            hideStartPosition = hideTargetPosition = hideExitPosition = transform.position;
            hideStartRotation = transform.rotation;
            hideTargetRotation = Quaternion.LookRotation(TravelFacing);
            hideFoliage = null;
            IsSprinting = IsCrouching = false;
            recoilRemaining = Vector3.zero;
        }

        internal void StopCrawlForGrab()
        {
            if (!IsProne) return;
            hideMode = HideMode.None;
            hidePhase = RestPhase.None;
            hideProgress = CrawlStride = 0f;
            if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
            if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        // The standing capsule protects the hips. Check the head, boots and floor separately.
        private bool FitsProne(Vector3 root, Vector3 heading)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 end = root + heading * (side * .53f);
                if (!ArenaCover.CanTraverse(root, end) || !arena.IsPlayerSpaceFree(end)
                    || ArenaCover.HasDrop(end, arena.Ground)) return false;
            }
            return true;
        }

        private void UpdateCrawl(float dt, Vector3 direction)
        {
            if (SurvivorInput.Sprint) { ExitHide(); return; }
            Vector3 start = transform.position;
            Vector3 facing = transform.forward;
            Vector3 aim = followCamera != null && followCamera.UsesFacing ? followCamera.Heading
                : direction.sqrMagnitude > .01f ? direction.normalized : facing;
            Vector3 turn = Vector3.RotateTowards(facing, aim, dt * 3.4f, 0f).normalized;
            if ((turn - facing).sqrMagnitude > .000001f && FitsProne(start, turn)) facing = turn;
            Vector3 next = ArenaCover.Move(start, direction * (.96f * injurySpeed * dt), groundBounds, arena);
            arena.FollowStreet(start, ref next);
            if (next == start || Mathf.Abs(next.y - start.y) > .06f || !FitsProne(next, facing) || ArenaCover.HasDrop(next, arena.Ground))
                next = start;
            hideTargetPosition = hideExitPosition = next;
            hideTargetRotation = Quaternion.LookRotation(facing);
            transform.SetPositionAndRotation(next, hideTargetRotation);
            FaceTravel(facing);
            float distance = Vector3.Distance(start, next);
            IsMoving = distance > .0001f;
            float side = Vector3.Dot(next - start, transform.right);
            if (IsMoving) CrawlSide = Mathf.Abs(side) > distance * .65f ? (int)Mathf.Sign(side) : 0;
            else if (CrawlStride == 0f) CrawlSide = 0;
            crawlPhase = Mathf.Repeat(crawlPhase + distance * (Mathf.PI * 2f / 1.08f), Mathf.PI * 2f);
            CrawlStride = Mathf.MoveTowards(CrawlStride, IsMoving ? Mathf.Sin(crawlPhase) : 0f, dt * 7f);
            if (bodyModel != null) bodyModel.sharedMesh = poses.Crawl(CrawlStride, CrawlSide);
            if (BodyVisual != null)
                BodyVisual.SetLocalPositionAndRotation(Vector3.right * (.032f * CrawlStride),
                    Quaternion.Euler(0f, 4f * CrawlStride, 0f));
        }
    }
}
