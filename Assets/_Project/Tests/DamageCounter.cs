using DeadZone.Core;
using UnityEngine;

namespace DeadZone.Tests
{
    public sealed class DamageCounter : MonoBehaviour, IDamageable
    {
        public int Hits { get; private set; }

        public void TakeDamage(float damage) => Hits++;

        public void TakeDamage(DamageInfo info) => Hits++;
    }
}
