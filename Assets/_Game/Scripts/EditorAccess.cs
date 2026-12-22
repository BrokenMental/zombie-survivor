#if UNITY_EDITOR
// Allow editor regression probes to exercise internal rules without reflection in the player.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif
