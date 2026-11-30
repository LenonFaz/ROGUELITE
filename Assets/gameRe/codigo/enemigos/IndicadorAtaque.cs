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
    [SerializeField, Range(0.01f, 0.12f)] private float grosorBorde = 0.035f;
    [SerializeField] private bool pulsoDeGrosor = true;
    [SerializeField] private bool teñirSpritePrincipal = false;
    [SerializeField, Range(0f, 0.8f)] private float intensidadTinteSprite = 0.25f;

    private SpriteRenderer srPrincipal;
    private readonly SpriteRenderer[] capasContorno = new SpriteRenderer[8];
    private Transform contenedorContorno;
    private Color colorOriginalPrincipal = Color.white;
    private Coroutine rutina;
    private bool contornoCreado;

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
        srPrincipal = GetComponentInChildren<SpriteRenderer>();
        if (srPrincipal != null)
        {
            colorOriginalPrincipal = srPrincipal.color;
        }
        CrearContorno();
    }

    private void CrearContorno()
    {
        if (contornoCreado) return;
        if (srPrincipal == null) srPrincipal = GetComponentInChildren<SpriteRenderer>();
        if (srPrincipal == null) return;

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

        for (int i = 0; i < 8; i++)
        {
            GameObject capa = new GameObject($"Borde_{i}");
            capa.transform.SetParent(contenedorContorno, false);
            capa.transform.localPosition = (Vector3)(direccionesContorno[i] * grosorBorde);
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
            t += Time.deltaTime;
            float progreso = Mathf.Clamp01(t / duracion);

            float freqActual = acelerarAlFinal
                ? velocidadParpadeo * Mathf.Lerp(0.85f, 1.45f, progreso)
                : velocidadParpadeo;

            // Ciclo triangular [0..1] cuantizado en pasos discretos (sin interpolación suave)
            float fase = Mathf.PingPong(t * freqActual * 0.35f, 1f);
            int indicePaso = Mathf.Min(pasos - 1, Mathf.FloorToInt(fase * pasos));
            float valorStep = indicePaso / (float)(pasos - 1);

            bool visibleEnEstePaso = valorStep > 0.001f || opacidadMinimaPaso > 0.001f;

            float grosorActual = grosorBorde * multiplicadorEscala;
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
                sr.transform.localPosition = (Vector3)(direccionesContorno[i] * grosorActual);
                sr.color = colorBorde;
            }

            if (teñirSpritePrincipal)
            {
                srPrincipal.color = Color.Lerp(colorOriginalPrincipal, colorBaseAviso, valorStep * intensidadTinteSprite);
            }

            yield return null;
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
