using System.Collections;
using UnityEngine;

public class GestorGameFeel : MonoBehaviour
{
    public static GestorGameFeel Instancia { get; private set; }

    [Header("Audio Global (SFX)")]
    [SerializeField] private AudioSource fuenteSFX;

    public Vector3 OffsetSacudidaActual { get; private set; }

    private float traumaActual;
    private float magnitudMaximaShake = 0.45f;
    private float decaimientoTrauma = 2.8f;
    private bool enHitStop;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        if (!fuenteSFX) fuenteSFX = gameObject.AddComponent<AudioSource>();
    }

    void Update()
    {
        if (traumaActual > 0f)
        {
            traumaActual = Mathf.Max(0f, traumaActual - decaimientoTrauma * Time.unscaledDeltaTime);
            float shake = traumaActual * traumaActual * magnitudMaximaShake;
            OffsetSacudidaActual = new Vector3(
                Random.Range(-1f, 1f) * shake,
                Random.Range(-1f, 1f) * shake,
                0f
            );
        }
        else
        {
            OffsetSacudidaActual = Vector3.zero;
        }
    }

    public void SacudirCamara(float cantidadTrauma)
    {
        traumaActual = Mathf.Clamp01(traumaActual + cantidadTrauma);
    }

    public void AplicarHitStop(float duracion)
    {
        if (enHitStop || Time.timeScale == 0f || duracion <= 0f) return;
        StartCoroutine(RutinaHitStop(duracion));
    }

    private IEnumerator RutinaHitStop(float duracion)
    {
        enHitStop = true;
        float escalaPrevia = Time.timeScale;
        Time.timeScale = 0.02f;
        yield return new WaitForSecondsRealtime(duracion);
        if (Time.timeScale < 0.1f) Time.timeScale = escalaPrevia;
        enHitStop = false;
    }

    public void ReproducirSFX(AudioClip clip, float volumen = 1f, float variacionPitch = 0.1f)
    {
        if (clip == null || fuenteSFX == null) return;
        fuenteSFX.pitch = 1f + Random.Range(-variacionPitch, variacionPitch);
        fuenteSFX.PlayOneShot(clip, volumen);
    }
}
