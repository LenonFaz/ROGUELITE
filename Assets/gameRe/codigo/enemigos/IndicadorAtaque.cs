using System.Collections;
using UnityEngine;

public class IndicadorAtaque : MonoBehaviour
{
    [Header("Configuración del Aviso")]
    [SerializeField] private Color colorAviso = new Color(1f, 0.85f, 0.15f, 1f);
    [SerializeField, Min(1f)] private float velocidadParpadeo = 18f;
    [SerializeField, Min(1f)] private float escalaContorno = 1.18f;

    [Header("Parpadeo en Pasos (Steps)")]
    [SerializeField, Range(2, 8)] private int pasosParpadeo = 2;
    [SerializeField, Range(0f, 0.5f)] private float opacidadMinimaPaso = 0f;
    [SerializeField] private bool acelerarAlFinal = true;

    [Header("Ajuste Fino del Borde")]
    [SerializeField] private bool usarGrosorEnPixelesDelSprite = true;
    [SerializeField, Range(0.5f, 6f)] private float grosorEnPixeles = 1.5f;
    [SerializeField, Range(0.005f, 0.12f)] private float grosorBorde = 0.035f;
    [SerializeField] private bool pulsoDeGrosor = false;
    [SerializeField] private bool teñirSpritePrincipal = false;
    [SerializeField, Range(0f, 0.8f)] private float intensidadTinteSprite = 0.25f;

    [Header("Opcional (Se detecta solo si está vacío)")]
    [SerializeField] private SpriteRenderer spriteObjetivo;

    private SpriteRenderer srPrincipal;
    private readonly SpriteRenderer[] capasContorno = new SpriteRenderer[8];
    private Transform contenedorContorno;
    private Color colorOriginalPrincipal = Color.white;
    private Coroutine rutina;
    private bool contornoCreado;
    private readonly WaitForEndOfFrame finDeFrame = new WaitForEndOfFrame();

    private static Material materialSiluetaSolida;

    private static readonly Vector2[] direccionesContorno = new Vector2[]
    {
        new Vector2( 1f,  0f),
        new Vector2(-1f,  0f),
        new Vector2( 0f,  1f),
        new Vector2( 0f, -1f),
        new Vector2( 0.7071f,  0.7071f),
        new Vector2(-0.7071f,  0.7071f),
        new Vector2( 0.7071f, -0.7071f),
        new Vector2(-0.7071f, -0.7071f)
    };

    void Awake()
    {
        ResolverSpritePrincipal();
        if (srPrincipal != null)
        {
            colorOriginalPrincipal = srPrincipal.color;
        }
        CrearContorno();
    }

    private void ResolverSpritePrincipal()
    {
        if (spriteObjetivo != null)
        {
            srPrincipal = spriteObjetivo;
            return;
        }

        // Priorizar SpriteRenderer en el mismo objeto raíz antes que hijos (como sombras o efectos)
        if (!TryGetComponent(out srPrincipal))
        {
            srPrincipal = GetComponentInChildren<SpriteRenderer>();
        }
    }

    public void EstablecerSpriteObjetivo(SpriteRenderer sr)
    {
        if (sr == null || srPrincipal == sr) return;
        srPrincipal = sr;
        colorOriginalPrincipal = srPrincipal.color;

        if (contenedorContorno != null)
        {
            contenedorContorno.SetParent(srPrincipal.transform, false);
            contenedorContorno.localPosition = Vector3.zero;
            contenedorContorno.localRotation = Quaternion.identity;
            contenedorContorno.localScale = Vector3.one;
        }
    }

    private void CrearContorno()
    {
        if (contornoCreado) return;
        if (srPrincipal == null) ResolverSpritePrincipal();
        if (srPrincipal == null) return;

        // Limpiar cualquier contenedor viejo duplicado si existiera en el prefab
        Transform viejo = srPrincipal.transform.Find("ContornoAvisoSolido");
        if (viejo != null) Destroy(viejo.gameObject);

        if (materialSiluetaSolida == null)
        {
            Shader s = Shader.Find("GUI/Text Shader");
            if (s != null) materialSiluetaSolida = new Material(s);
        }

        GameObject objContenedor = new GameObject("ContornoAvisoSolido");
        objContenedor.transform.SetParent(srPrincipal.transform, false);
        objContenedor.transform.localPosition = Vector3.zero;
        objContenedor.transform.localRotation = Quaternion.identity;
        objContenedor.transform.localScale = Vector3.one;
        contenedorContorno = objContenedor.transform;

        float grosorInicial = ObtenerGrosorBase();

        for (int i = 0; i < 8; i++)
        {
            GameObject capa = new GameObject($"Borde_{i}");
            capa.transform.SetParent(contenedorContorno, false);
            capa.transform.localPosition = CalcularOffsetLocalCompensado(direccionesContorno[i], grosorInicial);
            capa.transform.localRotation = Quaternion.identity;
            capa.transform.localScale = Vector3.one;

            SpriteRenderer sr = capa.AddComponent<SpriteRenderer>();
            if (materialSiluetaSolida != null) sr.sharedMaterial = materialSiluetaSolida;
            sr.sortingLayerID = srPrincipal.sortingLayerID;
            sr.sortingOrder = srPrincipal.sortingOrder - 1;
            sr.enabled = false;
            capasContorno[i] = sr;
        }

        contornoCreado = true;
    }

    private float ObtenerGrosorBase()
    {
        if (usarGrosorEnPixelesDelSprite && srPrincipal != null && srPrincipal.sprite != null && srPrincipal.sprite.pixelsPerUnit > 0f)
        {
            return grosorEnPixeles / srPrincipal.sprite.pixelsPerUnit;
        }
        return grosorBorde;
    }

    private Vector3 CalcularOffsetLocalCompensado(Vector2 direccion, float grosorMundo)
    {
        if (srPrincipal == null) return (Vector3)(direccion * grosorMundo);

        Vector3 escalaMundo = srPrincipal.transform.lossyScale;
        float invX = Mathf.Abs(escalaMundo.x) > 0.0001f ? 1f / Mathf.Abs(escalaMundo.x) : 1f;
        float invY = Mathf.Abs(escalaMundo.y) > 0.0001f ? 1f / Mathf.Abs(escalaMundo.y) : 1f;

        return new Vector3(
            direccion.x * grosorMundo * invX,
            direccion.y * grosorMundo * invY,
            0f
        );
    }

    public void ConfigurarColorAviso(Color nuevoColor)
    {
        colorAviso = nuevoColor;
    }

    public void MostrarAviso(float duracion)
    {
        MostrarAviso(duracion, colorAviso);
    }

    public void MostrarAviso(float duracion, Color colorPersonalizado)
    {
        if (!gameObject.activeInHierarchy || duracion <= 0f) return;
        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(RutinaParpadeo(duracion, colorPersonalizado));
    }

    public void CancelarAviso()
    {
        if (rutina != null)
        {
            StopCoroutine(rutina);
            rutina = null;
        }

        if (contornoCreado)
        {
            for (int i = 0; i < capasContorno.Length; i++)
            {
                if (capasContorno[i] != null) capasContorno[i].enabled = false;
            }
        }

        if (srPrincipal != null && teñirSpritePrincipal)
        {
            srPrincipal.color = colorOriginalPrincipal;
        }
    }

    private IEnumerator RutinaParpadeo(float duracion, Color colorBaseAviso)
    {
        if (!contornoCreado) CrearContorno();
        if (!contornoCreado || srPrincipal == null) yield break;

        colorOriginalPrincipal = srPrincipal.color;

        float t = 0f;
        float multiplicadorEscala = Mathf.Max(1f, escalaContorno / 1.18f);
        int pasos = Mathf.Max(2, pasosParpadeo);

        while (t < duracion)
        {
            // Esperar al final del frame para que Animator y flipX ya hayan actualizado el sprite exacto
            yield return finDeFrame;

            t += Time.deltaTime;
            float progreso = Mathf.Clamp01(t / duracion);

            float freqActual = acelerarAlFinal
                ? velocidadParpadeo * Mathf.Lerp(0.85f, 1.45f, progreso)
                : velocidadParpadeo;

            float fase = Mathf.PingPong(t * freqActual * 0.35f, 1f);
            int indicePaso = Mathf.Min(pasos - 1, Mathf.FloorToInt(fase * pasos));
            float valorStep = indicePaso / (float)(pasos - 1);

            bool visibleEnEstePaso = (valorStep > 0.001f || opacidadMinimaPaso > 0.001f) && srPrincipal.sprite != null;

            float grosorActual = ObtenerGrosorBase() * multiplicadorEscala;
            if (pulsoDeGrosor)
            {
                grosorActual *= Mathf.Lerp(0.85f, 1.15f, valorStep);
            }

            Color colorBorde = colorBaseAviso;
            colorBorde.a = Mathf.Lerp(opacidadMinimaPaso, colorBaseAviso.a, valorStep);

            for (int i = 0; i < capasContorno.Length; i++)
            {
                SpriteRenderer sr = capasContorno[i];
                if (sr == null) continue;

                sr.enabled = visibleEnEstePaso;
                if (!visibleEnEstePaso) continue;

                sr.sprite = srPrincipal.sprite;
                sr.flipX = srPrincipal.flipX;
                sr.flipY = srPrincipal.flipY;
                sr.sortingLayerID = srPrincipal.sortingLayerID;
                sr.sortingOrder = srPrincipal.sortingOrder - 1;
                sr.transform.localPosition = CalcularOffsetLocalCompensado(direccionesContorno[i], grosorActual);
                sr.color = colorBorde;
            }

            if (teñirSpritePrincipal)
            {
                srPrincipal.color = Color.Lerp(colorOriginalPrincipal, colorBaseAviso, valorStep * intensidadTinteSprite);
            }
        }

        for (int i = 0; i < capasContorno.Length; i++)
        {
            if (capasContorno[i] != null) capasContorno[i].enabled = false;
        }

        if (srPrincipal != null && teñirSpritePrincipal)
        {
            srPrincipal.color = colorOriginalPrincipal;
        }

        rutina = null;
    }

    void OnDisable()
    {
        CancelarAviso();
    }
}
