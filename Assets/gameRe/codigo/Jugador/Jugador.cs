using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class Jugador : MonoBehaviour
{
    public static Jugador Instancia { get; private set; }

    [Header("Movimiento")]
    [SerializeField, Min(0f)] private float vel = 6f;
    [SerializeField, Min(0f)] private float acel = 45f;
    [SerializeField, Min(0f)] private float desacel = 60f;

    [Header("Dash y Colisión Sólida")]
    [SerializeField, Min(0f)] private float velDash = 14.9f;
    [SerializeField, Min(0f)] private float durDash = 0.12f;
    [SerializeField, Min(0f)] private float cdDash = 0.6f;
    [SerializeField, Min(0f)] private float controlEnDash = 12f;
    [SerializeField] private bool invulnerableEnDash = true;
    [SerializeField, Min(0f)] private float durInvulnerableDash = 0.25f;
    [SerializeField, Min(0.005f)] private float margenSeguridadPared = 0.03f;

    [Header("Efecto Imagen Residual")]
    [SerializeField] private bool usarImagenResidual = true;
    [SerializeField, Min(0.01f)] private float intervaloResidual = 0.03f;
    [SerializeField, Min(0.05f)] private float duracionResidual = 0.2f;
    [SerializeField] private Color colorResidual = new Color(0.5f, 0.8f, 1f, 0.6f);

    [Header("Animaciones")]
    [SerializeField] private Animator anim;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private AnimationClip aIdleDown;
    [SerializeField] private AnimationClip aIdleUp;
    [SerializeField] private AnimationClip aIdleRight;
    [SerializeField] private AnimationClip aMoveDown;
    [SerializeField] private AnimationClip aMoveUp;
    [SerializeField] private AnimationClip aMoveRight;
    [SerializeField] private AnimationClip aDashDown;
    [SerializeField] private AnimationClip aDashUp;
    [SerializeField] private AnimationClip aDashRight;

    [Header("Audio Configurable")]
    [SerializeField] private ComponenteAudioEntidad audioEntidad;
    [SerializeField, Min(1), Tooltip("Vida igual o menor a este valor activará el loop de poca vida.")]
    private int umbralPocaVida = 1;

    [Header("Referencias")]
    [SerializeField] private Vida vida;
    [SerializeField] private Empuje empuje;
    [SerializeField] private AtaqueJugador ataque;

    private Rigidbody2D rb;
    private Collider2D miCollider;
    private ContactFilter2D filtroColisionSolida;
    private readonly RaycastHit2D[] bufferHits = new RaycastHit2D[8];

    private Vector2 inputMov;
    private Vector2 ultimaDir = Vector2.down;
    private Vector2 dirDash = Vector2.down;

    private float velBase;
    private bool dasheando;
    private bool puedeDashear = true;
    private bool encadenado;
    private Sprite spriteForzadoEncadenado;
    private AnimationClip clipForzadoEncadenado;

    private float tDash;
    private float tInvulnerableDash;
    private float tCdDash;
    private float tResidual;
    private string animActual;

    public bool EstaDasheando => dasheando;
    public bool EstaEncadenado => encadenado;
    public bool EsInvulnerablePorDash => invulnerableEnDash && tInvulnerableDash > 0f;
    public Vector2 UltimaDireccion => ultimaDir;

    void Awake()
    {
        Instancia = this;
        TryGetComponent(out rb);
        TryGetComponent(out miCollider);

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        filtroColisionSolida = new ContactFilter2D();
        filtroColisionSolida.useTriggers = false;
        filtroColisionSolida.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        filtroColisionSolida.useLayerMask = true;

        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
        if (!anim) anim = GetComponentInChildren<Animator>();
        if (!vida) TryGetComponent(out vida);
        if (!empuje) TryGetComponent(out empuje);
        if (!ataque) TryGetComponent(out ataque);
        if (!audioEntidad) TryGetComponent(out audioEntidad);

        velBase = vel;
    }

    public void NotificarSonidoGolpe()
    {
        if (audioEntidad != null) audioEntidad.ReproducirGolpe();
    }

    public void CambiarVelocidad(float nuevaVel) => vel = nuevaVel;
    public void RestaurarVelocidad() => vel = velBase;

    public void EstablecerDireccion(Vector2 nuevaDir)
    {
        if (encadenado || MenuPausa.EstaPausado) return;
        if (nuevaDir.sqrMagnitude > 0.01f)
        {
            ultimaDir = nuevaDir.normalized;
            ActualizarVolteoForzado();
        }
    }

    public void EstablecerEstadoEncadenado(bool activo, Sprite spriteEncadenado = null, AnimationClip clipEncadenado = null)
    {
        encadenado = activo;
        spriteForzadoEncadenado = spriteEncadenado;
        clipForzadoEncadenado = clipEncadenado;

        if (activo)
        {
            dasheando = false;
            tDash = 0f;
            inputMov = Vector2.zero;
            SetVelocity(Vector2.zero);

            if (clipForzadoEncadenado != null && anim != null)
            {
                if (sprite != null) sprite.flipX = false;
                anim.enabled = true;
                anim.Play(clipForzadoEncadenado.name, -1, 0f);
                animActual = clipForzadoEncadenado.name;
            }
            else if (spriteForzadoEncadenado != null && sprite != null)
            {
                sprite.flipX = false;
                if (anim != null) anim.enabled = false;
                sprite.sprite = spriteForzadoEncadenado;
            }
            else
            {
                ForzarAnimacionIdle();
            }
        }
        else
        {
            if (anim != null) anim.enabled = true;
            animActual = string.Empty;
            ActualizarAnimaciones();
        }
    }

    private void ForzarAnimacionIdle()
    {
        if (!anim) return;
        anim.enabled = true;

        bool esHorizontal = Mathf.Abs(ultimaDir.x) >= Mathf.Abs(ultimaDir.y);
        if (sprite != null)
        {
            sprite.flipX = esHorizontal && ultimaDir.x < 0f;
        }

        AnimationClip clipIdle = esHorizontal ? aIdleRight : (ultimaDir.y > 0f ? aIdleUp : aIdleDown);
        if (clipIdle != null)
        {
            anim.Play(clipIdle.name, -1, 0f);
            animActual = clipIdle.name;
        }
    }

    public void ForzarDashInmediato()
    {
        if (encadenado || MenuPausa.EstaPausado) return;
        IniciarDash();
    }

    void OnMove(InputValue value)
    {
        if (encadenado || MenuPausa.EstaPausado)
        {
            inputMov = Vector2.zero;
            return;
        }

        inputMov = value.Get<Vector2>();
        if (inputMov.sqrMagnitude > 0.01f && !dasheando && (ataque == null || !ataque.EstaAtacando))
        {
            ultimaDir = inputMov.normalized;
        }
    }

    void OnDash(InputValue value)
    {
        if (MenuPausa.EstaPausado || Time.frameCount == MenuPausa.FrameDespausa) return;

        if (value.isPressed)
        {
            IntentarDashInputSystem();
        }
    }

    private void IntentarDashInputSystem()
    {
        if (encadenado || !puedeDashear || dasheando || MenuPausa.EstaPausado || Time.frameCount == MenuPausa.FrameDespausa) return;
        IniciarDash();
    }

    void Update()
    {
        if (MenuPausa.EstaPausado)
        {
            LimpiarEntradasPorPausa();
            return;
        }

        if (audioEntidad != null && vida != null)
        {
            bool pocaVidaActiva = vida.VidaActual > 0 && vida.VidaActual <= umbralPocaVida;
            audioEntidad.ControlarLoopPocaVida(pocaVidaActiva);
        }

        if (encadenado)
        {
            if (clipForzadoEncadenado == null && spriteForzadoEncadenado != null && sprite != null)
            {
                sprite.sprite = spriteForzadoEncadenado;
            }
            return;
        }

        ChequearInputTecladoDirecto();

        if (inputMov.sqrMagnitude > 0.01f && !dasheando && (ataque == null || !ataque.EstaAtacando))
        {
            ultimaDir = inputMov.normalized;
        }

        ActualizarTimers(Time.deltaTime);
        ActualizarVolteoSprite();
        ActualizarAnimaciones();
    }

    private void ChequearInputTecladoDirecto()
    {
        if (MenuPausa.EstaPausado) return;

        var kb = Keyboard.current;
        var gp = Gamepad.current;

        bool bloqueadoPorDespausa = Time.frameCount == MenuPausa.FrameDespausa;

        bool teclaDashPresionada = !bloqueadoPorDespausa &&
                                   ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame)) ||
                                   (gp != null && (gp.rightShoulder.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame)));

        if (teclaDashPresionada && puedeDashear && !dasheando && !encadenado)
        {
            IniciarDash();
        }

        // Solo WASD para movimiento (las flechas son exclusivamente para atacar)
        if (kb != null && !dasheando && !encadenado)
        {
            Vector2 tecladoDir = Vector2.zero;
            if (kb.wKey.isPressed) tecladoDir.y += 1f;
            if (kb.sKey.isPressed) tecladoDir.y -= 1f;
            if (kb.dKey.isPressed) tecladoDir.x += 1f;
            if (kb.aKey.isPressed) tecladoDir.x -= 1f;

            if (tecladoDir.sqrMagnitude > 0.01f)
            {
                inputMov = tecladoDir.normalized;
                if (ataque == null || !ataque.EstaAtacando)
                {
                    ultimaDir = inputMov;
                }
            }
            else if (gp == null || gp.leftStick.ReadValue().sqrMagnitude < 0.04f)
            {
                inputMov = Vector2.zero;
            }
        }
    }

    private void IniciarDash()
    {
        if (MenuPausa.EstaPausado) return;

        dasheando = true;
        puedeDashear = false;
        tDash = durDash;
        tCdDash = cdDash;
        tResidual = 0f;

        if (audioEntidad != null)
        {
            audioEntidad.ReproducirDash();
        }

        dirDash = inputMov.sqrMagnitude > 0.01f ? inputMov.normalized : ultimaDir;

        if (ataque == null || !ataque.EstaAtacando)
        {
            ultimaDir = dirDash;
        }

        if (invulnerableEnDash && durInvulnerableDash > 0f)
        {
            tInvulnerableDash = durInvulnerableDash;
            if (vida != null)
            {
                vida.ActivarInvulnerabilidad(durInvulnerableDash);
            }
        }
    }

    void FixedUpdate()
    {
        if (MenuPausa.EstaPausado || encadenado)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        if (empuje != null && empuje.EstaEmpujado && !dasheando) return;

        if (dasheando)
        {
            if (inputMov.sqrMagnitude > 0.01f)
            {
                dirDash = Vector2.Lerp(dirDash, inputMov.normalized, controlEnDash * Time.fixedDeltaTime).normalized;
                if (ataque == null || !ataque.EstaAtacando)
                {
                    ultimaDir = dirDash;
                }
            }

            Vector2 velSegura = CalcularVelocidadSeguraAntiTunel(dirDash, velDash, Time.fixedDeltaTime);
            SetVelocity(velSegura);
            return;
        }

        Vector2 obj = inputMov * vel;
        float tasa = inputMov.sqrMagnitude > 0.01f ? acel : desacel;
        Vector2 velActual = GetVelocity();
        Vector2 velMov = Vector2.MoveTowards(velActual, obj, tasa * Time.fixedDeltaTime);

        if (velMov.sqrMagnitude > 0.01f)
        {
            velMov = CalcularVelocidadSeguraAntiTunel(velMov.normalized, velMov.magnitude, Time.fixedDeltaTime);
        }

        SetVelocity(velMov);
    }

    private Vector2 CalcularVelocidadSeguraAntiTunel(Vector2 direccion, float rapidez, float dt)
    {
        if (rapidez <= 0.001f || dt <= 0f) return Vector2.zero;

        float distPaso = rapidez * dt;

        if (!BuscarObstaculoMasCercano(direccion, distPaso + margenSeguridadPared, out RaycastHit2D hitPrincipal))
        {
            return direccion * rapidez;
        }

        float distLibre = Mathf.Max(0f, hitPrincipal.distance - margenSeguridadPared);

        if (distLibre > 0.01f)
        {
            return direccion * (distLibre / dt);
        }

        Vector2 tangente = new Vector2(-hitPrincipal.normal.y, hitPrincipal.normal.x);
        float proyeccionDeslizamiento = Vector2.Dot(direccion, tangente);

        if (Mathf.Abs(proyeccionDeslizamiento) > 0.1f)
        {
            Vector2 dirDesliz = (tangente * Mathf.Sign(proyeccionDeslizamiento)).normalized;
            float rapidezDesliz = rapidez * Mathf.Abs(proyeccionDeslizamiento);
            float distDesliz = rapidezDesliz * dt;

            if (!BuscarObstaculoMasCercano(dirDesliz, distDesliz + margenSeguridadPared, out RaycastHit2D hitDesliz))
            {
                return dirDesliz * rapidezDesliz;
            }

            float libreDesliz = Mathf.Max(0f, hitDesliz.distance - margenSeguridadPared);
            return dirDesliz * (libreDesliz / dt);
        }

        return Vector2.zero;
    }

    private bool BuscarObstaculoMasCercano(Vector2 direccion, float distancia, out RaycastHit2D hitMasCercano)
    {
        hitMasCercano = default;
        int cantidad = rb.Cast(direccion, filtroColisionSolida, bufferHits, distancia);
        if (cantidad == 0) return false;

        float menorDist = float.MaxValue;
        bool encontrado = false;

        for (int i = 0; i < cantidad; i++)
        {
            RaycastHit2D h = bufferHits[i];
            if (h.collider == null || h.collider == miCollider || h.collider.isTrigger) continue;

            if (miCollider != null && Physics2D.GetIgnoreCollision(miCollider, h.collider)) continue;

            if (Vector2.Dot(h.normal, direccion) >= -0.01f) continue;

            if (h.distance < menorDist)
            {
                menorDist = h.distance;
                hitMasCercano = h;
                encontrado = true;
            }
        }

        return encontrado;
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

    private void ActualizarTimers(float dt)
    {
        if (dasheando)
        {
            tDash -= dt;
            if (tDash <= 0f)
            {
                dasheando = false;
            }
        }

        if (tInvulnerableDash > 0f)
        {
            tInvulnerableDash -= dt;
        }

        bool generarResidual = usarImagenResidual && (dasheando || EsInvulnerablePorDash || (vida != null && vida.EsInvulnerable));
        if (generarResidual)
        {
            tResidual -= dt;
            if (tResidual <= 0f)
            {
                CrearImagenResidual();
                tResidual = intervaloResidual;
            }
        }
        else
        {
            tResidual = 0f;
        }

        if (!puedeDashear)
        {
            tCdDash -= dt;
            if (tCdDash <= 0f)
            {
                puedeDashear = true;
            }
        }
    }

    private void CrearImagenResidual()
    {
        if (!sprite || !sprite.sprite) return;

        GameObject obj = new GameObject("Residual");
        obj.transform.SetPositionAndRotation(sprite.transform.position, sprite.transform.rotation);
        obj.transform.localScale = sprite.transform.lossyScale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite.sprite;
        sr.flipX = sprite.flipX;
        sr.sortingLayerID = sprite.sortingLayerID;
        sr.sortingOrder = sprite.sortingOrder - 1;
        if (sprite.sharedMaterial != null) sr.sharedMaterial = sprite.sharedMaterial;

        ImagenResidual ir = obj.AddComponent<ImagenResidual>();
        ir.Configurar(duracionResidual, colorResidual);
    }

    private void ActualizarVolteoSprite()
    {
        if (!sprite || encadenado || MenuPausa.EstaPausado) return;
        if (ataque != null && ataque.EstaAtacando) return;

        ActualizarVolteoForzado();
    }

    private void ActualizarVolteoForzado()
    {
        if (!sprite || encadenado || MenuPausa.EstaPausado) return;

        Vector2 dirRef = dasheando ? dirDash : ultimaDir;

        if (Mathf.Abs(dirRef.x) >= Mathf.Abs(dirRef.y))
        {
            sprite.flipX = dirRef.x < 0f;
        }
        else
        {
            sprite.flipX = false;
        }
    }

    private void ActualizarAnimaciones()
    {
        if (!anim || encadenado || MenuPausa.EstaPausado) return;
        if (ataque != null && ataque.EstaAtacando)
        {
            animActual = string.Empty;
            return;
        }

        bool moviendo = inputMov.sqrMagnitude > 0.01f;
        Vector2 dirRef = dasheando ? dirDash : ultimaDir;
        bool esHorizontal = Mathf.Abs(dirRef.x) >= Mathf.Abs(dirRef.y);

        AnimationClip clip = null;

        if (dasheando)
        {
            if (esHorizontal) clip = aDashRight != null ? aDashRight : aMoveRight;
            else clip = dirRef.y > 0f ? (aDashUp != null ? aDashUp : aMoveUp) : (aDashDown != null ? aDashDown : aMoveDown);
        }
        else if (moviendo)
        {
            if (esHorizontal) clip = aMoveRight;
            else clip = dirRef.y > 0f ? aMoveUp : aMoveDown;
        }
        else
        {
            if (esHorizontal) clip = aIdleRight;
            else clip = dirRef.y > 0f ? aIdleUp : aIdleDown;
        }

        if (clip != null && animActual != clip.name)
        {
            anim.Play(clip.name);
            animActual = clip.name;
        }
    }

    public void LimpiarEntradasPorPausa()
    {
        inputMov = Vector2.zero;
        if (rb != null) SetVelocity(Vector2.zero);
    }
}
