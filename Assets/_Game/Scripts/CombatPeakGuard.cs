using UnityEngine;

namespace ZombieSurvivor
{
    // Process the listener mix, including overlapping spatial voices and one-shot effects.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioListener))]
    public sealed class CombatPeakGuard : MonoBehaviour
    {
        private const float Threshold = .85f;
        private const float Headroom = .13f;

        // The audio thread must not allocate or access scene state.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            for (int frame = 0; frame < data.Length; frame += channels)
            {
                float peak = 0f;
                for (int channel = 0; channel < channels; channel++)
                    peak = System.Math.Max(peak, System.Math.Abs(data[frame + channel]));
                if (peak <= Threshold) continue;

                // Unit slope at the knee, approaching 0.98. Link channels to preserve direction.
                float excess = peak - Threshold;
                float gain = (Threshold + Headroom * excess / (Headroom + excess)) / peak;
                for (int channel = 0; channel < channels; channel++)
                    data[frame + channel] *= gain;
            }
        }
    }
}
