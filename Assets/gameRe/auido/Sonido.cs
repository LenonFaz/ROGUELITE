using System.Collections.Generic;
using UnityEngine;

public static class Sonido
{
    private const int CantidadCanales = 12;
    private const string KeyVolumenSFX = "Config_VolumenSFX";
    private const string KeyVolumenMusica = "Config_VolumenMusica";

    private static readonly AudioSource[] canales = new AudioSource[CantidadCanales];
    private static readonly List<AudioSource> loopsActivos = new List<AudioSource>();
    private static int indiceCanalActual;
    private static GameObject contenedorGlobal;
    private static AudioSource fuenteMusica;

    private static readonly Dictionary<AudioClip, float> ultimoTiempoReproduccion = new Dictionary<AudioClip, float>();

    private static float volumenSFX = -1f;
    private static float volumenMusica = -1f;

    public static float VolumenSFX
    {
        get
        {
            if (volumenSFX < 0f) volumenSFX = PlayerPrefs.GetFloat(KeyVolumenSFX, 1f);
            return volumenSFX;
        }
        set
        {
            volumenSFX = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyVolumenSFX, volumenSFX);
            PlayerPrefs.Save();
            ActualizarVolumenLoops();
        }
    }

    public static float VolumenMusica
    {
        get
        {
            if (volumenMusica < 0f) volumenMusica = PlayerPrefs.GetFloat(KeyVolumenMusica, 0.8f);
            return volumenMusica;
        }
        set
        {
            volumenMusica = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyVolumenMusica, volumenMusica);
            PlayerPrefs.Save();
            if (fuenteMusica != null) fuenteMusica.volume = volumenMusica;
        }
    }

    private static void AsegurarContenedor()
    {
        if (contenedorGlobal != null) return;

        contenedorGlobal = new GameObject("ReproductorAudio_Global");
        Object.DontDestroyOnLoad(contenedorGlobal);

        for (int i = 0; i < CantidadCanales; i++)
        {
            AudioSource src = contenedorGlobal.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            canales[i] = src;
        }

        fuenteMusica = contenedorGlobal.AddComponent<AudioSource>();
        fuenteMusica.playOnAwake = false;
        fuenteMusica.loop = true;
        fuenteMusica.spatialBlend = 0f;
        fuenteMusica.volume = VolumenMusica;

        indiceCanalActual = 0;
    }

    private static AudioSource ObtenerCanalLibre()
    {
        AsegurarContenedor();

        for (int i = 0; i < CantidadCanales; i++)
        {
            int idx = (indiceCanalActual + i) % CantidadCanales;
            if (canales[idx] != null && !canales[idx].isPlaying)
            {
                indiceCanalActual = (idx + 1) % CantidadCanales;
                return canales[idx];
            }
        }

        AudioSource elegido = canales[indiceCanalActual];
        indiceCanalActual = (indiceCanalActual + 1) % CantidadCanales;
        return elegido;
    }

    public static void Tocar(AudioClip clip, float volumen = 1f, float pitchMin = 0.94f, float pitchMax = 1.06f, float cooldownMinimo = 0.02f)
    {
        if (clip == null || VolumenSFX <= 0.001f) return;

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
        src.PlayOneShot(clip, Mathf.Clamp01(volumen) * VolumenSFX);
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
        src.volume = Mathf.Clamp01(volumen) * VolumenSFX;
        src.pitch = pitch;
        src.spatialBlend = Mathf.Clamp01(spatialBlend);
        src.Play();

        loopsActivos.Add(src);
        return src;
    }

    public static void DetenerLoop(AudioSource fuenteLoop)
    {
        if (fuenteLoop != null)
        {
            loopsActivos.Remove(fuenteLoop);
            fuenteLoop.Stop();
            Object.Destroy(fuenteLoop);
        }
    }

    private static void ActualizarVolumenLoops()
    {
        for (int i = loopsActivos.Count - 1; i >= 0; i--)
        {
            if (loopsActivos[i] == null)
            {
                loopsActivos.RemoveAt(i);
            }
            else
            {
                loopsActivos[i].volume = VolumenSFX;
            }
        }
    }

    public static void ReproducirMusica(AudioClip clip, bool reiniciarSiEsLaMisma = false)
    {
        if (clip == null) return;
        AsegurarContenedor();

        if (!reiniciarSiEsLaMisma && fuenteMusica.clip == clip && fuenteMusica.isPlaying) return;

        fuenteMusica.clip = clip;
        fuenteMusica.volume = VolumenMusica;
        fuenteMusica.Play();
    }

    public static void DetenerMusica()
    {
        if (fuenteMusica != null) fuenteMusica.Stop();
    }

    public static void RegistrarFuenteMusicaExterna(AudioSource fuenteExterna)
    {
        if (fuenteExterna == null) return;
        fuenteMusica = fuenteExterna;
        fuenteMusica.volume = VolumenMusica;
    }
}
