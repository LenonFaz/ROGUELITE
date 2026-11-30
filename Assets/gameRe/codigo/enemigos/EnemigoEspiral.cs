using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoEspiral : MonoBehaviour
{
    [Header("Movimiento y Distancia")]
    [SerializeField, Min(0.5f)] private float velocidadMovimiento = 2.6f;
    [SerializeField, Min(0.5f)] private float distanciaIdeal = 4.2f;
    [SerializeField, Min(0.2f)] private float margenDistancia = 1.0f;
    [SerializeField, Min(1f)] private float rangoDeteccion = 12f;

    [Header("Dash al Terminar Cooldown")]
    [SerializeField] private bool hacerDashAntesDeAtacar = true;
    [SerializeField, Min(2f)] private float velocidadDash = 11.5f;
    [SerializeField, Min(0.05f)] private float duracionDash = 0.18f;
    [SerializeField, Min(0.01f)] private float margenParedDash = 0.08f;
    [SerializeField] private bool usarImagenResidualDash = true;
    [SerializeField, Min(0.01f)] private float intervaloResidual = 0.035f;
    [SerializeField, Min(0.05f)] private float duracionResidual = 0.2f;
    [SerializeField] private Color colorResidual = new Color(0.65f, 0.45f, 1f, 0.55f);

    [Header("Indicador de Ataque")]
    [SerializeField] private IndicadorAtaque indicadorAtaque;
    [SerializeField] private bool usarColorPersonalizadoIndicador = false;
    [SerializeField] private Color colorIndicadorEspiral = new Color(1f, 0.35f, 0.85f, 1f);
    public UnityEvent AlPrepararAtaque;
    public UnityEvent AlDisparar;

    [Header("Patrón de Espiral")]
    [SerializeField] private GameObject prefabBala;
    [SerializeField] private Transform puntoDisparo;
    [SerializeField, Range(1, 3)] private int brazosEspiral = 1;
    [SerializeField, Min(4)] private int disparosPorEspiral = 14;
    [SerializeField, Min(0.02f)] private float intervaloEntreDisparos = 0.07f;
    [SerializeField, Range(10f, 60f)] private float pasoAngularPorDisparo = 28f;
    [SerializeField] private bool alternarSentidoGiro = true;

    [Header("Física de las Balas")]
    [SerializeField, Min(0.5f)] private float velocidadBala = 5.5f;
    [SerializeField, Range(-90f, 90f)] private float curvaturaTrayectoria = 18f;

    [Header("Tiempos de Ataque")]
    [SerializeField, Min(0.05f)] private float tiempoAnticipacion = 0.5f;
    [SerializeField, Min(0.4f)] private float cooldownEntreEspirales = 2.0f;

    [Header("Referencias Opcionales")]
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private Animator anim;
    [SerializeField] private Vida vida;
    [SerializeField] private Empuje empuje;

    private Rigidbody2D rb;
    private Collider2D miCollider;
    private ContactFilter2D filtroColisionPared;
    private readonly RaycastHit2D[] bufferHits = new RaycastHit2D[8];

    private Transform objetivo;
    private float timerCooldown;
    private bool ejecutandoSecuencia;
    private bool dasheando;
    private Vector2 dirDashActual;
    private int sentidoGiro = 1;
    private int ladoDashPreferido = 1;

    void Awake()
    {
        TryGetComponent(out rb);
        TryGetComponent(out miCollider);

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        filtroColisionPared = new ContactFilter2D();
        filtroColisionPared.useTriggers = false;
        filtroColisionPared.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        filtroColisionPared.useLayerMask = true;

        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();
        if (!anim) anim = GetComponentInChildren<Animator>();
        if (!vida) TryGetComponent(out vida);
        if (!empuje) TryGetComponent(out empuje);
        if (!indicadorAtaque) indicadorAtaque = GetComponentInChildren<IndicadorAtaque>();

        if (prefabBala == null)
        {
            Debug.LogWarning($"[EnemigoEspiral] '{name}' no tiene asignado 'Prefab Bala' en el Inspector.", this);
        }

        timerCooldown = Random.Range(0.3f, Mathf.Max(0.4f, cooldownEntreEspirales * 0.6f));
        ladoDashPreferido = Random.value > 0.5f ? 1 : -1;
    }

    void Start()
    {
        BuscarJugador();
    }

    private void BuscarJugador()
    {
        if (Jugador.Instancia != null)
        {
            objetivo = Jugador.Instancia.transform;
        }
        else
        {
            GameObject objPlayer = GameObject.FindGameObjectWithTag("Player");
            if (objPlayer != null) objetivo = objPlayer.transform;
        }
    }

    void Update()
    {
        if (vida != null && vida.VidaActual <= 0)
        {
            if (indicadorAtaque != null) indicadorAtaque.CancelarAviso();
            return;
        }

        if (objetivo == null)
        {
            BuscarJugador();
            return;
        }

        Vector2 haciaJugador = (Vector2)objetivo.position - (Vector2)transform.position;
        if (sprite != null && Mathf.Abs(haciaJugador.x) > 0.05f)
        {
            sprite.flipX = haciaJugador.x < 0f;
        }

        if (ejecutandoSecuencia) return;

        if (haciaJugador.magnitude <= rangoDeteccion)
        {
            timerCooldown -= Time.deltaTime;
            if (timerCooldown <= 0f)
            {
                StartCoroutine(RutinaDashYEspiral());
            }
        }
    }

    void FixedUpdate()
    {
        if (vida != null && vida.VidaActual <= 0)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        if (empuje != null && empuje.EstaEmpujado && !dasheando) return;

        if (dasheando)
        {
            Vector2 velDashSegura = CalcularVelocidadSeguraDash(dirDashActual, velocidadDash, Time.fixedDeltaTime);
            SetVelocity(velDashSegura);
            return;
        }

        if (ejecutandoSecuencia || objetivo == null)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        Vector2 vectorAlJugador = (Vector2)objetivo.position - (Vector2)transform.position;
        float distancia = vectorAlJugador.magnitude;

        if (distancia > rangoDeteccion)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        Vector2 dir = vectorAlJugador.normalized;
        Vector2 velocidadDeseada = Vector2.zero;

        if (distancia > distanciaIdeal + margenDistancia)
        {
            velocidadDeseada = dir * velocidadMovimiento;
        }
        else if (distancia < distanciaIdeal - margenDistancia)
        {
            velocidadDeseada = -dir * (velocidadMovimiento * 0.85f);
        }

        SetVelocity(velocidadDeseada);
    }

    private IEnumerator RutinaDashYEspiral()
    {
        ejecutandoSecuencia = true;

        if (hacerDashAntesDeAtacar && objetivo != null)
        {
            dirDashActual = ElegirDireccionDashLibre();
            if (dirDashActual.sqrMagnitude > 0.01f)
            {
                dasheando = true;
                float tDash = 0f;
                float tRes = 0f;

                while (tDash < duracionDash)
                {
                    if (vida != null && vida.VidaActual <= 0) break;

                    tDash += Time.deltaTime;
                    if (usarImagenResidualDash)
                    {
                        tRes -= Time.deltaTime;
                        if (tRes <= 0f)
                        {
                            CrearImagenResidual();
                            tRes = intervaloResidual;
                        }
                    }
                    yield return null;
                }

                dasheando = false;
                SetVelocity(Vector2.zero);
            }
        }
        else
        {
            SetVelocity(Vector2.zero);
        }

        if (tiempoAnticipacion > 0f && (vida == null || vida.VidaActual > 0))
        {
            if (indicadorAtaque != null)
            {
                if (usarColorPersonalizadoIndicador)
                    indicadorAtaque.MostrarAviso(tiempoAnticipacion, colorIndicadorEspiral);
                else
                    indicadorAtaque.MostrarAviso(tiempoAnticipacion);
            }

            AlPrepararAtaque?.Invoke();
            yield return new WaitForSeconds(tiempoAnticipacion);
        }

        if (objetivo != null && (vida == null || vida.VidaActual > 0))
        {
            AlDisparar?.Invoke();

            Vector3 origenBase = puntoDisparo != null ? puntoDisparo.position : transform.position;
            Vector2 dirInicial = ((Vector2)objetivo.position - (Vector2)origenBase).normalized;
            if (dirInicial.sqrMagnitude < 0.001f) dirInicial = Vector2.down;

            float anguloActual = Mathf.Atan2(dirInicial.y, dirInicial.x) * Mathf.Rad2Deg;
            float separacionBrazos = 360f / Mathf.Max(1, brazosEspiral);

            for (int i = 0; i < disparosPorEspiral; i++)
            {
                if (vida != null && vida.VidaActual <= 0) break;

                Vector3 origen = puntoDisparo != null ? puntoDisparo.position : transform.position;

                for (int b = 0; b < brazosEspiral; b++)
                {
                    float anguloBrazo = anguloActual + (separacionBrazos * b);
                    Vector2 dirDisparo = new Vector2(
                        Mathf.Cos(anguloBrazo * Mathf.Deg2Rad),
                        Mathf.Sin(anguloBrazo * Mathf.Deg2Rad)
                    ).normalized;

                    DispararProyectil(origen, dirDisparo, anguloBrazo);
                }

                anguloActual += pasoAngularPorDisparo * sentidoGiro;

                if (i < disparosPorEspiral - 1)
                {
                    yield return new WaitForSeconds(intervaloEntreDisparos);
                }
            }

            if (alternarSentidoGiro)
            {
                sentidoGiro *= -1;
            }
        }

        if (indicadorAtaque != null) indicadorAtaque.CancelarAviso();
        timerCooldown = cooldownEntreEspirales;
        ejecutandoSecuencia = false;
    }

    private Vector2 ElegirDireccionDashLibre()
    {
        Vector2 haciaJugador = ((Vector2)objetivo.position - (Vector2)transform.position);
        float distancia = haciaJugador.magnitude;
        Vector2 dirAlJugador = distancia > 0.01f ? haciaJugador / distancia : Vector2.down;
        Vector2 lateral = new Vector2(-dirAlJugador.y, dirAlJugador.x) * ladoDashPreferido;
        ladoDashPreferido *= -1;

        float distanciaEstimada = velocidadDash * duracionDash + 0.35f;

        Vector2[] candidatas = distancia < distanciaIdeal
            ? new Vector2[]
            {
                (lateral * 0.7f - dirAlJugador * 0.7f).normalized,
                (-lateral * 0.7f - dirAlJugador * 0.7f).normalized,
                -dirAlJugador,
                lateral,
                -lateral
            }
            : new Vector2[]
            {
                (lateral * 0.85f + dirAlJugador * 0.35f).normalized,
                (-lateral * 0.85f + dirAlJugador * 0.35f).normalized,
                lateral,
                -lateral,
                -dirAlJugador
            };

        for (int i = 0; i < candidatas.Length; i++)
        {
            if (!BuscarParedEnDireccion(candidatas[i], distanciaEstimada, out _))
            {
                return candidatas[i];
            }
        }

        return candidatas[0];
    }

    private Vector2 CalcularVelocidadSeguraDash(Vector2 direccion, float rapidez, float dt)
    {
        if (rapidez <= 0.001f || dt <= 0f) return Vector2.zero;

        float distPaso = rapidez * dt;
        if (!BuscarParedEnDireccion(direccion, distPaso + margenParedDash, out RaycastHit2D hit))
        {
            return direccion * rapidez;
        }

        float libre = Mathf.Max(0f, hit.distance - margenParedDash);
        if (libre > 0.01f)
        {
            return direccion * (libre / dt);
        }

        Vector2 tangente = new Vector2(-hit.normal.y, hit.normal.x);
        float proyeccion = Vector2.Dot(direccion, tangente);
        if (Mathf.Abs(proyeccion) > 0.15f)
        {
            Vector2 dirDesliz = (tangente * Mathf.Sign(proyeccion)).normalized;
            float rapDesliz = rapidez * Mathf.Abs(proyeccion);
            if (!BuscarParedEnDireccion(dirDesliz, rapDesliz * dt + margenParedDash, out _))
            {
                return dirDesliz * rapDesliz;
            }
        }

        return Vector2.zero;
    }

    private bool BuscarParedEnDireccion(Vector2 direccion, float distancia, out RaycastHit2D hitMasCercano)
    {
        hitMasCercano = default;
        int cantidad = rb.Cast(direccion, filtroColisionPared, bufferHits, distancia);
        if (cantidad == 0) return false;

        float menorDist = float.MaxValue;
        bool encontrado = false;

        for (int i = 0; i < cantidad; i++)
        {
            RaycastHit2D h = bufferHits[i];
            if (h.collider == null || h.collider == miCollider || h.collider.isTrigger) continue;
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

    private void CrearImagenResidual()
    {
        if (!sprite || !sprite.sprite) return;

        GameObject obj = new GameObject("ResidualEnemigo");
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

    private void DispararProyectil(Vector3 posicion, Vector2 direccion, float anguloGrados)
    {
        if (prefabBala == null) return;

        Quaternion rotacion = Quaternion.Euler(0f, 0f, anguloGrados);
        GameObject bala = Instantiate(prefabBala, posicion, rotacion);

        if (bala.TryGetComponent(out Rigidbody2D rbBala))
        {
#if UNITY_6000_0_OR_NEWER
            rbBala.linearVelocity = direccion * velocidadBala;
#else
            rbBala.velocity = direccion * velocidadBala;
#endif
            if (Mathf.Abs(curvaturaTrayectoria) > 0.1f)
            {
                TrayectoriaCurvaBala curva = bala.AddComponent<TrayectoriaCurvaBala>();
                curva.Configurar(rbBala, velocidadBala, curvaturaTrayectoria * sentidoGiro);
            }
        }
    }

    private void SetVelocity(Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    void OnDisable()
    {
        if (indicadorAtaque != null) indicadorAtaque.CancelarAviso();
        dasheando = false;
        ejecutandoSecuencia = false;
    }

    private class TrayectoriaCurvaBala : MonoBehaviour
    {
        private Rigidbody2D rb;
        private float velocidad;
        private float gradosPorSegundo;

        public void Configurar(Rigidbody2D rbObjetivo, float vel, float giroSeg)
        {
            rb = rbObjetivo;
            velocidad = vel;
            gradosPorSegundo = giroSeg;
        }

        void FixedUpdate()
        {
            if (rb == null) return;

#if UNITY_6000_0_OR_NEWER
            Vector2 velActual = rb.linearVelocity;
#else
            Vector2 velActual = rb.velocity;
#endif
            if (velActual.sqrMagnitude < 0.001f) return;

            float angulo = Mathf.Atan2(velActual.y, velActual.x) * Mathf.Rad2Deg;
            angulo += gradosPorSegundo * Time.fixedDeltaTime;

            Vector2 nuevaVel = new Vector2(
                Mathf.Cos(angulo * Mathf.Deg2Rad),
                Mathf.Sin(angulo * Mathf.Deg2Rad)
            ) * velocidad;

#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = nuevaVel;
#else
            rb.velocity = nuevaVel;
#endif
            transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        }
    }
}
