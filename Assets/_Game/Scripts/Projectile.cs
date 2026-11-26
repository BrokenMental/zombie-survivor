using UnityEngine;

namespace ZombieSurvivor
{
    public sealed class Projectile : MonoBehaviour
    {
        internal const float HitRadius = .6f;
        private EncounterSession session;
        private Vector3 firedFrom;
        private Vector3 direction;
        private float speed;
        private float remaining;
        private int damage;

        internal static float HitDistance(Vector3 relative, Vector3 heading)
        {
            float projection = Vector3.Dot(relative, heading);
            float perpendicular = relative.sqrMagnitude - projection * projection;
            if (perpendicular > HitRadius * HitRadius) return float.PositiveInfinity;
            float halfChord = Mathf.Sqrt(Mathf.Max(0, HitRadius * HitRadius - perpendicular));
            return projection + halfChord < 0 ? float.PositiveInfinity : Mathf.Max(0, projection - halfChord);
        }

        public void Launch(EncounterSession owner, Vector3 origin, Vector3 heading, WeaponSettings settings)
        {
            session = owner;
            firedFrom = origin;
            transform.position = origin;
            direction = heading.normalized;
            speed = settings.projectileSpeed;
            remaining = settings.range;
            damage = settings.damage;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!session.IsRunning) return;
            Vector3 start = transform.position;
            float travel = Mathf.Min(remaining, speed * Time.deltaTime);
            EnemyController closest = null;
            float closestDistance = ArenaCover.StopDistance(start, direction, travel);
            foreach (var enemy in session.Enemies)
            {
                if (!enemy.gameObject.activeSelf || enemy.Health.IsDead) continue;
                // Swept sphere test: fast bullets cannot skip enemies between frames.
                float hitDistance = HitDistance(enemy.transform.position - start, direction);
                if (hitDistance <= travel && hitDistance < closestDistance)
                { closest = enemy; closestDistance = hitDistance; }
            }
            if (closest != null)
            {
                transform.position = start + direction * closestDistance;
                closest.TakeHit(damage, firedFrom);
                gameObject.SetActive(false);
                return;
            }
            if (closestDistance <= travel)
            {
                transform.position = start + direction * closestDistance;
                gameObject.SetActive(false);
                return;
            }
            transform.position = start + direction * travel;
            remaining -= travel;
            if (remaining <= 0) gameObject.SetActive(false);
        }
    }
}
