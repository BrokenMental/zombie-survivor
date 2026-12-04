using System;
using UnityEngine;

namespace ZombieSurvivor
{
    [CreateAssetMenu(menuName = "Zombie Survivor/Wave Settings")]
    public sealed class WaveSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Phase
        {
            [Min(0)] public float startsAt;
            [Min(.1f)] public float spawnInterval = 1.5f;
            [Min(1)] public int populationLimit = 30;
            [Min(0)] public int fastEvery;
            [Min(0)] public int bruteEvery;
            [Min(0)] public int ambusherEvery;
            [Min(0)] public int variantEvery;
            public EnemySettings[] variants = Array.Empty<EnemySettings>();

            public EnemySettings SelectEnemy(int sequence, EnemySettings walker, EnemySettings runner,
                EnemySettings brute, EnemySettings ambusher)
            {
                if (variantEvery > 0 && sequence >= variantEvery && variants != null && variants.Length > 0
                    && sequence % variantEvery == 0)
                {
                    var variant = variants[(sequence / variantEvery - 1) % variants.Length];
                    if (variant != null) return variant;
                }
                if (ambusher != null && ambusherEvery > 0 && sequence % ambusherEvery == 0) return ambusher;
                if (brute != null && bruteEvery > 0 && sequence % bruteEvery == 0) return brute;
                if (runner != null && fastEvery > 0 && sequence % fastEvery == 0) return runner;
                return walker;
            }
        }
        public Phase[] phases =
        {
            new Phase { bruteEvery = 9 },
            new Phase { startsAt = 60, spawnInterval = .9f, populationLimit = 60, fastEvery = 3, bruteEvery = 9, ambusherEvery = 7 },
            new Phase { startsAt = 120, spawnInterval = .5f, populationLimit = 100, fastEvery = 2, bruteEvery = 7, ambusherEvery = 5 }
        };

        public Phase At(float elapsed)
        {
            Phase selected = phases[0];
            foreach (var phase in phases)
                if (phase.startsAt <= elapsed && phase.startsAt >= selected.startsAt) selected = phase;
            return selected;
        }
    }
}
