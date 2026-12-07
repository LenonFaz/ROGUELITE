using UnityEngine;

public class SonidoAlAparecer : MonoBehaviour
{
    [Header("Sonido al Instanciarse (Balas / Efectos)")]
    [SerializeField] private AudioClip[] clips;
    [SerializeField, Range(0f, 1.5f)] private float volumen = 0.65f;
    [SerializeField, Range(0.5f, 1.5f)] private float pitchMin = 0.92f;
    [SerializeField, Range(0.5f, 1.5f)] private float pitchMax = 1.08f;
    [SerializeField, Min(0f), Tooltip("Evita saturación cuando salen muchas balas en ráfaga.")]
    private float cooldownMinimo = 0.045f;

    void OnEnable()
    {
        Sonido.TocarAleatorio(clips, volumen, pitchMin, pitchMax, cooldownMinimo);
    }
}
