using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ZombieSurvivor.Editor
{
    internal static class VerifyFoundation
    {
        internal static IEnumerator Run(EncounterSession session, Action<bool, string> check)
        {
            CheckStorage(check);
            ActionBindings.Reset();
            check(ActionBindings.Assign(0, Key.G) && ActionBindings.Resolve(Key.G) == Key.F
                && ActionBindings.Label("F") == "G", "duplicate action keys swap with their prompts");
            check(!ActionBindings.Assign(0, Key.W) && !ActionBindings.Assign(0, Key.Escape)
                && ActionBindings.Resolve(Key.F) == Key.G, "movement and menu keys stay reserved");
            ActionBindings.Load();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                session.Restart();
                session.Player.transform.position = new Vector3(0, 1.025f, 0);
                session.Player.FaceTravel(Vector3.forward);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.15f);
                var origin = session.Player.transform.position;
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
                yield return new WaitForSeconds(.35f);
                check(Vector3.Distance(origin, session.Player.transform.position) > .2f && SurvivorInput.UsingPad,
                    "left stick moves the player and switches help");
                yield return Tap(GamepadButton.Select);
                check(session.MapOpen && Time.timeScale == 0, "gamepad map pauses gameplay");
                yield return Tap(GamepadButton.East);
                check(!session.MapOpen && !session.Player.IsRolling, "closing map does not start a roll");
                yield return Tap(GamepadButton.DpadUp);
                check(session.InventoryOpen, "gamepad opens inventory");
                check(session.CollectInventoryItem(InventoryItem.Snack), "collect snack");
                yield return Tap(GamepadButton.South);
                check(session.SnackRemaining == 30f && !session.TryEatSnack(), "snack starts once while paused");
                yield return Tap(GamepadButton.East);
                yield return Tap(GamepadButton.Start);
                check(session.SettingsOpen && Time.timeScale == 0, "Start opens settings");
                float snackTime = session.SnackRemaining;
                yield return new WaitForSecondsRealtime(.1f);
                check(snackTime > 0 && snackTime < 30f && session.SnackRemaining == snackTime,
                    "snack advances in play and pauses in settings");
                yield return Tap(GamepadButton.North);
                var quality = RuntimeOptions.Selected;
                yield return Tap(GamepadButton.South);
                check(RuntimeOptions.Selected != quality, "gamepad changes graphics preset");
                for (int i = 0; i < 3; i++) RuntimeOptions.Change(0);
                yield return Tap(GamepadButton.East);
                yield return Tap(GamepadButton.South);
                check(!session.SettingsOpen && session.Player.IsGrounded, "resume does not also jump");
                float before = session.Elapsed;
                session.SendMessage("OnApplicationPause", true);
                yield return null;
                session.SendMessage("OnApplicationPause", false);
                check(session.SettingsOpen && before == session.Elapsed && Time.timeScale == 0,
                    "background pause requires explicit resume");
                session.CloseSettings();
                yield return null;
                session.Weapons.TryAcquire(session.Weapons.Pistol);
                int slot = session.Weapons.ActiveSlot;
                yield return Tap(GamepadButton.North);
                check(session.Weapons.ActiveSlot != slot, "gamepad cycles weapons");
                yield return Tap(GamepadButton.South);
                yield return new WaitForSeconds(.1f);
                check(!session.Player.IsGrounded, "gamepad jump");
                session.Restart();
                var district = UnityEngine.Object.FindAnyObjectByType<ArenaDistrict>();
                var car = district.Cars[0];
                session.SendMessage("Board", car);
                Vector3 start = car.Body.position;
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
                yield return new WaitForSeconds(.45f);
                check(session.Driving && Vector3.Distance(car.Body.position, start) > .1f, "gamepad throttle");
                yield return Tap(GamepadButton.West);
                check(!session.Driving, "gamepad leaves car");
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                session.Restart();
            }

            IEnumerator Tap(GamepadButton button)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }
        }

        private static void CheckStorage(Action<bool, string> check)
        {
            string path = Path.GetFullPath(Path.Combine("Logs", "Checkpoints", Guid.NewGuid().ToString("N")));
            var store = new CheckpointStore(path);
            var inventory = new SurvivorInventory();
            inventory.TryCollect(InventoryItem.Bag);
            inventory.TryCollect(InventoryItem.Shoes);
            inventory.TryCollect(InventoryItem.RoomKey);
            inventory.TryCollect(InventoryItem.Fuel);
            inventory.TryCollect(InventoryItem.Water);
            inventory.TryCollect(InventoryItem.Snack);
            inventory.TryCollect(InventoryItem.TraumaKit);
            int occupied = inventory.Items.Count;
            inventory.TryCollect(InventoryItem.ShopKey);
            inventory.TryCollect(InventoryItem.HouseKey);
            check(inventory.Progress.Count == 3 && inventory.HasProgress(InventoryItem.ShopKey)
                && inventory.HasProgress(InventoryItem.HouseKey) && inventory.Items.Count == occupied,
                "district keys use progress slots");
            inventory.LeaveDistrict();
            check(inventory.Progress.Count == 1 && inventory.HasProgress(InventoryItem.RoomKey),
                "leaving removes district keys but preserves 501");
            var first = new ArrivalCheckpoint { theme = ArenaDistrict.Theme.HarborMarket,
                received = true, start = Vector3.up, destination = new Vector3(194, 0, 166) };
            inventory.Capture(first);
            check(store.Write(first), "first checkpoint written");
            var second = new ArrivalCheckpoint { theme = ArenaDistrict.Theme.BotanicalGarden, start = Vector3.up };
            inventory.Capture(second);
            check(store.Write(second) && new CheckpointStore(path).Latest?.theme == second.theme, "newest arrival wins");
            File.WriteAllText(Path.Combine(path, "arrival-1.json"), "{");
            var recovery = new CheckpointStore(path);
            check(recovery.Recovered && recovery.Latest?.theme == first.theme, "torn write falls back to older arrival");
            inventory.Reset();
            inventory.Restore(recovery.Latest);
            check(inventory.HasBag && inventory.HasProgress(InventoryItem.RoomKey) && inventory.Worn == Clothing.Shoes
                && inventory.Count(InventoryItem.Fuel) == 1 && inventory.Count(InventoryItem.Water) == 1,
                "bag, clothing, quest, fuel and water restored");
            check(inventory.Count(InventoryItem.Snack) == 1, "arrival retains the snack");
            check(inventory.Count(InventoryItem.TraumaKit) == 1, "arrival retains the trauma kit");
            first.worn = (Clothing)32;
            check(!store.Write(first), "invalid clothing rejected");
            File.WriteAllText(Path.Combine(path, "arrival-1.json"), "{\"version\":2}");
            check(!new CheckpointStore(path).Write(second), "unknown future version is not overwritten");

            string shelterPath = Path.Combine(path, "Shelters");
            var rules = Resources.Load<CampaignSettings>("Homecoming");
            var shelters = new CheckpointStore(shelterPath, rules);
            var arrival = new ArrivalCheckpoint { theme = ArenaDistrict.Theme.HarborMarket, isShelter = true };
            inventory.Capture(arrival);
            arrival.shelter = new ShelterProgress { next = 2, level = 1, party = 1, recruits = 1,
                upgrades = new[] { 0, 0, 0 }, food = 41, water = 62, materials = 9 };
            check(shelters.Write(arrival) && new CheckpointStore(shelterPath, rules).Latest?.shelter?.materials == 9,
                "a separate shelter slot restores campaign progress");
            check(new CheckpointStore(shelterPath).Latest == null && !shelters.Write(second),
                "district and campaign saves cannot be exchanged");
            var changed = JsonUtility.FromJson<ArrivalCheckpoint>(JsonUtility.ToJson(arrival));
            changed.shelter.party = 2;
            check(!shelters.Write(changed), "an unrecruited companion cannot join");
            changed.shelter.party = 0;
            changed.shelter.next = rules.stages.Length + 1;
            check(!shelters.Write(changed), "a stage beyond the ending cannot load");
            changed.shelter.next = 3;
            check(shelters.Write(changed), "the alternate slot accepts a valid later stage");
            File.WriteAllText(Path.Combine(shelterPath, "arrival-1.json"), "{");
            var previous = new CheckpointStore(shelterPath, rules);
            check(previous.Recovered && previous.Latest?.shelter?.next == 2, "recover the previous shelter after a torn write");
        }
    }
}
