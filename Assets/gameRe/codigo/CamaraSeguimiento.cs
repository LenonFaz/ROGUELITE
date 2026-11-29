using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CamaraSeguimiento : MonoBehaviour
{
    public static CamaraSeguimiento Instancia { get; private set; }

    [Header("Seguimiento")]
    [SerializeField] private Transform objetivo;
    [SerializeField, Min(0.1f)] private float velocidadSeguimiento = 8f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Zoom de Sala e Impactos")]
    [SerializeField, Min(1f)] private float zoomPorDefecto = 5f;
    [SerializeField, Min(0.1f)] private float velocidadZoom = 5f;
    [SerializeField, Min(1f)] private float velocidadRecuperacionPunchZoom = 8f;

    private Camera cam;
    private Collider2D limitesActuales;
    private float zoomObjetivo;
    private float offsetPunchZoom;
    private Vector3 posBase;
    private bool posicionInicializada;

    void Awake()
    {
        Instancia = this;
        TryGetComponent(out cam);

        if (cam != null && cam.orthographic)
        {
            zoomPorDefecto = cam.orthographicSize;
        }

        zoomObjetivo = zoomPorDefecto;
        posBase = transform.position;
    }

    void Start()
    {
        BuscarObjetivo();

        if (objetivo != null)
        {
            posBase = CalcularPosicionConLimites(objetivo.position + offset);
            transform.position = posBase;
            posicionInicializada = true;
        }
    }

    private void BuscarObjetivo()
    {
        if (objetivo != null) return;

        if (Jugador.Instancia != null)
        {
            objetivo = Jugador.Instancia.transform;
        }
        else
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) objetivo = p.transform;
        }
    }

    public void EstablecerLimitesSala(Collider2D nuevosLimites, bool ajustarZoom = false, float zoomPersonalizado = 0f)
    {
        limitesActuales = nuevosLimites;

        if (ajustarZoom)
        {
            zoomObjetivo = zoomPersonalizado > 0f ? zoomPersonalizado : zoomPorDefecto;
        }
        else
        {
            zoomObjetivo = zoomPorDefecto;
        }
    }

    public void LimpiarLimitesSala()
    {
        limitesActuales = null;
        zoomObjetivo = zoomPorDefecto;
    }

    public void AplicarPunchZoom(float cantidadAcercamiento, float velocidadRecuperacion = -1f)
    {
        offsetPunchZoom = -Mathf.Abs(cantidadAcercamiento);
        if (velocidadRecuperacion > 0f)
        {
            velocidadRecuperacionPunchZoom = velocidadRecuperacion;
        }
    }

    void LateUpdate()
    {
        if (objetivo == null)
        {
            BuscarObjetivo();
            if (objetivo == null) return;
        }

        if (cam != null && cam.orthographic)
        {
            offsetPunchZoom = Mathf.Lerp(offsetPunchZoom, 0f, velocidadRecuperacionPunchZoom * Time.deltaTime);
            float zoomBaseActual = Mathf.Lerp(cam.orthographicSize - offsetPunchZoom, zoomObjetivo, velocidadZoom * Time.deltaTime);
            cam.orthographicSize = Mathf.Max(0.5f, zoomBaseActual + offsetPunchZoom);
        }

        Vector3 destino = CalcularPosicionConLimites(objetivo.position + offset);

        if (!posicionInicializada)
        {
            posBase = destino;
            posicionInicializada = true;
        }
        else
        {
            posBase = Vector3.Lerp(posBase, destino, velocidadSeguimiento * Time.deltaTime);
        }

        Vector3 offsetShake = GestorGameFeel.Instancia != null
            ? GestorGameFeel.Instancia.OffsetSacudidaActual
            : Vector3.zero;

        transform.position = posBase + offsetShake;
    }

    private Vector3 CalcularPosicionConLimites(Vector3 posDeseada)
    {
        posDeseada.z = offset.z;

        if (limitesActuales == null || cam == null || !cam.orthographic)
        {
            return posDeseada;
        }

        Bounds b = limitesActuales.bounds;
        float mitadAlto = cam.orthographicSize;
        float mitadAncho = mitadAlto * cam.aspect;

        float minX = b.min.x + mitadAncho;
        float maxX = b.max.x - mitadAncho;
        float minY = b.min.y + mitadAlto;
        float maxY = b.max.y - mitadAlto;

        posDeseada.x = minX > maxX ? b.center.x : Mathf.Clamp(posDeseada.x, minX, maxX);
        posDeseada.y = minY > maxY ? b.center.y : Mathf.Clamp(posDeseada.y, minY, maxY);

        return posDeseada;
    }
}
