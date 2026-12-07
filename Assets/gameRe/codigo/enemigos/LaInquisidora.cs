using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Vida))]
public class LaInquisidora : MonoBehaviour, IRangoDeteccion
{
    [Serializable]
    public class LineaDialogoJefe
    {
        public string nombreHablante;
        public Sprite ilustracionHablante;
        public bool voltearIlustracionX;
        public Vector2 offsetIlustracion;
        [TextArea(2, 4)] public string texto;
    }

    [Header("Referencias Principales")]
    [SerializeField] private Transform player;
    [SerializeField] private Bullet prefabBullet;
    [SerializeField] private Transform puntoDisparo;
    [SerializeField] private LayerMask capaJugador;
    [SerializeField] private Sala salaJefe;
    [SerializeField] private Collider2D limitesArena;
    [SerializeField, Min(8)] private int pixelesPorUnidad = 32;
    [SerializeField, Min(0.1f)] private float tiempoAvisoAntesAtaque = 0.45f;
    [SerializeField] private Color colorDestelloJefe = new Color(1f, 0.15f, 0.35f, 0.95f);

    [Header("Audio Configurable")]
    [SerializeField] private ComponenteAudioEntidad audioEntidad;

    [Header("Cinemática y Diálogo de Inicio")]
    [SerializeField] private bool esperarTriggerDialogoInicial = true;
    [SerializeField] private LineaDialogoJefe[] dialogosInicio = new LineaDialogoJefe[]
    {
        new LineaDialogoJefe { nombreHablante = "La Inquisidora", texto = "..." },
        new LineaDialogoJefe { nombreHablante = "Protagonista", texto = "..." }
    };

    [Header("Movimiento, Dash y Estela Residual")]
    [SerializeField] private bool inmuneAEmpujeSiempre = false;
    [SerializeField, Min(0f)] private float velocidadBase = 3.2f;
    [SerializeField, Min(0f)] private float aceleracion = 20f;
    [SerializeField, Min(0f)] private float desaceleracion = 25f;
    [SerializeField, Min(0f)] private float rangoDeteccion = 16f;
    [SerializeField, Min(0f)] private float velocidadDash = 14f;
    [SerializeField, Min(0f)] private float duracionDash = 0.22f;
    [SerializeField, Min(0f)] private float cdDash = 3.2f;
    [SerializeField, Min(0.01f)] private float intervaloEstelaDash = 0.03f;
    [SerializeField, Min(0.05f)] private float duracionEstelaDash = 0.22f;
    [SerializeField] private Color colorEstelaDash = new Color(0.85f, 0.15f, 0.35f, 0.65f);
    [SerializeField, Min(0f)] private float pausaEntreAtaques = 1.05f;

    [Header("Fase 1: 1. Melee Grande (Con Indicador Pixel)")]
    [SerializeField, Min(0f)] private float distAcercamientoMelee = 2.2f;
    [SerializeField, Min(0.1f)] private float tiempoQuietoAntesMelee = 0.5f;
    [SerializeField] private Vector2 tamHitboxMeleeGrande = new Vector2(3.2f, 2.6f);
    [SerializeField, Min(0f)] private float offsetMeleeGrande = 1.6f;
    [SerializeField, Min(1)] private int danioMeleeGrande = 2;
    [SerializeField, Min(0f)] private float empujeMeleeGrande = 10f;

    [Header("Fase 1: 2. Oleadas Radiales ZigZag")]
    [SerializeField, Min(1)] private int cantidadOleadasZigZag = 3;
    [SerializeField, Min(3)] private int balasPorOleadaZigZag = 12;
    [SerializeField, Min(0.05f)] private float intervaloOleadasZigZag = 0.45f;
    [SerializeField, Min(0f)] private float velBalaZigZag = 6.5f;
    [SerializeField, Min(0f)] private float frecuenciaZigZag = 10f;
    [SerializeField, Min(0f)] private float amplitudZigZag = 4.2f;

    [Header("Fase 1: 3. Metralleta en Barrido")]
    [SerializeField, Min(1)] private int cantidadBalasMetralleta = 28;
    [SerializeField, Min(0.01f)] private float cadenciaMetralleta = 0.055f;
    [SerializeField, Min(0f)] private float arcoBarridoGrados = 32f;
    [SerializeField, Min(0f)] private float anguloImprecision = 6f;
    [SerializeField, Min(0f)] private float velBalaMetralleta = 10.5f;

    [Header("Fase 1: 4. Super Ataque Melee Largo (Carril Pixel)")]
    [SerializeField, Min(0f)] private float velMovimientoLento = 0.85f;
    [SerializeField, Min(0.2f)] private float tiempoCargaSuperMelee = 1.15f;
    [SerializeField] private Vector2 tamHitboxSuperMelee = new Vector2(8f, 1.25f);
    [SerializeField, Min(0f)] private float offsetSuperMelee = 4f;
    [SerializeField, Min(1)] private int danioSuperMelee = 2;
    [SerializeField, Min(0f)] private float empujeSuperMelee = 13f;
    [SerializeField] private Color colorAvisoPixel = new Color(1f, 0.2f, 0.25f, 0.85f);
    [SerializeField] private Color colorImpactoPixel = new Color(1f, 0.95f, 0.8f, 1f);

    [Header("Fase 2: Transición y Columnas (Tilemap)")]
    [SerializeField] private Tilemap tilemapColumnas;
    [SerializeField] private bool desactivarTilemapCompleto = true;
    [SerializeField] private GameObject[] columnasSala;
    [SerializeField] private GameObject prefabEfectoDestruccionColumna;

    [Header("Fase 2: 1. Invocación de 3 Ghouls (Izq, Der, Abajo)")]
    [SerializeField] private GameObject prefabGhoul;
    [SerializeField] private LayerMask capasObstaculosSpawn;
    [SerializeField, Min(0.2f)] private float radioValidacionSpawn = 0.45f;
    [SerializeField, Min(0.5f)] private float distanciaSpawnGhoul = 2.2f;
    [SerializeField, Min(0.1f)] private float tiempoAparicionGhouls = 0.6f;
    [SerializeField, Min(0.5f)] private float duracionInvulnerableInvocacion = 4f;
    [SerializeField] private Color colorInvulnerable = new Color(0.06f, 0.06f, 0.08f, 1f);
    [SerializeField] private Color colorBordeInvulnerable = Color.white;
    [SerializeField, Range(1.02f, 1.25f)] private float escalaBordeInvulnerable = 1.09f;
    [SerializeField, Min(0.5f)] private float velocidadParpadeoBorde = 5f;

    [Header("Fase 2: 2. Patrones Touhou")]
    [SerializeField, Min(1)] private int oleadasTouhou = 16;
    [SerializeField, Min(3)] private int brazosTouhou = 6;
    [SerializeField, Min(0.02f)] private float intervaloTouhou = 0.12f;
    [SerializeField, Min(0f)] private float velBalaTouhou = 6f;

    [Header("Fase 2: 3. Cuadrícula de Láseres (Independiente)")]
    [SerializeField, Min(1)] private int lineasVerticales = 4;
    [SerializeField, Min(1)] private int lineasHorizontales = 3;
    [SerializeField, Min(2f)] private float tamanoArenaFallback = 12f;
    [SerializeField, Min(0.1f)] private float tiempoCasteoCuadricula = 0.45f;
    [SerializeField, Min(0.1f)] private float tiempoAvisoCuadricula = 1.15f;
    [SerializeField, Min(0.1f)] private float duracionCuadricula = 0.65f;
    [SerializeField, Min(1)] private int grosorLaserCuadriculaPx = 14;
    [SerializeField, Min(1)] private int danioLaserCuadricula = 1;

    [Header("UI de Diálogo, Derrota y Portal")]
    [SerializeField, Min(0.2f)] private float esperaAntesDeDialogoFinal = 1.4f;
    [SerializeField] private GameObject panelDialogoUI;
    [SerializeField] private Image imagenRetratoUI;
    [SerializeField] private TMP_Text textoNombreUI;
    [SerializeField] private TMP_Text textoContenidoUI;
    [SerializeField] private GameObject iconoContinuarEspacioUI;
    [SerializeField] private bool mostrarIconoSoloAlTerminarLinea = false;
    [SerializeField, Min(0.005f)] private float tiempoPorLetra = 0.03f;
    [SerializeField] private LineaDialogoJefe[] dialogosDerrota = new LineaDialogoJefe[]
    {
        new LineaDialogoJefe { nombreHablante = "La Inquisidora", texto = "..." },
        new LineaDialogoJefe { nombreHablante = "Protagonista", texto = "..." }
    };
    [SerializeField] private PortalSalida portalSalida;

    [Header("Audio de Diálogo")]
    [SerializeField] private AudioClip[] clipsTextoDialogo;
    [SerializeField] private AudioClip clipAvanzarDialogo;
    [SerializeField, Min(1)] private int cadaCuantasLetrasSonido = 2;
    [SerializeField, Range(0f, 1f)] private float volumenTextoDialogo = 0.55f;
    [SerializeField, Range(0.5f, 1.5f)] private float pitchMinTexto = 0.94f;
    [SerializeField, Range(0.5f, 1.5f)] private float pitchMaxTexto = 1.08f;

    [Header("Animaciones")]
    [SerializeField] private Animator anim;
    [SerializeField] private AnimationClip aIdle;
    [SerializeField] private AnimationClip aCaminarAbajo;
    [SerializeField] private AnimationClip aCaminarArriba;
    [SerializeField] private AnimationClip aPrepararMeleeGrande;
    [SerializeField] private AnimationClip aLanzarMeleeGrande;
    [SerializeField] private AnimationClip aPrepararRadialZigZag;
    [SerializeField] private AnimationClip aLanzarMetralleta;
    [SerializeField] private AnimationClip aCargarMeleeLargo;
    [SerializeField] private AnimationClip aLanzarMeleeLargo;
    [SerializeField] private AnimationClip aModoInvulnerable;
    [SerializeField] private AnimationClip aLanzarPatronesTouhou;
    [SerializeField] private AnimationClip aLanzarCuadriculaLaser;
    [SerializeField] private AnimationClip aVencida;

    public float RangoDeteccion => esperarTriggerDialogoInicial && !peleaIniciada ? 0f : rangoDeteccion;

    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private Collider2D miCol;
    private Vida vida;
    private Empuje empuje;
    private IndicadorAtaque indicador;

    private GameObject objBordeInvulnerable;
    private SpriteRenderer srBordeInvulnerable;

    private Vector2 posBaseRetratoUI;
    private bool posBaseRetratoGuardada;

    private bool peleaIniciada;
    private bool introEnCurso;
    private bool barraJefeActivada;
    private bool enFase2;
    private bool ejecutandoAccion;
    private bool invocandoActualmente;
    private bool cuadriculaEnCurso;
    private bool dasheando;
    private bool vencida;
    private float timerCdDash;
    private float timerPausaAtaque;
    private Vector2 velObjetivo;
    private Vector2 dirDash;
    private Color colorBase;
    private string animActual;
    private int ultimoAtaqueF1 = -1;
    private int ultimoAtaqueF2 = -1;

    private readonly List<Vida> enemigosInvocados = new List<Vida>();

    private GameObject objLienzo;
    private SpriteRenderer srLienzo;
    private Texture2D texLienzo;
    private Color32[] bufferLimpio;
    private Color32[] bufferTrabajo;

    private GameObject objLienzoCuadricula;
    private SpriteRenderer srLienzoCuadricula;
    private Texture2D texLienzoCuadricula;
    private Color32[] bufferTrabajoCuadricula;

    private int anchoTex;
    private int altoTex;
    private Vector2 esquinaMinLienzo;
    private static Material materialPixelCompartido;

    void Awake()
    {
        TryGetComponent(out rb);
        TryGetComponent(out sprite);
        TryGetComponent(out miCol);
        TryGetComponent(out vida);
        TryGetComponent(out empuje);
        if (!TryGetComponent(out indicador)) indicador = gameObject.AddComponent<IndicadorAtaque>();
        if (!audioEntidad) TryGetComponent(out audioEntidad);
        if (!anim) TryGetComponent(out anim);

        indicador.ConfigurarColorAviso(colorDestelloJefe);

        if (TryGetComponent(out Aturdido aturdidoComp))
        {
            aturdidoComp.enabled = false;
        }

        if (empuje != null)
        {
            empuje.InmuneAEmpuje = inmuneAEmpujeSiempre;
        }

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        colorBase = sprite.color;
        vida.EstablecerConservarAlMorir(true);

        CrearSpriteBordeInvulnerable();

        if (imagenRetratoUI != null)
        {
            posBaseRetratoUI = imagenRetratoUI.rectTransform.anchoredPosition;
            posBaseRetratoGuardada = true;
            imagenRetratoUI.gameObject.SetActive(false);
        }

        if (iconoContinuarEspacioUI != null) iconoContinuarEspacioUI.SetActive(false);
        if (panelDialogoUI != null) panelDialogoUI.SetActive(false);

        peleaIniciada = !esperarTriggerDialogoInicial;
    }

    private void CrearSpriteBordeInvulnerable()
    {
        if (sprite == null) return;

        objBordeInvulnerable = new GameObject("BordeInvulnerableInquisidora");
        objBordeInvulnerable.transform.SetParent(sprite.transform, false);
        objBordeInvulnerable.transform.localPosition = Vector3.zero;
        objBordeInvulnerable.transform.localRotation = Quaternion.identity;
        objBordeInvulnerable.transform.localScale = Vector3.one * escalaBordeInvulnerable;

        srBordeInvulnerable = objBordeInvulnerable.AddComponent<SpriteRenderer>();
        srBordeInvulnerable.sortingLayerID = sprite.sortingLayerID;
        srBordeInvulnerable.sortingOrder = sprite.sortingOrder - 1;
        srBordeInvulnerable.color = colorBordeInvulnerable;

        // Usar shader GUI/Text o Sprites/Default que permita teñir completamente la silueta en blanco sólido
        Shader shaderSilueta = Shader.Find("GUI/Text Shader") ?? Shader.Find("Sprites/Default");
        if (shaderSilueta != null)
        {
            srBordeInvulnerable.material = new Material(shaderSilueta);
        }

        objBordeInvulnerable.SetActive(false);
    }

    void Start()
    {
        if (!player)
        {
            if (Jugador.Instancia != null) player = Jugador.Instancia.transform;
            else
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p) player = p.transform;
            }
        }

        if (player && miCol && player.TryGetComponent(out Collider2D colP))
        {
            Physics2D.IgnoreCollision(miCol, colP, true);
        }

        InicializarLienzosPixelArena();

        vida.AlRecibirDanio.AddListener(VerificarCambioDeFase);
        vida.AlMorir.AddListener(EjecutarDerrota);
        timerCdDash = cdDash;
        timerPausaAtaque = 1f;
        ReproducirAnimIdleOMovimiento(Vector2.zero);
    }

    private void TocarAudioJefe(string clave)
    {
        if (audioEntidad != null) audioEntidad.ReproducirPorNombre(clave);
    }

    public void IniciarSecuenciaIntro()
    {
        if (peleaIniciada || introEnCurso || vencida) return;
        if (!enabled) enabled = true;
        StartCoroutine(RutinaIntroYDialogo());
    }

    private IEnumerator RutinaIntroYDialogo()
    {
        introEnCurso = true;
        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        ReproducirAnimIdleOMovimiento(Vector2.zero);

        BloquearControlesJugadorParaDialogo(true);

        yield return StartCoroutine(ReproducirLineasDialogo(dialogosInicio));

        BloquearControlesJugadorParaDialogo(false);

        introEnCurso = false;
        peleaIniciada = true;
        timerPausaAtaque = 0.6f;

        if (GestorLuz.Instancia != null)
        {
            GestorLuz.Instancia.EstablecerPlegariaActiva(true);
        }

        ActivarBarraDeVida();
    }

    private void BloquearControlesJugadorParaDialogo(bool bloquear)
    {
        Jugador jug = Jugador.Instancia;
        if (jug == null) return;

        AtaqueJugador atkJug = jug.GetComponent<AtaqueJugador>();
        PlayerInput pInput = jug.GetComponent<PlayerInput>();

        if (bloquear)
        {
            if (pInput != null) pInput.DeactivateInput();
            if (atkJug != null) atkJug.EstablecerBloqueoExterno(true);
            jug.EstablecerEstadoEncadenado(true, null, null);
        }
        else
        {
            jug.EstablecerEstadoEncadenado(false, null, null);
            if (atkJug != null) atkJug.EstablecerBloqueoExterno(false);
            if (pInput != null) pInput.ActivateInput();
        }
    }

    private void ActivarBarraDeVida()
    {
        if (barraJefeActivada) return;
        barraJefeActivada = true;
        if (UIBarraJefe.Instancia != null)
        {
            UIBarraJefe.Instancia.VincularJefe(vida);
        }
    }

    private void InicializarLienzosPixelArena()
    {
        if (materialPixelCompartido == null)
        {
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s != null) materialPixelCompartido = new Material(s);
        }

        Bounds b = ObtenerBoundsArena();
        int ppu = Mathf.Max(8, pixelesPorUnidad);
        int wUnidades = Mathf.CeilToInt(b.size.x) + 6;
        int hUnidades = Mathf.CeilToInt(b.size.y) + 6;

        anchoTex = wUnidades * ppu;
        altoTex = hUnidades * ppu;

        float cx = Mathf.Round(b.center.x * ppu) / ppu;
        float cy = Mathf.Round(b.center.y * ppu) / ppu;
        esquinaMinLienzo = new Vector2(cx - wUnidades * 0.5f, cy - hUnidades * 0.5f);

        bufferLimpio = new Color32[anchoTex * altoTex];
        bufferTrabajo = new Color32[anchoTex * altoTex];
        bufferTrabajoCuadricula = new Color32[anchoTex * altoTex];

        CrearLienzoIndividual(ref objLienzo, ref srLienzo, ref texLienzo, "LienzoPixelInquisidora", cx, cy, ppu, -1);
        CrearLienzoIndividual(ref objLienzoCuadricula, ref srLienzoCuadricula, ref texLienzoCuadricula, "LienzoPixelCuadricula", cx, cy, ppu, -2);
    }

    private void CrearLienzoIndividual(ref GameObject obj, ref SpriteRenderer sr, ref Texture2D tex, string nombre, float cx, float cy, int ppu, int offsetOrden)
    {
        if (tex != null) Destroy(tex);
        tex = new Texture2D(anchoTex, altoTex, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(bufferLimpio);
        tex.Apply(false);

        if (obj == null)
        {
            obj = new GameObject(nombre);
            sr = obj.AddComponent<SpriteRenderer>();
            if (materialPixelCompartido != null) sr.sharedMaterial = materialPixelCompartido;
        }

        obj.transform.position = new Vector3(cx, cy, 0f);
        if (sprite != null)
        {
            sr.sortingLayerID = sprite.sortingLayerID;
            sr.sortingOrder = sprite.sortingOrder + offsetOrden;
        }
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, anchoTex, altoTex), new Vector2(0.5f, 0.5f), ppu);
        sr.enabled = false;
    }

    private void LimpiarYApagarLienzoPrincipal()
    {
        if (srLienzo != null) srLienzo.enabled = false;
    }

    private void LimpiarYApagarLienzoCuadricula()
    {
        cuadriculaEnCurso = false;
        if (srLienzoCuadricula != null) srLienzoCuadricula.enabled = false;
    }

    void Update()
    {
        if (vencida || !player || !peleaIniciada || introEnCurso)
        {
            ActualizarVisualInvulnerabilidad(false);
            return;
        }

        bool esInvul = invocandoActualmente || vida.EsInvulnerable;
        ActualizarVisualInvulnerabilidad(esInvul);

        timerCdDash -= Time.deltaTime;
        if (!ejecutandoAccion) timerPausaAtaque -= Time.deltaTime;

        if (!dasheando && Mathf.Abs(player.position.x - transform.position.x) > 0.1f)
        {
            sprite.flipX = player.position.x < transform.position.x;
        }

        float dist = Vector2.Distance(transform.position, player.position);
        if (dist > rangoDeteccion && !ejecutandoAccion)
        {
            velObjetivo = Vector2.zero;
            ReproducirAnimIdleOMovimiento(Vector2.zero);
            return;
        }

        ActivarBarraDeVida();

        if (ejecutandoAccion) return;

        if (timerCdDash <= 0f)
        {
            StartCoroutine(RutinaDash());
            return;
        }

        if (timerPausaAtaque <= 0f)
        {
            ElegirSiguienteAtaque();
        }
        else
        {
            Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
            velObjetivo = dist > 3.5f ? dir * velocidadBase : Vector2.zero;
            ReproducirAnimIdleOMovimiento(velObjetivo);
        }
    }

    void LateUpdate()
    {
        // Asegurar en LateUpdate que la animación y el sprite del borde no sean pisados por transiciones del Animator
        if (invocandoActualmente && anim != null && aModoInvulnerable != null && !vencida)
        {
            AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
            if (!st.IsName(aModoInvulnerable.name))
            {
                anim.CrossFadeInFixedTime(aModoInvulnerable.name, 0f, 0, 0f);
            }
        }

        if (objBordeInvulnerable != null && objBordeInvulnerable.activeSelf && srBordeInvulnerable != null && sprite != null)
        {
            srBordeInvulnerable.sprite = sprite.sprite;
            srBordeInvulnerable.flipX = sprite.flipX;
            srBordeInvulnerable.flipY = sprite.flipY;
            srBordeInvulnerable.sortingLayerID = sprite.sortingLayerID;
            srBordeInvulnerable.sortingOrder = sprite.sortingOrder - 1;
            objBordeInvulnerable.transform.localScale = Vector3.one * escalaBordeInvulnerable;
        }
    }

    private void ActualizarVisualInvulnerabilidad(bool activo)
    {
        if (activo)
        {
            if (sprite != null && sprite.color != colorInvulnerable)
            {
                sprite.color = colorInvulnerable;
            }

            if (objBordeInvulnerable != null && srBordeInvulnerable != null)
            {
                if (!objBordeInvulnerable.activeSelf) objBordeInvulnerable.SetActive(true);

                // Parpadeo suave y pausado solo en el contorno exterior (sin tapar el sprite)
                float onda = (Mathf.Sin(Time.time * velocidadParpadeoBorde * Mathf.PI) + 1f) * 0.5f;
                Color colBorde = colorBordeInvulnerable;
                colBorde.a = Mathf.Lerp(0.15f, colorBordeInvulnerable.a, onda);
                srBordeInvulnerable.color = colBorde;
            }
        }
        else
        {
            if (objBordeInvulnerable != null && objBordeInvulnerable.activeSelf)
            {
                objBordeInvulnerable.SetActive(false);
            }
        }
    }

    void FixedUpdate()
    {
        if (vencida || !peleaIniciada || introEnCurso)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if ((invocandoActualmente || vida.EsInvulnerable) && empuje != null && empuje.EstaEmpujado)
        {
            empuje.CancelarEmpuje();
        }

        if (!inmuneAEmpujeSiempre && !invocandoActualmente && !vida.EsInvulnerable && !ejecutandoAccion && empuje != null && empuje.EstaEmpujado)
        {
            return;
        }

        if (dasheando)
        {
            rb.linearVelocity = dirDash * velocidadDash;
            return;
        }

        float tasa = velObjetivo.sqrMagnitude > 0.01f ? aceleracion : desaceleracion;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, velObjetivo, tasa * Time.fixedDeltaTime);
    }

    private void VerificarCambioDeFase()
    {
        if (!peleaIniciada && !introEnCurso)
        {
            peleaIniciada = true;
            ActivarBarraDeVida();
        }

        if (enFase2 || vencida || vida.VidaActual <= 0) return;

        if (vida.VidaActual <= vida.VidaMaxima * 0.5f)
        {
            enFase2 = true;
            TocarAudioJefe("CambioFase2");
            StopAllCoroutines();
            indicador.CancelarAviso();
            LimpiarYApagarLienzoPrincipal();
            LimpiarYApagarLienzoCuadricula();
            dasheando = false;
            invocandoActualmente = false;
            ActualizarVisualInvulnerabilidad(false);
            sprite.color = colorBase;
            StartCoroutine(RutinaTransicionFase2());
        }
    }

    private void ElegirSiguienteAtaque()
    {
        if (!enFase2)
        {
            int atk = ObtenerIndiceAleatorio(4, ref ultimoAtaqueF1);
            EjecutarAtaqueFase1(atk);
        }
        else
        {
            LimpiarEnemigosMuertos();
            int atk = ObtenerIndiceAleatorio(4, ref ultimoAtaqueF2);

            if (atk == 0 && enemigosInvocados.Count >= 3)
            {
                atk = Random.Range(1, 4);
            }

            if (atk == 3 && cuadriculaEnCurso)
            {
                atk = Random.Range(1, 3);
            }

            switch (atk)
            {
                case 0:
                    StartCoroutine(RutinaInvocarTresGhouls());
                    break;
                case 1:
                    EjecutarAtaqueFase1(Random.Range(0, 4));
                    break;
                case 2:
                    StartCoroutine(RutinaPatronesTouhou());
                    break;
                case 3:
                    StartCoroutine(RutinaCuadriculaLaser());
                    break;
            }
        }
    }

    private void EjecutarAtaqueFase1(int indice)
    {
        switch (indice)
        {
            case 0:
                StartCoroutine(RutinaMeleeGrande());
                break;
            case 1:
                StartCoroutine(RutinaRadialZigZag());
                break;
            case 2:
                StartCoroutine(RutinaMetralleta());
                break;
            case 3:
                StartCoroutine(RutinaSuperMeleeLargo());
                break;
        }
    }

    private int ObtenerIndiceAleatorio(int total, ref int ultimo)
    {
        int nuevo = Random.Range(0, total);
        if (nuevo == ultimo) nuevo = (nuevo + 1) % total;
        ultimo = nuevo;
        return nuevo;
    }

    private void MostrarDestelloJefe(float duracion)
    {
        if (indicador != null)
        {
            indicador.MostrarAviso(duracion, colorDestelloJefe);
        }
    }

    private IEnumerator RutinaDash()
    {
        ejecutandoAccion = true;
        dasheando = true;
        timerCdDash = cdDash;

        if (audioEntidad != null) audioEntidad.ReproducirDash();

        Vector2 haciaJugador = ((Vector2)player.position - (Vector2)transform.position).normalized;
        Vector2 perpendicular = new Vector2(-haciaJugador.y, haciaJugador.x) * (Random.value > 0.5f ? 1f : -1f);
        dirDash = (haciaJugador * 0.6f + perpendicular * 0.4f).normalized;

        if (Mathf.Abs(dirDash.x) > 0.1f) sprite.flipX = dirDash.x < 0f;
        ReproducirAnimIdleOMovimiento(dirDash);

        float t = duracionDash;
        float timerEstela = 0f;
        CrearEstelaDash();

        while (t > 0f && !vencida)
        {
            float dt = Time.deltaTime;
            t -= dt;
            timerEstela += dt;

            if (timerEstela >= intervaloEstelaDash)
            {
                timerEstela = 0f;
                CrearEstelaDash();
            }

            yield return null;
        }

        dasheando = false;
        velObjetivo = Vector2.zero;
        ejecutandoAccion = false;
    }

    private void CrearEstelaDash()
    {
        if (sprite == null || sprite.sprite == null) return;

        GameObject fantasma = new GameObject("EstelaDashInquisidora");
        fantasma.transform.position = sprite.transform.position;
        fantasma.transform.rotation = sprite.transform.rotation;
        fantasma.transform.localScale = sprite.transform.lossyScale;

        SpriteRenderer srFantasma = fantasma.AddComponent<SpriteRenderer>();
        srFantasma.sprite = sprite.sprite;
        srFantasma.flipX = sprite.flipX;
        srFantasma.flipY = sprite.flipY;
        srFantasma.sortingLayerID = sprite.sortingLayerID;
        srFantasma.sortingOrder = sprite.sortingOrder - 2;
        srFantasma.sharedMaterial = sprite.sharedMaterial;
        srFantasma.color = colorEstelaDash;

        StartCoroutine(RutinaDesvanecerEstela(fantasma, srFantasma));
    }

    private IEnumerator RutinaDesvanecerEstela(GameObject obj, SpriteRenderer sr)
    {
        float t = 0f;
        float dur = Mathf.Max(0.05f, duracionEstelaDash);
        Color colInicial = colorEstelaDash;

        while (t < dur && obj != null && sr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            Color c = colInicial;
            c.a = Mathf.Lerp(colInicial.a, 0f, p);
            sr.color = c;
            yield return null;
        }

        if (obj != null) Destroy(obj);
    }

    private IEnumerator RutinaMeleeGrande()
    {
        ejecutandoAccion = true;

        float tiempoMaxAcercamiento = 2.2f;
        while (tiempoMaxAcercamiento > 0f && player != null && Vector2.Distance(transform.position, player.position) > distAcercamientoMelee)
        {
            if (vencida) { FinalizarAccion(); yield break; }
            tiempoMaxAcercamiento -= Time.deltaTime;
            Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
            velObjetivo = dir * (velocidadBase * 1.35f);
            ReproducirAnimIdleOMovimiento(velObjetivo);
            yield return null;
        }

        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        ReproducirAnim(aPrepararMeleeGrande);
        TocarAudioJefe("MeleeGrande_Prep");

        Vector2 dirAtaque = player != null ? ((Vector2)player.position - (Vector2)transform.position).normalized : Vector2.down;
        if (dirAtaque == Vector2.zero) dirAtaque = Vector2.down;
        float angulo = Mathf.Atan2(dirAtaque.y, dirAtaque.x) * Mathf.Rad2Deg;

        MostrarDestelloJefe(tiempoQuietoAntesMelee);
        srLienzo.enabled = true;

        float t = 0f;
        while (t < tiempoQuietoAntesMelee)
        {
            if (vencida) { LimpiarYApagarLienzoPrincipal(); FinalizarAccion(); yield break; }
            t += Time.deltaTime;

            Array.Copy(bufferLimpio, bufferTrabajo, bufferLimpio.Length);
            if (Mathf.Sin(t * 28f) >= -0.2f)
            {
                Vector2 centroAviso = (Vector2)transform.position + dirAtaque * offsetMeleeGrande;
                DibujarCajaRotadaPixel(bufferTrabajo, centroAviso, tamHitboxMeleeGrande, angulo, colorAvisoPixel, false);
            }
            AplicarLienzoPrincipal();
            yield return null;
        }

        ReproducirAnim(aLanzarMeleeGrande);
        TocarAudioJefe("MeleeGrande_Golpe");
        rb.linearVelocity = dirAtaque * 5f;

        Vector2 origenSlash = transform.position;
        Vector2 centro = origenSlash + dirAtaque * offsetMeleeGrande;
        AplicarDanioCaja(centro, tamHitboxMeleeGrande, angulo, danioMeleeGrande, dirAtaque, empujeMeleeGrande);

        float durSlash = 0.18f;
        float tSlash = 0f;
        float radioSlash = offsetMeleeGrande + tamHitboxMeleeGrande.x * 0.42f;
        float grosorSlash = tamHitboxMeleeGrande.y * 0.48f;

        while (tSlash < durSlash)
        {
            if (vencida) { LimpiarYApagarLienzoPrincipal(); FinalizarAccion(); yield break; }
            tSlash += Time.deltaTime;
            float pSlash = Mathf.Clamp01(tSlash / durSlash);

            Array.Copy(bufferLimpio, bufferTrabajo, bufferLimpio.Length);
            DibujarSlashArcoPixel(bufferTrabajo, origenSlash, angulo, radioSlash, grosorSlash, pSlash);
            AplicarLienzoPrincipal();
            yield return null;
        }

        rb.linearVelocity = Vector2.zero;
        LimpiarYApagarLienzoPrincipal();
        yield return new WaitForSeconds(0.18f);
        FinalizarAccion();
    }

    private IEnumerator RutinaRadialZigZag()
    {
        ejecutandoAccion = true;
        velObjetivo = Vector2.zero;
        ReproducirAnim(aPrepararRadialZigZag);
        TocarAudioJefe("ZigZag_Prep");

        MostrarDestelloJefe(tiempoAvisoAntesAtaque);
        yield return new WaitForSeconds(tiempoAvisoAntesAtaque);

        for (int o = 0; o < cantidadOleadasZigZag; o++)
        {
            if (vencida) { FinalizarAccion(); yield break; }

            TocarAudioJefe("ZigZag_Oleada");
            float desfase = o * (180f / balasPorOleadaZigZag);
            for (int i = 0; i < balasPorOleadaZigZag; i++)
            {
                float angulo = (i * (360f / balasPorOleadaZigZag) + desfase) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));

                Bullet b = InstanciarBala(dir, velBalaZigZag, 1, 5f);
                if (b != null)
                {
                    BalaZigZag zz = b.gameObject.AddComponent<BalaZigZag>();
                    float signo = (i % 2 == 0) ? 1f : -1f;
                    zz.Configurar(dir, velBalaZigZag, frecuenciaZigZag, amplitudZigZag * signo);
                }
            }

            yield return new WaitForSeconds(intervaloOleadasZigZag);
        }

        FinalizarAccion();
    }

    private IEnumerator RutinaMetralleta()
    {
        ejecutandoAccion = true;
        velObjetivo = Vector2.zero;
        ReproducirAnim(aLanzarMetralleta);
        TocarAudioJefe("Metralleta_Prep");

        MostrarDestelloJefe(tiempoAvisoAntesAtaque);
        yield return new WaitForSeconds(tiempoAvisoAntesAtaque);

        for (int i = 0; i < cantidadBalasMetralleta; i++)
        {
            if (vencida || player == null) { FinalizarAccion(); yield break; }

            TocarAudioJefe("Metralleta_Disparo");
            Vector3 origen = puntoDisparo != null ? puntoDisparo.position : transform.position;
            Vector2 haciaJugador = ((Vector2)player.position - (Vector2)origen).normalized;
            float anguloBase = Mathf.Atan2(haciaJugador.y, haciaJugador.x) * Mathf.Rad2Deg;

            float abanico = Mathf.Sin(i * 0.45f) * arcoBarridoGrados;
            float ruido = Random.Range(-anguloImprecision, anguloImprecision);
            float anguloFinal = (anguloBase + abanico + ruido) * Mathf.Deg2Rad;

            Vector2 dirBala = new Vector2(Mathf.Cos(anguloFinal), Mathf.Sin(anguloFinal));
            InstanciarBala(dirBala, velBalaMetralleta, 1, 4f);

            yield return new WaitForSeconds(cadenciaMetralleta);
        }

        FinalizarAccion();
    }

    private IEnumerator RutinaSuperMeleeLargo()
    {
        ejecutandoAccion = true;
        ReproducirAnim(aCargarMeleeLargo);
        TocarAudioJefe("SuperMelee_Carga");

        MostrarDestelloJefe(tiempoCargaSuperMelee);
        srLienzo.enabled = true;

        float t = 0f;
        Vector2 dirApuntado = Vector2.down;
        float tiempoFijar = Mathf.Max(0.15f, tiempoCargaSuperMelee - 0.25f);

        while (t < tiempoCargaSuperMelee)
        {
            if (vencida)
            {
                LimpiarYApagarLienzoPrincipal();
                indicador.CancelarAviso();
                FinalizarAccion();
                yield break;
            }

            t += Time.deltaTime;

            if (t < tiempoFijar && player != null)
            {
                Vector2 hacia = (Vector2)player.position - (Vector2)transform.position;
                if (hacia.sqrMagnitude > 0.01f) dirApuntado = hacia.normalized;
                velObjetivo = dirApuntado * velMovimientoLento;
            }
            else
            {
                velObjetivo = Vector2.zero;
            }

            float frec = t < tiempoFijar ? 18f : 38f;
            Array.Copy(bufferLimpio, bufferTrabajo, bufferLimpio.Length);

            if (Mathf.Sin(t * frec) >= -0.15f)
            {
                Vector2 centroCarril = (Vector2)transform.position + dirApuntado * offsetSuperMelee;
                float ang = Mathf.Atan2(dirApuntado.y, dirApuntado.x) * Mathf.Rad2Deg;
                DibujarCajaRotadaPixel(bufferTrabajo, centroCarril, tamHitboxSuperMelee, ang, colorAvisoPixel, false);
            }

            AplicarLienzoPrincipal();
            yield return null;
        }

        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        ReproducirAnim(aLanzarMeleeLargo);
        TocarAudioJefe("SuperMelee_Golpe");

        Vector2 origenTajo = transform.position;
        Vector2 centroImpacto = origenTajo + dirApuntado * offsetSuperMelee;
        float anguloFinal = Mathf.Atan2(dirApuntado.y, dirApuntado.x) * Mathf.Rad2Deg;

        AplicarDanioCaja(centroImpacto, tamHitboxSuperMelee, anguloFinal, danioSuperMelee, dirApuntado, empujeSuperMelee);

        float durTajo = 0.22f;
        float tTajo = 0f;
        while (tTajo < durTajo)
        {
            if (vencida) { LimpiarYApagarLienzoPrincipal(); FinalizarAccion(); yield break; }
            tTajo += Time.deltaTime;
            float pTajo = Mathf.Clamp01(tTajo / durTajo);

            Array.Copy(bufferLimpio, bufferTrabajo, bufferLimpio.Length);
            DibujarSlashEstocadaPixel(bufferTrabajo, origenTajo, dirApuntado, tamHitboxSuperMelee.x, tamHitboxSuperMelee.y, pTajo);
            AplicarLienzoPrincipal();
            yield return null;
        }

        LimpiarYApagarLienzoPrincipal();
        yield return new WaitForSeconds(0.2f);
        FinalizarAccion();
    }

    private IEnumerator RutinaTransicionFase2()
    {
        ejecutandoAccion = true;
        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;

        DestruirColumnasDeLaSala();
        yield return StartCoroutine(RutinaInvocarTresGhouls());
    }

    private void DestruirColumnasDeLaSala()
    {
        if (tilemapColumnas != null)
        {
            Bounds bArena = ObtenerBoundsArena();
            Vector3Int minCell = tilemapColumnas.WorldToCell(bArena.min);
            Vector3Int maxCell = tilemapColumnas.WorldToCell(bArena.max);

            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    Vector3Int posCelda = new Vector3Int(x, y, 0);
                    if (tilemapColumnas.HasTile(posCelda))
                    {
                        if (prefabEfectoDestruccionColumna != null)
                        {
                            Vector3 posMundo = tilemapColumnas.GetCellCenterWorld(posCelda);
                            Instantiate(prefabEfectoDestruccionColumna, posMundo, Quaternion.identity);
                        }
                        tilemapColumnas.SetTile(posCelda, null);
                    }
                }
            }

            if (desactivarTilemapCompleto)
            {
                tilemapColumnas.gameObject.SetActive(false);
            }
            else if (tilemapColumnas.TryGetComponent(out CompositeCollider2D comp))
            {
                comp.GenerateGeometry();
                for (int i = tilemapColumnas.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(tilemapColumnas.transform.GetChild(i).gameObject);
                }
            }
        }

        if (columnasSala != null && columnasSala.Length > 0)
        {
            for (int i = 0; i < columnasSala.Length; i++)
            {
                if (columnasSala[i] != null)
                {
                    if (prefabEfectoDestruccionColumna != null)
                    {
                        Instantiate(prefabEfectoDestruccionColumna, columnasSala[i].transform.position, Quaternion.identity);
                    }
                    Destroy(columnasSala[i]);
                }
            }
        }
    }

    private IEnumerator RutinaInvocarTresGhouls()
    {
        ejecutandoAccion = true;
        invocandoActualmente = true;
        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;

        // Cancelar cualquier destello encima del sprite y forzar animación invulnerable de inmediato
        if (indicador != null) indicador.CancelarAviso();
        ReproducirAnimForzada(aModoInvulnerable);
        TocarAudioJefe("InvocarGhouls_Sello");

        vida.ActivarInvulnerabilidad(duracionInvulnerableInvocacion);
        if (empuje != null)
        {
            empuje.CancelarEmpuje();
            empuje.InmuneAEmpuje = true;
        }

        ActualizarVisualInvulnerabilidad(true);

        Vector2 centroJefe = transform.position;
        Vector2[] posicionesSpawn = new Vector2[3]
        {
            BuscarPosicionSpawnValida(centroJefe + Vector2.left * distanciaSpawnGhoul, centroJefe),
            BuscarPosicionSpawnValida(centroJefe + Vector2.right * distanciaSpawnGhoul, centroJefe),
            BuscarPosicionSpawnValida(centroJefe + Vector2.down * distanciaSpawnGhoul, centroJefe)
        };

        srLienzo.enabled = true;
        float tiempoSellos = Mathf.Min(tiempoAparicionGhouls, duracionInvulnerableInvocacion);
        float t = 0f;

        while (t < tiempoSellos && !vencida)
        {
            t += Time.deltaTime;
            Array.Copy(bufferLimpio, bufferTrabajo, bufferLimpio.Length);

            if (Mathf.Sin(t * 28f) >= -0.2f)
            {
                for (int i = 0; i < 3; i++)
                {
                    DibujarCirculoPixel(bufferTrabajo, posicionesSpawn[i], 0.55f, colorAvisoPixel);
                    DibujarCirculoPixel(bufferTrabajo, posicionesSpawn[i], 0.25f, colorImpactoPixel);
                }
            }

            AplicarLienzoPrincipal();
            yield return null;
        }

        LimpiarYApagarLienzoPrincipal();

        if (!vencida)
        {
            TocarAudioJefe("InvocarGhouls_Spawn");
            for (int i = 0; i < 3; i++)
            {
                SpawnearGhoulEnPosicion(posicionesSpawn[i]);
            }
        }

        float restoInvulnerable = Mathf.Max(0f, duracionInvulnerableInvocacion - tiempoSellos);
        if (restoInvulnerable > 0f && !vencida)
        {
            yield return new WaitForSeconds(restoInvulnerable);
        }

        invocandoActualmente = false;
        ActualizarVisualInvulnerabilidad(false);
        if (empuje != null)
        {
            empuje.InmuneAEmpuje = inmuneAEmpujeSiempre;
        }
        if (sprite != null) sprite.color = colorBase;
        FinalizarAccion();
    }

    private Vector2 BuscarPosicionSpawnValida(Vector2 puntoDeseado, Vector2 respaldoJefe)
    {
        Bounds b = ObtenerBoundsArena();
        float margen = 0.75f;
        Vector2 clamped = new Vector2(
            Mathf.Clamp(puntoDeseado.x, b.min.x + margen, b.max.x - margen),
            Mathf.Clamp(puntoDeseado.y, b.min.y + margen, b.max.y - margen)
        );

        if (EsPuntoSpawnLibre(clamped, b, margen))
        {
            return clamped;
        }

        Vector2 centroArena = b.center;
        for (int anillo = 1; anillo <= 8; anillo++)
        {
            float radio = anillo * 0.45f;
            int muestras = 12;
            for (int m = 0; m < muestras; m++)
            {
                float ang = (m * (360f / muestras)) * Mathf.Deg2Rad;
                Vector2 candidato = clamped + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radio;
                if (EsPuntoSpawnLibre(candidato, b, margen))
                {
                    return candidato;
                }
            }

            Vector2 haciaJefe = Vector2.Lerp(clamped, respaldoJefe, anillo / 8f);
            if (EsPuntoSpawnLibre(haciaJefe, b, margen)) return haciaJefe;

            Vector2 haciaCentro = Vector2.Lerp(clamped, centroArena, anillo / 8f);
            if (EsPuntoSpawnLibre(haciaCentro, b, margen)) return haciaCentro;
        }

        return respaldoJefe;
    }

    private bool EsPuntoSpawnLibre(Vector2 punto, Bounds boundsArena, float margen)
    {
        if (punto.x < boundsArena.min.x + margen || punto.x > boundsArena.max.x - margen ||
            punto.y < boundsArena.min.y + margen || punto.y > boundsArena.max.y - margen)
        {
            return false;
        }

        int mascaraCheck = capasObstaculosSpawn.value != 0
            ? capasObstaculosSpawn.value
            : ~(capaJugador.value | (1 << gameObject.layer));

        Collider2D[] hits = Physics2D.OverlapCircleAll(punto, radioValidacionSpawn, mascaraCheck);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i];
            if (c == null || c == miCol) continue;
            if (limitesArena != null && c == limitesArena) continue;
            if (salaJefe != null && c.gameObject == salaJefe.gameObject) continue;

            if (!c.isTrigger || c.CompareTag("Hueco") || c.gameObject.name.ToLower().Contains("hueco") || c.gameObject.name.ToLower().Contains("vacio"))
            {
                return false;
            }
        }

        return true;
    }

    private void SpawnearGhoulEnPosicion(Vector2 posSpawn)
    {
        if (prefabGhoul == null) return;

        GameObject nuevo = Instantiate(prefabGhoul, posSpawn, Quaternion.identity);

        MonoBehaviour[] scripts = nuevo.GetComponents<MonoBehaviour>();
        for (int i = 0; i < scripts.Length; i++)
        {
            if (scripts[i] != null) scripts[i].enabled = true;
        }

        if (nuevo.TryGetComponent(out Vida vidaGhoul))
        {
            enemigosInvocados.Add(vidaGhoul);
        }
    }

    private void LimpiarEnemigosMuertos()
    {
        enemigosInvocados.RemoveAll(e => e == null);
    }

    private IEnumerator RutinaPatronesTouhou()
    {
        ejecutandoAccion = true;
        velObjetivo = Vector2.zero;
        ReproducirAnim(aLanzarPatronesTouhou);
        TocarAudioJefe("Touhou_Prep");

        MostrarDestelloJefe(tiempoAvisoAntesAtaque);
        yield return new WaitForSeconds(tiempoAvisoAntesAtaque);

        int tipoPatron = Random.Range(0, 2);
        float anguloAcumulado = 0f;

        for (int o = 0; o < oleadasTouhou; o++)
        {
            if (vencida) { FinalizarAccion(); yield break; }

            TocarAudioJefe("Touhou_Oleada");

            if (tipoPatron == 0)
            {
                anguloAcumulado += 11f;
                for (int b = 0; b < brazosTouhou; b++)
                {
                    float angBase = (b * (360f / brazosTouhou));
                    float ang1 = (angBase + anguloAcumulado) * Mathf.Deg2Rad;
                    float ang2 = (angBase - anguloAcumulado) * Mathf.Deg2Rad;

                    InstanciarBala(new Vector2(Mathf.Cos(ang1), Mathf.Sin(ang1)), velBalaTouhou, 1, 6f);
                    InstanciarBala(new Vector2(Mathf.Cos(ang2), Mathf.Sin(ang2)), velBalaTouhou * 0.85f, 1, 6f);
                }
            }
            else
            {
                int petalos = brazosTouhou * 2;
                float desfase = Mathf.Sin(o * 0.45f) * 25f;
                for (int p = 0; p < petalos; p++)
                {
                    float ang = (p * (360f / petalos) + desfase) * Mathf.Deg2Rad;
                    float modVelocidad = 1f + 0.35f * Mathf.Sin(p * 2f + o * 0.5f);
                    InstanciarBala(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), velBalaTouhou * modVelocidad, 1, 6f);
                }
            }

            yield return new WaitForSeconds(intervaloTouhou);
        }

        FinalizarAccion();
    }

    private IEnumerator RutinaCuadriculaLaser()
    {
        ejecutandoAccion = true;
        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        ReproducirAnim(aLanzarCuadriculaLaser);
        TocarAudioJefe("Cuadricula_Casteo");

        MostrarDestelloJefe(tiempoCasteoCuadricula);
        StartCoroutine(RutinaCicloVidaCuadricula());

        yield return new WaitForSeconds(tiempoCasteoCuadricula);
        FinalizarAccion();
    }

    private IEnumerator RutinaCicloVidaCuadricula()
    {
        cuadriculaEnCurso = true;
        srLienzoCuadricula.enabled = true;

        Bounds b = ObtenerBoundsArena();
        float margen = 0.8f;
        float minX = b.min.x + margen;
        float maxX = b.max.x - margen;
        float minY = b.min.y + margen;
        float maxY = b.max.y - margen;

        float offsetX = Random.Range(-0.5f, 0.5f);
        float offsetY = Random.Range(-0.5f, 0.5f);

        float[] coordsX = new float[lineasVerticales];
        float[] coordsY = new float[lineasHorizontales];

        for (int i = 0; i < lineasVerticales; i++)
        {
            float t = (i + 1) / (float)(lineasVerticales + 1);
            coordsX[i] = Mathf.Lerp(minX, maxX, t) + offsetX;
        }

        for (int j = 0; j < lineasHorizontales; j++)
        {
            float t = (j + 1) / (float)(lineasHorizontales + 1);
            coordsY[j] = Mathf.Lerp(minY, maxY, t) + offsetY;
        }

        float timer = 0f;
        while (timer < tiempoAvisoCuadricula)
        {
            if (vencida) { LimpiarYApagarLienzoCuadricula(); yield break; }
            timer += Time.deltaTime;
            float frec = timer < tiempoAvisoCuadricula * 0.7f ? 16f : 34f;

            Array.Copy(bufferLimpio, bufferTrabajoCuadricula, bufferLimpio.Length);
            if (Mathf.Sin(timer * frec) >= -0.15f)
            {
                for (int i = 0; i < lineasVerticales; i++)
                {
                    DibujarLineaMundoPixel(bufferTrabajoCuadricula, new Vector2(coordsX[i], b.min.y), new Vector2(coordsX[i], b.max.y), 1, colorAvisoPixel, true);
                }
                for (int j = 0; j < lineasHorizontales; j++)
                {
                    DibujarLineaMundoPixel(bufferTrabajoCuadricula, new Vector2(b.min.x, coordsY[j]), new Vector2(b.max.x, coordsY[j]), 1, colorAvisoPixel, true);
                }
            }
            AplicarLienzoCuadricula();
            yield return null;
        }

        TocarAudioJefe("Cuadricula_Laser");

        timer = 0f;
        float timerDanio = 0f;
        int ppu = Mathf.Max(8, pixelesPorUnidad);

        while (timer < duracionCuadricula)
        {
            if (vencida) { LimpiarYApagarLienzoCuadricula(); yield break; }
            timer += Time.deltaTime;
            timerDanio -= Time.deltaTime;

            int pulso = Mathf.RoundToInt(Mathf.Sin(Time.time * 32f) * 2f);
            int grosorExt = Mathf.Max(2, grosorLaserCuadriculaPx + pulso);
            int grosorInt = Mathf.Max(1, Mathf.RoundToInt(grosorExt * 0.55f));

            Array.Copy(bufferLimpio, bufferTrabajoCuadricula, bufferLimpio.Length);

            for (int i = 0; i < lineasVerticales; i++)
            {
                Vector2 a = new Vector2(coordsX[i], b.min.y);
                Vector2 fin = new Vector2(coordsX[i], b.max.y);
                DibujarLineaMundoPixel(bufferTrabajoCuadricula, a, fin, grosorExt, colorAvisoPixel, false);
                DibujarLineaMundoPixel(bufferTrabajoCuadricula, a, fin, grosorInt, colorImpactoPixel, false);
            }

            for (int j = 0; j < lineasHorizontales; j++)
            {
                Vector2 a = new Vector2(b.min.x, coordsY[j]);
                Vector2 fin = new Vector2(b.max.x, coordsY[j]);
                DibujarLineaMundoPixel(bufferTrabajoCuadricula, a, fin, grosorExt, colorAvisoPixel, false);
                DibujarLineaMundoPixel(bufferTrabajoCuadricula, a, fin, grosorInt, colorImpactoPixel, false);
            }

            AplicarLienzoCuadricula();

            if (timerDanio <= 0f)
            {
                timerDanio = 0.12f;
                float anchoMundo = grosorExt / (float)ppu;

                for (int i = 0; i < lineasVerticales; i++)
                {
                    Vector2 c = new Vector2(coordsX[i], b.center.y);
                    AplicarDanioCaja(c, new Vector2(anchoMundo, b.size.y), 0f, danioLaserCuadricula, Vector2.right, 5f);
                }
                for (int j = 0; j < lineasHorizontales; j++)
                {
                    Vector2 c = new Vector2(b.center.x, coordsY[j]);
                    AplicarDanioCaja(c, new Vector2(b.size.x, anchoMundo), 0f, danioLaserCuadricula, Vector2.up, 5f);
                }
            }

            yield return null;
        }

        LimpiarYApagarLienzoCuadricula();
    }

    private void DibujarCajaRotadaPixel(Color32[] buffer, Vector2 centroMundo, Vector2 tamano, float anguloGrados, Color32 color, bool rellenar)
    {
        float rad = anguloGrados * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        Vector2 perp = new Vector2(-dir.y, dir.x);

        Vector2 extX = dir * (tamano.x * 0.5f);
        Vector2 extY = perp * (tamano.y * 0.5f);

        Vector2 c1 = centroMundo - extX - extY;
        Vector2 c2 = centroMundo + extX - extY;
        Vector2 c3 = centroMundo + extX + extY;
        Vector2 c4 = centroMundo - extX + extY;

        DibujarLineaMundoPixel(buffer, c1, c2, 1, color, !rellenar);
        DibujarLineaMundoPixel(buffer, c2, c3, 1, color, !rellenar);
        DibujarLineaMundoPixel(buffer, c3, c4, 1, color, !rellenar);
        DibujarLineaMundoPixel(buffer, c4, c1, 1, color, !rellenar);

        if (rellenar)
        {
            int pasos = Mathf.CeilToInt(tamano.y * pixelesPorUnidad);
            for (int i = -pasos / 2; i <= pasos / 2; i += 2)
            {
                float offset = i / (float)pixelesPorUnidad;
                Vector2 pInicio = centroMundo - extX + perp * offset;
                Vector2 pFin = centroMundo + extX + perp * offset;
                DibujarLineaMundoPixel(buffer, pInicio, pFin, 2, color, false);
            }
        }
    }

    private void DibujarSlashArcoPixel(Color32[] buffer, Vector2 origenMundo, float anguloCentralGrados, float radioMax, float anchoCrescent, float progreso)
    {
        int ppu = Mathf.Max(8, pixelesPorUnidad);
        float aperturaTotal = 128f;
        float progresoBarrido = 1f - Mathf.Pow(1f - progreso, 2.5f);
        float anguloActual = anguloCentralGrados - (aperturaTotal * 0.5f) + (aperturaTotal * progresoBarrido);
        float estelaGrados = Mathf.Lerp(95f, 35f, progreso);
        float fade = 1f - Mathf.Pow(progreso, 1.8f);

        Color colExterior = colorAvisoPixel;
        colExterior.a *= fade;
        Color colNucleo = colorImpactoPixel;
        colNucleo.a *= fade;

        int pasosAngulo = 44;
        for (int s = 0; s <= pasosAngulo; s++)
        {
            float tEstela = s / (float)pasosAngulo;
            float angGrados = anguloActual - (tEstela * estelaGrados);
            float rad = angGrados * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float perfilAfilado = Mathf.Sin((1f - tEstela * 0.85f) * Mathf.PI * 0.5f);
            float grosorLocal = anchoCrescent * perfilAfilado * (1f - progreso * 0.45f);
            float radioExterno = radioMax * Mathf.Lerp(0.88f, 1.04f, 1f - tEstela);
            float radioInterno = Mathf.Max(0.2f, radioExterno - grosorLocal);

            int pasosRadio = Mathf.Max(3, Mathf.CeilToInt(grosorLocal * ppu * 0.65f));
            for (int r = 0; r <= pasosRadio; r++)
            {
                float tRad = r / (float)pasosRadio;
                float dist = Mathf.Lerp(radioInterno, radioExterno, tRad);
                Vector2 punto = origenMundo + dir * dist;

                int px = Mathf.RoundToInt((punto.x - esquinaMinLienzo.x) * ppu);
                int py = Mathf.RoundToInt((punto.y - esquinaMinLienzo.y) * ppu);

                bool esFilo = tRad >= 0.68f && tEstela <= 0.65f;
                PintarCuadroPixel(buffer, px, py, esFilo ? 2 : 3, esFilo ? (Color32)colNucleo : (Color32)colExterior);
            }
        }
    }

    private void DibujarSlashEstocadaPixel(Color32[] buffer, Vector2 origenMundo, Vector2 dir, float largoTotal, float anchoMax, float progreso)
    {
        int ppu = Mathf.Max(8, pixelesPorUnidad);
        Vector2 perp = new Vector2(-dir.y, dir.x);

        float avancePunta = Mathf.Lerp(0.35f, 1.05f, 1f - Mathf.Pow(1f - progreso, 3f));
        float largoActual = largoTotal * avancePunta;
        float factorAncho = (1f - progreso * 0.7f);
        float fade = 1f - Mathf.Pow(progreso, 1.7f);

        Color colExterior = colorAvisoPixel;
        colExterior.a *= fade;
        Color colNucleo = colorImpactoPixel;
        colNucleo.a *= fade;

        int pasosLargo = Mathf.Max(16, Mathf.CeilToInt(largoActual * ppu * 0.6f));
        for (int i = 0; i <= pasosLargo; i++)
        {
            float t = i / (float)pasosLargo;
            float perfilHoja = Mathf.Sin(t * Mathf.PI);
            float semiAnchoExt = (anchoMax * 0.5f) * perfilHoja * factorAncho;
            float semiAnchoNuc = semiAnchoExt * 0.45f;

            Vector2 centroSeccion = origenMundo + dir * (t * largoActual);
            int pasosAncho = Mathf.Max(1, Mathf.CeilToInt(semiAnchoExt * ppu * 0.8f));

            for (int w = -pasosAncho; w <= pasosAncho; w++)
            {
                float tW = pasosAncho > 0 ? (w / (float)pasosAncho) : 0f;
                float offsetPerp = tW * semiAnchoExt;
                Vector2 punto = centroSeccion + perp * offsetPerp;

                int px = Mathf.RoundToInt((punto.x - esquinaMinLienzo.x) * ppu);
                int py = Mathf.RoundToInt((punto.y - esquinaMinLienzo.y) * ppu);

                bool esNucleo = Mathf.Abs(offsetPerp) <= semiAnchoNuc;
                PintarCuadroPixel(buffer, px, py, 2, esNucleo ? (Color32)colNucleo : (Color32)colExterior);
            }
        }
    }

    private void DibujarCirculoPixel(Color32[] buffer, Vector2 centroMundo, float radioMundo, Color32 color)
    {
        int ppu = Mathf.Max(8, pixelesPorUnidad);
        int cx = Mathf.RoundToInt((centroMundo.x - esquinaMinLienzo.x) * ppu);
        int cy = Mathf.RoundToInt((centroMundo.y - esquinaMinLienzo.y) * ppu);
        int r = Mathf.RoundToInt(radioMundo * ppu);

        int x = r;
        int y = 0;
        int err = 0;

        while (x >= y)
        {
            PintarPixelSeguro(buffer, cx + x, cy + y, color);
            PintarPixelSeguro(buffer, cx + y, cy + x, color);
            PintarPixelSeguro(buffer, cx - y, cy + x, color);
            PintarPixelSeguro(buffer, cx - x, cy + y, color);
            PintarPixelSeguro(buffer, cx - x, cy - y, color);
            PintarPixelSeguro(buffer, cx - y, cy - x, color);
            PintarPixelSeguro(buffer, cx + y, cy - x, color);
            PintarPixelSeguro(buffer, cx + x, cy - y, color);

            y += 1;
            err += 1 + 2 * y;
            if (2 * (err - x) + 1 > 0)
            {
                x -= 1;
                err += 1 - 2 * x;
            }
        }
    }

    private void DibujarLineaMundoPixel(Color32[] buffer, Vector2 aMundo, Vector2 bMundo, int grosorPx, Color32 color, bool punteada)
    {
        int ppu = Mathf.Max(8, pixelesPorUnidad);
        int x0 = Mathf.RoundToInt((aMundo.x - esquinaMinLienzo.x) * ppu);
        int y0 = Mathf.RoundToInt((aMundo.y - esquinaMinLienzo.y) * ppu);
        int x1 = Mathf.RoundToInt((bMundo.x - esquinaMinLienzo.x) * ppu);
        int y1 = Mathf.RoundToInt((bMundo.y - esquinaMinLienzo.y) * ppu);

        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;
        int paso = 0;

        while (true)
        {
            if (!punteada || (paso % 4 != 3))
            {
                PintarCuadroPixel(buffer, x0, y0, grosorPx, color);
            }

            if (x0 == x1 && y0 == y1) break;

            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
            paso++;
        }
    }

    private void PintarCuadroPixel(Color32[] buffer, int cx, int cy, int grosor, Color32 color)
    {
        int inicio = -(grosor / 2);
        int fin = inicio + grosor;

        for (int ox = inicio; ox < fin; ox++)
        {
            for (int oy = inicio; oy < fin; oy++)
            {
                PintarPixelSeguro(buffer, cx + ox, cy + oy, color);
            }
        }
    }

    private void PintarPixelSeguro(Color32[] buffer, int x, int y, Color32 color)
    {
        if (x >= 0 && x < anchoTex && y >= 0 && y < altoTex)
        {
            buffer[y * anchoTex + x] = color;
        }
    }

    private void AplicarLienzoPrincipal()
    {
        if (texLienzo == null) return;
        texLienzo.SetPixels32(bufferTrabajo);
        texLienzo.Apply(false);
    }

    private void AplicarLienzoCuadricula()
    {
        if (texLienzoCuadricula == null) return;
        texLienzoCuadricula.SetPixels32(bufferTrabajoCuadricula);
        texLienzoCuadricula.Apply(false);
    }

    private Bounds ObtenerBoundsArena()
    {
        if (limitesArena != null) return limitesArena.bounds;
        if (salaJefe != null && salaJefe.TryGetComponent(out Collider2D colSala)) return colSala.bounds;
        return new Bounds(transform.position, new Vector3(tamanoArenaFallback * 2f, tamanoArenaFallback * 2f, 1f));
    }

    private Bullet InstanciarBala(Vector2 direccion, float velocidad, int danio, float tiempoVidaBala)
    {
        if (prefabBullet == null) return null;

        Vector3 pos = puntoDisparo != null ? puntoDisparo.position : transform.position;
        Bullet b = Instantiate(prefabBullet, pos, Quaternion.identity);

        if (miCol != null && b.TryGetComponent(out Collider2D colBala))
        {
            Physics2D.IgnoreCollision(miCol, colBala, true);
        }

        b.Init(direccion, velocidad, danio, tiempoVidaBala);
        return b;
    }

    private void AplicarDanioCaja(Vector2 centro, Vector2 tamano, float anguloGrados, int danio, Vector2 dirEmpuje, float fEmpuje)
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(centro, tamano, anguloGrados, capaJugador);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i];
            if (c.TryGetComponent(out Jugador jug) && jug.EsInvulnerablePorDash) continue;

            if (c.TryGetComponent(out Vida v))
            {
                if (v.EsInvulnerable) continue;
                v.RecibirDanio(danio);
            }
            if (c.TryGetComponent(out Empuje emp))
            {
                emp.AplicarEmpuje(dirEmpuje, fEmpuje);
            }
        }
    }

    private void FinalizarAccion()
    {
        ejecutandoAccion = false;
        velObjetivo = Vector2.zero;
        timerPausaAtaque = enFase2 ? pausaEntreAtaques * 0.75f : pausaEntreAtaques;
        ReproducirAnimIdleOMovimiento(Vector2.zero);
    }

    private void ReproducirAnimIdleOMovimiento(Vector2 velocidad)
    {
        if (velocidad.sqrMagnitude <= 0.04f)
        {
            ReproducirAnim(aIdle != null ? aIdle : aCaminarAbajo);
        }
        else if (velocidad.y > 0.15f && aCaminarArriba != null)
        {
            ReproducirAnim(aCaminarArriba);
        }
        else
        {
            ReproducirAnim(aCaminarAbajo);
        }
    }

    private void ReproducirAnim(AnimationClip clip)
    {
        if (anim == null || clip == null) return;
        if (animActual == clip.name) return;
        anim.Play(clip.name);
        animActual = clip.name;
    }

    private void ReproducirAnimForzada(AnimationClip clip)
    {
        if (anim == null || clip == null) return;
        anim.enabled = true;
        animActual = clip.name;
        anim.CrossFadeInFixedTime(clip.name, 0f, 0, 0f);
        anim.Update(0f);
    }

    private void EjecutarDerrota()
    {
        if (vencida) return;
        vencida = true;
        invocandoActualmente = false;

        StopAllCoroutines();
        if (indicador != null) indicador.CancelarAviso();
        ActualizarVisualInvulnerabilidad(false);
        LimpiarYApagarLienzoPrincipal();
        LimpiarYApagarLienzoCuadricula();
        if (sprite != null) sprite.color = colorBase;

        velObjetivo = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        ReproducirAnimForzada(aVencida);

        if (GestorLuz.Instancia != null)
        {
            GestorLuz.Instancia.EstablecerPlegariaActiva(false);
            GestorLuz.Instancia.ReiniciarLuz();
        }

        for (int i = 0; i < enemigosInvocados.Count; i++)
        {
            if (enemigosInvocados[i] != null)
            {
                enemigosInvocados[i].ForzarMuerte();
            }
        }

        StartCoroutine(SecuenciaPostDerrota());
    }

    private IEnumerator SecuenciaPostDerrota()
    {
        float espera = aVencida != null ? Mathf.Max(aVencida.length, esperaAntesDeDialogoFinal) : esperaAntesDeDialogoFinal;
        yield return new WaitForSeconds(espera);

        BloquearControlesJugadorParaDialogo(true);

        yield return StartCoroutine(ReproducirLineasDialogo(dialogosDerrota));

        BloquearControlesJugadorParaDialogo(false);

        if (portalSalida != null)
        {
            portalSalida.EncenderPortal();
        }
    }

    private void ReproducirSonidoLetra()
    {
        Sonido.TocarAleatorio(clipsTextoDialogo, volumenTextoDialogo, pitchMinTexto, pitchMaxTexto, 0.03f);
    }

    private IEnumerator ReproducirLineasDialogo(LineaDialogoJefe[] lineas)
    {
        if (lineas == null || lineas.Length == 0 || panelDialogoUI == null) yield break;

        panelDialogoUI.SetActive(true);

        for (int i = 0; i < lineas.Length; i++)
        {
            LineaDialogoJefe actual = lineas[i];

            if (textoNombreUI != null) textoNombreUI.text = actual.nombreHablante;
            if (textoContenidoUI != null) textoContenidoUI.text = string.Empty;

            if (iconoContinuarEspacioUI != null)
            {
                iconoContinuarEspacioUI.SetActive(!mostrarIconoSoloAlTerminarLinea);
            }

            if (imagenRetratoUI != null)
            {
                if (!posBaseRetratoGuardada)
                {
                    posBaseRetratoUI = imagenRetratoUI.rectTransform.anchoredPosition;
                    posBaseRetratoGuardada = true;
                }

                if (actual.ilustracionHablante != null)
                {
                    imagenRetratoUI.sprite = actual.ilustracionHablante;
                    imagenRetratoUI.preserveAspect = true;
                    imagenRetratoUI.rectTransform.anchoredPosition = posBaseRetratoUI + actual.offsetIlustracion;

                    Vector3 escala = imagenRetratoUI.rectTransform.localScale;
                    escala.x = Mathf.Abs(escala.x) * (actual.voltearIlustracionX ? -1f : 1f);
                    imagenRetratoUI.rectTransform.localScale = escala;

                    imagenRetratoUI.enabled = true;
                    imagenRetratoUI.gameObject.SetActive(true);
                }
                else
                {
                    imagenRetratoUI.gameObject.SetActive(false);
                }
            }

            string linea = actual.texto;
            int contadorSonidoLetra = 0;
            yield return null;

            for (int c = 0; c < linea.Length; c++)
            {
                char caracter = linea[c];
                if (textoContenidoUI != null) textoContenidoUI.text += caracter;

                if (!char.IsWhiteSpace(caracter))
                {
                    if (contadorSonidoLetra == 0)
                    {
                        ReproducirSonidoLetra();
                    }
                    contadorSonidoLetra = (contadorSonidoLetra + 1) % Mathf.Max(1, cadaCuantasLetrasSonido);
                }

                float t = tiempoPorLetra;
                bool saltar = false;
                while (t > 0f)
                {
                    t -= Time.deltaTime;
                    if (PresionoAvanzarDialogo())
                    {
                        saltar = true;
                        break;
                    }
                    yield return null;
                }

                if (saltar)
                {
                    if (textoContenidoUI != null) textoContenidoUI.text = linea;
                    break;
                }
            }

            if (iconoContinuarEspacioUI != null)
            {
                iconoContinuarEspacioUI.SetActive(true);
            }

            yield return null;
            while (!PresionoAvanzarDialogo())
            {
                yield return null;
            }

            if (clipAvanzarDialogo != null)
            {
                Sonido.Tocar(clipAvanzarDialogo, volumenTextoDialogo, 0.96f, 1.04f);
            }
        }

        if (iconoContinuarEspacioUI != null) iconoContinuarEspacioUI.SetActive(false);
        if (imagenRetratoUI != null)
        {
            imagenRetratoUI.rectTransform.anchoredPosition = posBaseRetratoUI;
            imagenRetratoUI.gameObject.SetActive(false);
        }
        panelDialogoUI.SetActive(false);
    }

    private bool PresionoAvanzarDialogo()
    {
        var kb = Keyboard.current;
        return kb != null && kb.spaceKey.wasPressedThisFrame;
    }

    void OnDisable()
    {
        if (vencida) return;
        StopAllCoroutines();
        if (indicador != null) indicador.CancelarAviso();
        ActualizarVisualInvulnerabilidad(false);
        LimpiarYApagarLienzoPrincipal();
        LimpiarYApagarLienzoCuadricula();
        if (sprite != null) sprite.color = colorBase;
        ejecutandoAccion = false;
        invocandoActualmente = false;
        dasheando = false;
    }

    void OnDestroy()
    {
        if (texLienzo != null) Destroy(texLienzo);
        if (objLienzo != null) Destroy(objLienzo);
        if (texLienzoCuadricula != null) Destroy(texLienzoCuadricula);
        if (objLienzoCuadricula != null) Destroy(objLienzoCuadricula);
        if (objBordeInvulnerable != null) Destroy(objBordeInvulnerable);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere((Vector2)transform.position + Vector2.left * distanciaSpawnGhoul, 0.4f);
        Gizmos.DrawWireSphere((Vector2)transform.position + Vector2.right * distanciaSpawnGhoul, 0.4f);
        Gizmos.DrawWireSphere((Vector2)transform.position + Vector2.down * distanciaSpawnGhoul, 0.4f);
    }
}
