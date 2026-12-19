using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ZombieSurvivor.Editor
{
    // Keep destinations off the game screen and record only in explicitly selected trials.
    internal sealed class NightWalk
    {
        private const string Menu = "Zombie Survivor/Night Walk/";
        private const float StartTime = 181f;
        private EncounterSession session;
        private string path;
        private Vector3 shop, previous;
        private float distance, nextSample;
        public bool VisitedShop { get; private set; }

        [MenuItem(Menu + "1")]
        private static void First() => Begin(1);
        [MenuItem(Menu + "2")]
        private static void Second() => Begin(2);
        [MenuItem(Menu + "3")]
        private static void Third() => Begin(3);
        [MenuItem(Menu + "4")]
        private static void Fourth() => Begin(4);

        [MenuItem(Menu + "1", true), MenuItem(Menu + "2", true),
         MenuItem(Menu + "3", true), MenuItem(Menu + "4", true)]
        private static bool Ready() => Application.isPlaying &&
            UnityEngine.Object.FindAnyObjectByType<EncounterSession>() is { SettingsOpen: false } game
            && (game.State == EncounterSession.SessionState.Ready || game.IntroPlaying);

        internal static NightWalk Begin(int trial)
        {
            var game = UnityEngine.Object.FindAnyObjectByType<EncounterSession>();
            Prepare(game, trial);
            var entrances = DistrictsAuditProbe.ShopEntrances(UnityEngine.Object.FindAnyObjectByType<ArenaDistrict>());
            Vector3 from = game.Player.transform.position;
            if (entrances.Count == 0)
            {
                game.ReturnToTitle();
                throw new InvalidOperationException("No accessible shop entrance.");
            }
            entrances.Sort((a, b) => (a - from).sqrMagnitude.CompareTo((b - from).sqrMagnitude));
            return Record(game, entrances[0], (Application.isBatchMode ? "audit-" : "walk-") + trial);
        }

        private static void Prepare(EncounterSession game, int trial)
        {
            // Match the four previously measured starts, retaining normal farthest-pier selection.
            Vector2 target = trial switch
            {
                1 => new Vector2(-34.4f, -34.4f),
                2 => new Vector2(-103.2f, 34.4f),
                3 => new Vector2(-34.4f, 103.2f),
                4 => new Vector2(103.2f, 34.4f),
                _ => throw new ArgumentOutOfRangeException(nameof(trial))
            };
            typeof(EncounterSession).GetProperty(nameof(game.CurrentTheme)).SetValue(game, ArenaDistrict.Theme.BotanicalGarden);
            for (int i = 0; i < 64; i++)
            {
                game.Restart();
                Vector3 p = game.Player.transform.position;
                if (Vector2.Distance(new Vector2(p.x, p.z), target) > .1f) continue;
                typeof(EncounterSession).GetProperty(nameof(game.Elapsed)).SetValue(game, StartTime);
                typeof(EncounterSession).GetField("nextSpawn", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(game, float.PositiveInfinity);
                return;
            }
            game.ReturnToTitle();
            throw new InvalidOperationException("Night walk start unavailable.");
        }

        private static NightWalk Record(EncounterSession game, Vector3 entrance, string label)
        {
            Directory.CreateDirectory("Logs/NightWalk");
            var path = $"Logs/NightWalk/{label}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.csv";
            var walk = new NightWalk { session = game, shop = entrance, previous = game.Player.transform.position, path = path };
            File.WriteAllText(path, "event,seconds,x,z,meters,shop_m,pier_m,light\n");
            walk.Sample("start");
            game.StartCoroutine(walk.Track());
            return walk;
        }

        private IEnumerator Track()
        {
            while (session.Elapsed >= StartTime && session.CurrentTheme == ArenaDistrict.Theme.BotanicalGarden)
            {
                UpdatePosition();
                if (session.State != EncounterSession.SessionState.Playing)
                {
                    Sample(session.State.ToString());
                    yield break;
                }
                if (session.IsRunning && session.Elapsed >= nextSample) Sample("walk");
                yield return null;
            }
        }

        private void UpdatePosition()
        {
            Vector3 position = session.Player.transform.position;
            distance += FlatDistance(position, previous);
            previous = position;
            if (!VisitedShop && FlatDistance(position, shop) <= 2f && Mathf.Abs(position.y - shop.y) < 1f)
            {
                VisitedShop = true;
                Sample("shop");
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private void Sample(string marker)
        {
            nextSample = session.Elapsed + .25f;
            File.AppendAllText(path, FormattableString.Invariant(
                $"{marker},{session.Elapsed - StartTime:F2},{previous.x:F2},{previous.z:F2},{distance:F2},{FlatDistance(previous, shop):F2},{FlatDistance(previous, session.RescuePoint):F2},{session.Vision.FlashlightOn}\n"));
        }
    }
}
