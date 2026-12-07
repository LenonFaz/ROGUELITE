using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;

public class Vida : MonoBehaviour
{
    [Header("Configuración de Vida")]
    [SerializeField, Min(1)] private int vidaMaxima = 5;
    [SerializeField] private bool esJugador;
    [SerializeField, Min(0f)] private float tiempoInvulnerabilidadDanio = 0.6f;
    [SerializeField, Min(0f)] private float retrasoDestruccionAlMorir;
    [SerializeField] private bool conservarObjetoAlMorir;

    [Header("Destello Blanco al Golpear")]
    [SerializeField] private Color colorDestelloGolpe = Color.white;
    [SerializeField, Min(0.02f)] private float duracionDestelloEnemigo = 0.5f;
    [SerializeField, Min(0.02f)] private float duracionDestelloJugador = 0.09f;

    [Header("Chorro de Sangre (Enemigos)")]
    [SerializeField] private Color colorSangre = new Color(0.78f, 0.06f, 0.1f, 1f);
    [SerializeField, Min(1)] private int cantidadParticulasGolpe = 14;
    [SerializeField, Min(1)] private int cantidadParticulasMuerte = 24;
    [SerializeField, Min(0.2f)] private float fuerzaChorroSangre = 1f;

    [Header("Audio")]
    [SerializeField] private ComponenteAudioEntidad audioEntidad;

    [Header("Eventos")]
    public UnityEvent AlRecibirDanio;
    public UnityEvent AlMorir;

    private int vidaActual;
    private ImpactoJugador impactoVisual;
    private DeformacionImpacto deformacion;
    private SpriteRenderer spriteRenderer;
    private Material materialOriginalSprite;
    private Color colorOriginalSprite = Color.white;
    private Vector2 ultimaDireccionImpacto;
    private Coroutine rutinaInvulnerable;
    private Coroutine rutinaDestello;

    private static Material materialDestelloBlanco;

    public bool EsInvulnerable { get; private set; }
    public int VidaActual => vidaActual;
    public int VidaMaxima => vidaMaxima;
    public float PorcentajeVida => vidaMaxima > 0 ? Mathf.Clamp01((float)vidaActual / vidaMaxima) : 0f;

    void Awake()
    {
        vidaActual = vidaMaxima;
        EsInvulnerable = false;
        TryGetComponent(out impactoVisual);
        if (!audioEntidad) TryGetComponent(out audioEntidad);
        deformacion = GetComponentInChildren<DeformacionImpacto>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            materialOriginalSprite = spriteRenderer.sharedMaterial;
            colorOriginalSprite = spriteRenderer.color;
        }

        AsegurarMaterialDestello();

        if (esJugador)
        {
            conservarObjetoAlMorir = true;
        }
        else
        {
            if (!TryGetComponent(out ShadowCaster2D sombra))
            {
                sombra = gameObject.AddComponent<ShadowCaster2D>();
            }
            sombra.castsShadows = true;
            sombra.selfShadows = false;
        }
    }

    private static void AsegurarMaterialDestello()
    {
        if (materialDestelloBlanco != null) return;
        Shader shaderSolido = Shader.Find("GUI/Text Shader");
        if (shaderSolido != null)
        {
            materialDestelloBlanco = new Material(shaderSolido);
        }
    }

    public void EstablecerRetrasoDestruccion(float segundos)
    {
        retrasoDestruccionAlMorir = Mathf.Max(0f, segundos);
    }

    public void EstablecerConservarAlMorir(bool conservar)
    {
        conservarObjetoAlMorir = conservar;
    }

    public void RecibirDanio(int cantidad)
    {
        Vector2 dirCalculada = Vector2.zero;
        if (!esJugador && Jugador.Instancia != null)
        {
            dirCalculada = ((Vector2)transform.position - (Vector2)Jugador.Instancia.transform.position).normalized;
        }
        RecibirDanio(cantidad, dirCalculada);
    }

    public void RecibirDanio(int cantidad, Vector2 direccionImpacto)
    {
        if (vidaActual <= 0 || EsInvulnerable) return;

        ultimaDireccionImpacto = direccionImpacto.sqrMagnitude > 0.001f ? direccionImpacto.normalized : Vector2.up;
        vidaActual = Mathf.Max(0, vidaActual - cantidad);
        AlRecibirDanio?.Invoke();

        if (audioEntidad != null)
        {
            audioEntidad.ReproducirDanio();
        }

        if (!esJugador && deformacion != null)
        {
            deformacion.DeformarPorGolpe();
        }

        if (GestorLuz.Instancia != null)
        {
            if (esJugador) GestorLuz.Instancia.RegistrarDanioAlJugador();
            else GestorLuz.Instancia.RegistrarGolpeAEnemigo();
        }

        if (vidaActual <= 0)
        {
            Morir();
            return;
        }

        if (GestorGameFeel.Instancia != null)
        {
            if (esJugador)
            {
                GestorGameFeel.Instancia.RegistrarGolpeAlJugador();
            }
            else
            {
                GestorGameFeel.Instancia.GenerarChorroSangre(
                    transform.position,
                    ultimaDireccionImpacto,
                    colorSangre,
                    cantidadParticulasGolpe,
                    fuerzaChorroSangre
                );
            }
        }

        if (esJugador)
        {
            if (tiempoInvulnerabilidadDanio > 0f)
            {
                ActivarInvulnerabilidad(tiempoInvulnerabilidadDanio);
                if (impactoVisual != null) impactoVisual.EjecutarImpacto(tiempoInvulnerabilidadDanio);
            }

            if (spriteRenderer != null && gameObject.activeInHierarchy)
            {
                if (rutinaDestello != null) StopCoroutine(rutinaDestello);
                rutinaDestello = StartCoroutine(RutinaDestelloSprite(duracionDestelloJugador));
            }
        }
        else if (spriteRenderer != null && gameObject.activeInHierarchy)
        {
            if (rutinaDestello != null) StopCoroutine(rutinaDestello);
            rutinaDestello = StartCoroutine(RutinaDestelloSprite(duracionDestelloEnemigo));
        }
        else if (impactoVisual != null)
        {
            impactoVisual.EjecutarImpacto();
        }
    }

    private IEnumerator RutinaDestelloSprite(float duracion)
    {
        if (materialDestelloBlanco != null)
        {
            spriteRenderer.sharedMaterial = materialDestelloBlanco;
        }
        spriteRenderer.color = colorDestelloGolpe;

        yield return new WaitForSeconds(duracion);

        if (spriteRenderer != null)
        {
            if (materialOriginalSprite != null) spriteRenderer.sharedMaterial = materialOriginalSprite;
            spriteRenderer.color = colorOriginalSprite;
        }
        rutinaDestello = null;
    }

    public void ForzarMuerte()
    {
        if (vidaActual <= 0) return;
        EsInvulnerable = false;
        vidaActual = 0;
        AlRecibirDanio?.Invoke();
        Morir();
    }

    public void Curar(int cantidad)
    {
        if (vidaActual <= 0) return;
        vidaActual = Mathf.Clamp(vidaActual + cantidad, 0, vidaMaxima);
    }

    public void ActivarInvulnerabilidad(float duracion)
    {
        if (!gameObject.activeInHierarchy || duracion <= 0f) return;
        if (rutinaInvulnerable != null) StopCoroutine(rutinaInvulnerable);
        rutinaInvulnerable = StartCoroutine(RutinaInvulnerabilidad(duracion));
    }

    private IEnumerator RutinaInvulnerabilidad(float duracion)
    {
        EsInvulnerable = true;
        yield return new WaitForSeconds(duracion);
        EsInvulnerable = false;
        rutinaInvulnerable = null;
    }

    private void Morir()
    {
        if (audioEntidad != null)
        {
            audioEntidad.ReproducirMuerte();
        }

        AlMorir?.Invoke();

        if (!esJugador)
        {
            if (GestorLuz.Instancia != null)
            {
                GestorLuz.Instancia.RegistrarMuerteDeEnemigo();
            }

            if (GestorGameFeel.Instancia != null)
            {
                Vector2 dirMuerte = ultimaDireccionImpacto.sqrMagnitude > 0.001f
                    ? ultimaDireccionImpacto
                    : (Jugador.Instancia != null
                        ? ((Vector2)transform.position - (Vector2)Jugador.Instancia.transform.position).normalized
                        : Vector2.up);

                GestorGameFeel.Instancia.GenerarChorroSangre(
                    transform.position,
                    dirMuerte,
                    colorSangre,
                    cantidadParticulasMuerte,
                    fuerzaChorroSangre * 1.25f
                );
            }
        }

        if (conservarObjetoAlMorir)
        {
            if (TryGetComponent(out Collider2D col)) col.enabled = false;
            if (TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;
            return;
        }

        if (retrasoDestruccionAlMorir > 0f)
        {
            if (TryGetComponent(out Collider2D col)) col.enabled = false;
            if (TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;
            Destroy(gameObject, retrasoDestruccionAlMorir);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDisable()
    {
        EsInvulnerable = false;
        rutinaInvulnerable = null;
        if (spriteRenderer != null)
        {
            if (materialOriginalSprite != null) spriteRenderer.sharedMaterial = materialOriginalSprite;
            spriteRenderer.color = colorOriginalSprite;
        }
        rutinaDestello = null;
    }
}
