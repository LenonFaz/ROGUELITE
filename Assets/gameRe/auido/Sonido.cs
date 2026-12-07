using System.Collections.Generic;
using UnityEngine;

public static class Sonido
{
    private static AudioSource fuenteGlobal;
    private static readonly Dictionary<AudioClip, float> ultimoTiempoReproduccion = new Dictionary<AudioClip, float>();

    private static AudioSource ObtenerFuente()
    {
        if (fuenteGlobal == null)
        {
            GameObject obj = new GameObject("ReproductorSFX_Global");
            Object.DontDestroyOnLoad(obj);
            fuenteGlobal = obj.AddComponent<AudioSource>();
            fuenteGlobal.playOnAwake = false;
            fuenteGlobal.spatialBlend = 0f;
        }
        return fuenteGlobal;
    }

    /// <summary>
    /// Reproduce un clip con control total de volumen, rango de pitch y tiempo mínimo entre repeticiones.
    /// </summary>
    public static void Tocar(AudioClip clip, float volumen = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f, float cooldownMinimo = 0f)
    {
        if (clip == null) return;

        if (cooldownMinimo > 0f)
        {
            if (ultimoTiempoReproduccion.TryGetValue(clip, out float ultimoTiempo))
            {
                if (Time.unscaledTime - ultimoTiempo < cooldownMinimo) return;
            }
            ultimoTiempoReproduccion[clip] = Time.unscaledTime;
        }

        AudioSource src = ObtenerFuente();
        src.pitch = Mathf.Approximately(pitchMin, pitchMax) ? pitchMin : Random.Range(pitchMin, pitchMax);
        src.PlayOneShot(clip, Mathf.Clamp01(volumen));
    }

    /// <summary>
    /// Elige un clip aleatorio de un arreglo (ideal para golpes múltiples o variantes).
    /// </summary>
    public static void TocarAleatorio(AudioClip[] clips, float volumen = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f, float cooldownMinimo = 0f)
    {
        if (clips == null || clips.Length == 0) return;

        AudioClip elegido = clips[Random.Range(0, clips.Length)];
        Tocar(elegido, volumen, pitchMin, pitchMax, cooldownMinimo);
    }

    /// <summary>
    /// Inicia un sonido en bucle vinculado a un GameObject (se destruye solo si el objeto muere o se desactiva).
    /// </summary>
    public static AudioSource IniciarLoop(GameObject dueno, AudioClip clip, float volumen = 0.8f, float pitch = 1f, float spatialBlend = 0f)
    {
        if (dueno == null || clip == null) return null;

        AudioSource src = dueno.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.volume = Mathf.Clamp01(volumen);
        src.pitch = pitch;
        src.spatialBlend = Mathf.Clamp01(spatialBlend);
        src.Play();
        return src;
    }

    public static void DetenerLoop(AudioSource fuenteLoop)
    {
        if (fuenteLoop != null)
        {
            fuenteLoop.Stop();
            Object.Destroy(fuenteLoop);
        }
    }
}
