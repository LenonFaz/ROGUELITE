using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class Escudero : MonoBehaviour, IRangoDeteccion
{
    [Header("Referencias")]
    [SerializeField] private Transform player;

    [Header("Movimiento")]
    [SerializeField, Min(0f)] private float vel = 1.4f;
    [SerializeField, Min(0f)] private float acel = 12f;
    [SerializeField, Min(0f)] private float desacel = 20f;
    [SerializeField, Min(0f)] private float rangoDet = 9f;
    [SerializeField, Min(0f)] private float distCarga = 4.8f;

    [Header("Carga de Escudo y Giro")]
    [SerializeField, Min(0.1f)] private float tiempoAviso = 0.65f;
    [SerializeField, Range(0f, 1f)] private float proporcionAvisoQueSigueAlJugador = 0.6f;
    [SerializeField, Min(1f)] private float velCarga = 12.5f;
    [SerializeField, Min(0.1f)] private float durCarga = 0.6f;
    [SerializeField, Range(0f, 360f)] private float giroGradosSeg = 95f;
    [SerializeField, Min(0.1f)] private float tiempoRecuperacion = 0.95f;
    [SerializeField, Min(1f)] private float multiplicadorAturdimientoPared = 1.8f;
    [SerializeField, Min(0.1f)] private float radioGolpe = 0.65f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField, Min(0f)] private float fuerzaEmpuje = 9f;
    [SerializeField] private LayerMask capaJugador;

    [Header("Imagen Residual en Carga")]
    [SerializeField] private bool usarImagenResidual = true;
    [SerializeField, Min(0.01f)] private float intervaloResidual = 0.035f;
    [SerializeField, Min(0.05f)] private float duracionResidual = 0.22f;
    [SerializeField] private Color colorResidualCarga = new Color(1f, 0.55f, 0.15f, 0.65f);

    [Header("Rastro de Balas Laterales en Carga")]
    [SerializeField] private GameObject prefabBalaRastro;
    [SerializeField, Min(0.2f)] private float distanciaEntreBalasRastro = 1.1f;
    [SerializeField, Min(0.1f)] private float velocidadBalaLateral = 2.5f;
    [SerializeField, Min(0f)] private float separacionLateralOrigen = 0.25f;

    [Header("Indicador y Audio")]
    [SerializeField] private IndicadorAtaque indicador;
    [SerializeField] private ComponenteAudioEntidad audioEntidad;

    [Header("Animaciones")]
    [SerializeField] private Animator anim;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private AnimationClip aCaminarArriba;
    [SerializeField] private AnimationClip aCaminarAbajo;
    [SerializeField] private AnimationClip aPrepararCarga;
    [SerializeField] private AnimationClip aCargaArriba;
    [SerializeField] private AnimationClip aCargaAbajo;
    [SerializeField] private AnimationClip aCargaDerecha;

    public float RangoDeteccion => rangoDet;

    private enum Estado { Acercando, Aviso, Cargando, Recuperando }
    private Estado estado = Estado.Acercando;

    private Rigidbody2D rb;
    private Aturdido aturdido;
    private Empuje empuje;
    private float timer;
    private float timerResidual;
    private float distanciaAcumuladaRastro;
    private Vector3 ultimaPosicionRastro;
    private Vector2 dirCarga;
    private bool golpeo;
    private string animActual;

    void Awake()
    {
        TryGetComponent(out rb);
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        TryGetComponent(out aturdido);
        TryGetComponent(out empuje);
        if (!indicador) indicador = GetComponentInChildren<IndicadorAtaque>();
        if (!indicador) indicador = gameObject.AddComponent<IndicadorAtaque>();
        if (!audioEntidad) TryGetComponent(out audioEntidad);
        if (!anim) TryGetComponent(out anim);
        if (!sprite) TryGetComponent(out sprite);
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

        if (player && TryGetComponent(out Collider2D c) && player.TryGetComponent(out Collider2D cp))
        {
            Physics2D.IgnoreCollision(c, cp, true);
        }
    }

    bool Bloqueado() => (aturdido != null && aturdido.EstaAturdido) || (empuje != null && empuje.EstaEmpujado);

    void Update()
    {
        if (!player) return;

        if (Bloqueado() && estado != Estado.Acercando)
        {
            estado = Estado.Acercando;
            if (indicador != null) indicador.CancelarAviso();
            ActualizarAnimaciones();
            return;
        }

        timer -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Acercando:
                float d = Vector2.Distance(transform.position, player.position);
                if (!Bloqueado() && d <= distCarga)
                {
                    estado = Estado.Aviso;
                    timer = tiempoAviso;
                    dirCarga = ((Vector2)player.position - (Vector2)transform.position).normalized;
                    if (dirCarga.sqrMagnitude < 0.001f) dirCarga = Vector2.down;

                    if (indicador != null) indicador.MostrarAviso(tiempoAviso);
                    if (audioEntidad != null) audioEntidad.ReproducirCargaAtaque();
                }
                break;

            case Estado.Aviso:
                float tiempoMinimoBloqueo = tiempoAviso * (1f - proporcionAvisoQueSigueAlJugador);
                if (timer > tiempoMinimoBloqueo)
                {
                    Vector2 nuevaDir = ((Vector2)player.position - (Vector2)transform.position).normalized;
                    if (nuevaDir.sqrMagnitude > 0.001f) dirCarga = nuevaDir;
                }

                if (timer <= 0f)
                {
                    if (indicador != null) indicador.CancelarAviso();
                    IniciarCarga();
                }
                break;

            case Estado.Cargando:
                ActualizarEfectosDuranteCarga();
                if (timer <= 0f)
                {
                    FinalizarCarga(false);
                }
                break;

            case Estado.Recuperando:
                if (timer <= 0f)
                {
                    estado = Estado.Acercando;
                }
                break;
        }

        ActualizarAnimaciones();
    }

    private void IniciarCarga()
    {
        estado = Estado.Cargando;
        timer = durCarga;
        golpeo = false;
        timerResidual = 0f;
        distanciaAcumuladaRastro = distanciaEntreBalasRastro * 0.5f;
        ultimaPosicionRastro = transform.position;

        if (audioEntidad != null) audioEntidad.ReproducirLanzamientoAtaque();

        if (GestorGameFeel.Instancia != null)
        {
            GestorGameFeel.Instancia.SacudirCamara(0.18f);
        }
    }

    private void ActualizarEfectosDuranteCarga()
    {
        if (usarImagenResidual)
        {
            timerResidual -= Time.deltaTime;
            if (timerResidual <= 0f)
            {
                CrearImagenResidual();
                timerResidual = intervaloResidual;
            }
        }

        if (prefabBalaRastro != null)
        {
            float avance = Vector3.Distance(transform.position, ultimaPosicionRastro);
            ultimaPosicionRastro = transform.position;
            distanciaAcumuladaRastro += avance;

            if (distanciaAcumuladaRastro >= distanciaEntreBalasRastro)
            {
                distanciaAcumuladaRastro -= distanciaEntreBalasRastro;
                DispararBalasLaterales();
            }
        }
    }

    private void DispararBalasLaterales()
    {
        if (audioEntidad != null) audioEntidad.ReproducirPorNombre("BalaLateral");

        Vector2 frente = dirCarga.sqrMagnitude > 0.001f ? dirCarga.normalized : Vector2.down;
        Vector2 izquierda = new Vector2(-frente.y, frente.x);
        Vector2 derecha = new Vector2(frente.y, -frente.x);

        InstanciarBalaLateral(transform.position + (Vector3)(izquierda * separacionLateralOrigen), izquierda);
        InstanciarBalaLateral(transform.position + (Vector3)(derecha * separacionLateralOrigen), derecha);
    }

    private void InstanciarBalaLateral(Vector3 posicion, Vector2 direccion)
    {
        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        GameObject bala = Instantiate(prefabBalaRastro, posicion, Quaternion.Euler(0f, 0f, angulo));

        ControlVelocidadBalaLateral control = bala.AddComponent<ControlVelocidadBalaLateral>();
        control.Configurar(direccion.normalized, velocidadBalaLateral);
    }

    private void CrearImagenResidual()
    {
        if (!sprite || !sprite.sprite) return;

        GameObject obj = new GameObject("ResidualEscudero");
        obj.transform.SetPositionAndRotation(sprite.transform.position, sprite.transform.rotation);
        obj.transform.localScale = sprite.transform.lossyScale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite.sprite;
        sr.flipX = sprite.flipX;
        sr.sortingLayerID = sprite.sortingLayerID;
        sr.sortingOrder = sprite.sortingOrder - 1;
        if (sprite.sharedMaterial != null) sr.sharedMaterial = sprite.sharedMaterial;

        ImagenResidual ir = obj.AddComponent<ImagenResidual>();
        ir.Configurar(duracionResidual, colorResidualCarga);
    }

    void FixedUpdate()
    {
        if (!player) return;

        if (aturdido != null && aturdido.EstaAturdido)
        {
            SetVelocity(Vector2.MoveTowards(GetVelocity(), Vector2.zero, desacel * Time.fixedDeltaTime));
            return;
        }
        if (empuje != null && empuje.EstaEmpujado) return;

        switch (estado)
        {
            case Estado.Acercando:
                Vector2 hacia = (Vector2)player.position - (Vector2)transform.position;
                float dist = hacia.magnitude;
                bool avanzar = dist <= rangoDet && dist > distCarga * 0.9f;
                Vector2 obj = avanzar ? (hacia / dist) * vel : Vector2.zero;
                float tasa = avanzar ? acel : desacel;
                SetVelocity(Vector2.MoveTowards(GetVelocity(), obj, tasa * Time.fixedDeltaTime));
                break;

            case Estado.Aviso:
            case Estado.Recuperando:
                SetVelocity(Vector2.MoveTowards(GetVelocity(), Vector2.zero, desacel * 2.5f * Time.fixedDeltaTime));
                break;

            case Estado.Cargando:
                if (giroGradosSeg > 0f)
                {
                    Vector2 haciaP = ((Vector2)player.position - (Vector2)transform.position).normalized;
                    float a = Mathf.MoveTowardsAngle(
                        Mathf.Atan2(dirCarga.y, dirCarga.x) * Mathf.Rad2Deg,
                        Mathf.Atan2(haciaP.y, haciaP.x) * Mathf.Rad2Deg,
                        giroGradosSeg * Time.fixedDeltaTime) * Mathf.Deg2Rad;
                    dirCarga = new Vector2(Mathf.Cos(a), Mathf.Sin(a)).normalized;
                }

                SetVelocity(dirCarga * velCarga);
                GolpearJugador();
                break;
        }
    }

    private void FinalizarCarga(bool impactoContraPared)
    {
        SetVelocity(Vector2.zero);

        if (impactoContraPared)
        {
            if (audioEntidad != null) audioEntidad.ReproducirPorNombre("ChoquePared");
            if (GestorGameFeel.Instancia != null) GestorGameFeel.Instancia.SacudirCamara(0.32f);
        }

        estado = Estado.Recuperando;
        timer = impactoContraPared ? tiempoRecuperacion * multiplicadorAturdimientoPared : tiempoRecuperacion;
    }

    private void ActualizarAnimaciones()
    {
        if (!sprite || !player) return;

        Vector2 haciaJugador = (Vector2)player.position - (Vector2)transform.position;
        AnimationClip clip = null;

        switch (estado)
        {
            case Estado.Aviso:
                if (Mathf.Abs(dirCarga.x) > 0.05f) sprite.flipX = dirCarga.x < 0f;
                clip = aPrepararCarga;
                break;

            case Estado.Cargando:
                if (Mathf.Abs(dirCarga.x) >= Mathf.Abs(dirCarga.y))
                {
                    sprite.flipX = dirCarga.x < 0f;
                    clip = aCargaDerecha;
                }
                else
                {
                    sprite.flipX = false;
                    clip = dirCarga.y > 0f ? aCargaArriba : aCargaAbajo;
                }
                break;

            case Estado.Acercando:
            case Estado.Recuperando:
                if (Mathf.Abs(haciaJugador.x) > 0.05f) sprite.flipX = haciaJugador.x < 0f;
                Vector2 velActual = GetVelocity();
                bool mirandoArriba = velActual.sqrMagnitude > 0.05f ? velActual.y > 0f : haciaJugador.y > 0f;
                clip = mirandoArriba ? aCaminarArriba : aCaminarAbajo;
                break;
        }

        if (anim != null && clip != null && animActual != clip.name)
        {
            anim.Play(clip.name);
            animActual = clip.name;
        }
    }

    void GolpearJugador()
    {
        if (golpeo) return;
        Collider2D hit = Physics2D.OverlapCircle(transform.position, radioGolpe, capaJugador);
        if (!hit) return;

        if (hit.TryGetComponent(out Jugador jug) && jug.EsInvulnerablePorDash) return;

        if (hit.TryGetComponent(out Vida v))
        {
            if (v.EsInvulnerable) return;
            v.RecibirDanio(danio, dirCarga);
        }
        if (hit.TryGetComponent(out Empuje e)) e.AplicarEmpuje(dirCarga, fuerzaEmpuje);
        golpeo = true;
    }

    private void SetVelocity(Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    private Vector2 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    void OnDisable()
    {
        if (indicador != null) indicador.CancelarAviso();
    }

    void OnCollisionEnter2D(Collision2D col)
    {
        if (estado == Estado.Cargando &&
            (string.Equals(col.gameObject.tag, "pared", System.StringComparison.OrdinalIgnoreCase) ||
             string.Equals(col.gameObject.tag, "hueco", System.StringComparison.OrdinalIgnoreCase)))
        {
            FinalizarCarga(true);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distCarga);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioGolpe);
    }

    private class ControlVelocidadBalaLateral : MonoBehaviour
    {
        private Vector2 direccion;
        private float velocidad;
        private Rigidbody2D rbBala;
        private bool tieneRb;
        private Vector3 ultimaPos;

        public void Configurar(Vector2 dir, float vel)
        {
            direccion = dir;
            velocidad = vel;
            tieneRb = TryGetComponent(out rbBala);
            ultimaPos = transform.position;
            AplicarVelocidad();
        }

        void Start()
        {
            AplicarVelocidad();
            ultimaPos = transform.position;
        }

        void LateUpdate()
        {
            if (!tieneRb || rbBala.bodyType == RigidbodyType2D.Kinematic)
            {
                Vector3 posEsperada = ultimaPos + (Vector3)(direccion * velocidad * Time.deltaTime);
                transform.position = posEsperada;
                ultimaPos = posEsperada;
            }
            else
            {
                AplicarVelocidad();
            }
        }

        void FixedUpdate()
        {
            AplicarVelocidad();
        }

        private void AplicarVelocidad()
        {
            if (!tieneRb) return;
#if UNITY_6000_0_OR_NEWER
            rbBala.linearVelocity = direccion * velocidad;
#else
            rbBala.velocity = direccion * velocidad;
#endif
        }
    }
}
