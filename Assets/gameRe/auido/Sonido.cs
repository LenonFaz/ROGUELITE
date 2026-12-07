using System.Collections.Generic;
using UnityEngine;

public static class Sonido
{
    private const int CantidadCanales = 12;
    private static readonly AudioSource[] canales = new AudioSource[CantidadCanales];
    private static int indiceCanalActual;
    private static GameObject contenedorGlobal;
    private static readonly Dictionary<AudioClip, float> ultimoTiempoReproduccion = new Dictionary<AudioClip, float>();

    private static AudioSource ObtenerCanalLibre()
    {
        if (contenedorGlobal == null)
        {
            contenedorGlobal = new GameObject("ReproductorSFX_Pool");
            Object.DontDestroyOnLoad(contenedorGlobal);

            for (int i = 0; i < CantidadCanales; i++)
            {
                AudioSource src = contenedorGlobal.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                canales[i] = src;
            }
            indiceCanalActual = 0;
        }

        // Buscar primero un canal que no esté reproduciendo nada
        for (int i = 0; i < CantidadCanales; i++)
        {
            int idx = (indiceCanalActual + i) % CantidadCanales;
            if (canales[idx] != null && !canales[idx].isPlaying)
            {
                indiceCanalActual = (idx + 1) % CantidadCanales;
                return canales[idx];
            }
        }

        // Si todos están ocupados, rotar al siguiente sin tocar los demás
        AudioSource elegido = canales[indiceCanalActual];
        indiceCanalActual = (indiceCanalActual + 1) % CantidadCanales;
        return elegido;
    }

    public static void Tocar(AudioClip clip, float volumen = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f, float cooldownMinimo = 0.02f)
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

        AudioSource src = ObtenerCanalLibre();
        if (src == null) return;

        src.pitch = Mathf.Approximately(pitchMin, pitchMax) ? pitchMin : Random.Range(pitchMin, pitchMax);
        src.PlayOneShot(clip, Mathf.Clamp01(volumen));
    }

    public static void TocarAleatorio(AudioClip[] clips, float volumen = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f, float cooldownMinimo = 0.02f)
    {
        if (clips == null || clips.Length == 0) return;

        AudioClip elegido = clips[Random.Range(0, clips.Length)];
        Tocar(elegido, volumen, pitchMin, pitchMax, cooldownMinimo);
    }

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
