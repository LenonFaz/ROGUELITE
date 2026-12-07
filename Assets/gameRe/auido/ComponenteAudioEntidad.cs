using System;
using System.Collections.Generic;
using UnityEngine;

public class ComponenteAudioEntidad : MonoBehaviour
{
    [Serializable]
    public class ConfiguracionSFX
    {
        [Tooltip("Puedes poner 1 o varios clips; si hay varios, elegirá uno al azar.")]
        public AudioClip[] clips;
        [Range(0f, 1.5f)] public float volumen = 0.9f;
        [Range(0.5f, 1.5f)] public float pitchMin = 0.94f;
        [Range(0.5f, 1.5f)] public float pitchMax = 1.06f;
        [Min(0f), Tooltip("Evita que el sonido sature si se dispara muchas veces seguidas.")]
        public float cooldownEntreSonidos = 0.04f;

        public void Reproducir()
        {
            Sonido.TocarAleatorio(clips, volumen, pitchMin, pitchMax, cooldownEntreSonidos);
        }
    }

    [Serializable]
    public class ConfiguracionLoop
    {
        public AudioClip clip;
        [Range(0f, 1.5f)] public float volumen = 0.75f;
        [Range(0.5f, 1.5f)] public float pitch = 1f;
        [Range(0f, 1f), Tooltip("0 = 2D puro, 1 = 3D con distancia.")]
        public float spatialBlend = 0f;
    }

    [Serializable]
    public class EntradaAtaquePersonalizado
    {
        [Tooltip("Nombre clave para llamarlo desde código, ej: 'Rayo', 'Fase2', 'Espada', 'Grito'")]
        public string nombreClave;
        public ConfiguracionSFX sonido;
    }

    [Header("Estados Generales (Player, Enemigos, Boss)")]
    public ConfiguracionSFX alRecibirDanio = new ConfiguracionSFX();
    public ConfiguracionSFX alMorir = new ConfiguracionSFX();

    [Header("Acciones de Jugador / Movimiento")]
    public ConfiguracionSFX alGolpear = new ConfiguracionSFX();
    public ConfiguracionSFX alHacerDash = new ConfiguracionSFX();
    public ConfiguracionLoop loopPocaVida = new ConfiguracionLoop();

    [Header("Ataques y Fases (Enemigos y Boss)")]
    public ConfiguracionSFX alCargarAtaque = new ConfiguracionSFX();
    public ConfiguracionSFX alLanzarAtaque = new ConfiguracionSFX();
    public ConfiguracionLoop loopAtaqueContinuo = new ConfiguracionLoop();

    [Header("Ataques Extra / Fases de Boss (Por Nombre)")]
    public List<EntradaAtaquePersonalizado> ataquesExtra = new List<EntradaAtaquePersonalizado>();

    private AudioSource fuenteLoopPocaVida;
    private AudioSource fuenteLoopAtaque;

    public void ReproducirDanio() => alRecibirDanio.Reproducir();
    public void ReproducirMuerte() => alMorir.Reproducir();
    public void ReproducirGolpe() => alGolpear.Reproducir();
    public void ReproducirDash() => alHacerDash.Reproducir();
    public void ReproducirCargaAtaque() => alCargarAtaque.Reproducir();
    public void ReproducirLanzamientoAtaque() => alLanzarAtaque.Reproducir();

    public void ReproducirPorNombre(string clave)
    {
        if (string.IsNullOrEmpty(clave)) return;
        for (int i = 0; i < ataquesExtra.Count; i++)
        {
            if (string.Equals(ataquesExtra[i].nombreClave, clave, StringComparison.OrdinalIgnoreCase))
            {
                ataquesExtra[i].sonido.Reproducir();
                return;
            }
        }
    }

    public void ControlarLoopPocaVida(bool activo)
    {
        if (activo)
        {
            if (fuenteLoopPocaVida == null && loopPocaVida.clip != null)
            {
                fuenteLoopPocaVida = Sonido.IniciarLoop(gameObject, loopPocaVida.clip, loopPocaVida.volumen, loopPocaVida.pitch, loopPocaVida.spatialBlend);
            }
        }
        else if (fuenteLoopPocaVida != null)
        {
            Sonido.DetenerLoop(fuenteLoopPocaVida);
            fuenteLoopPocaVida = null;
        }
    }

    public void ControlarLoopAtaque(bool activo)
    {
        if (activo)
        {
            if (fuenteLoopAtaque == null && loopAtaqueContinuo.clip != null)
            {
                fuenteLoopAtaque = Sonido.IniciarLoop(gameObject, loopAtaqueContinuo.clip, loopAtaqueContinuo.volumen, loopAtaqueContinuo.pitch, loopAtaqueContinuo.spatialBlend);
            }
        }
        else if (fuenteLoopAtaque != null)
        {
            Sonido.DetenerLoop(fuenteLoopAtaque);
            fuenteLoopAtaque = null;
        }
    }

    void OnDisable()
    {
        ControlarLoopPocaVida(false);
        ControlarLoopAtaque(false);
    }
}
