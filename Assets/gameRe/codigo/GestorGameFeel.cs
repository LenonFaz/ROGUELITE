using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GestorGameFeel : MonoBehaviour
{
    public static GestorGameFeel Instancia { get; private set; }

    [Header("Shake y Zoom al Golpear al Jugador")]
    [SerializeField, Range(0f, 1.5f)] private float fuerzaShakeDanioJugador = 0.65f;
    [SerializeField, Min(0f)] private float intensidadZoomDanioJugador = 0.65f;
    [SerializeField, Min(1f)] private float velocidadRecuperacionZoom = 8f;

    [Header("Marco Ondulante de Daño (Bordes de Pantalla)")]
    [SerializeField] private bool usarMarcoOndulanteDanio = true;
    [SerializeField] private Color colorMarcoDanio = new Color(0.92f, 0.08f, 0.14f, 0.9f);
    [SerializeField, Min(4f)] private float grosorMarcoPixeles = 42f;
    [SerializeField, Min(0f)] private float amplitudOndaPixeles = 18f;
    [SerializeField, Min(0.5f)] private float frecuenciaOnda = 10f;
    [SerializeField, Min(0.5f)] private float velocidadOnda = 9f;
    [SerializeField, Min(0.05f)] private float duracionVisibleMarco = 0.4f;
    [SerializeField, Min(0.1f)] private float duracionSalidaFueraCamara = 0.6f;

    [Header("Screen Shake por Impactos y Puertas")]
    [SerializeField, Min(0.05f)] private float magnitudMaximaShake = 0.45f;
    [SerializeField, Min(0.5f)] private float decaimientoTrauma = 2.6f;

    [Header("Temblor Progresivo por Barra de Luz")]
    [SerializeField] private bool temblorPorBarraDeLuz = true;
    [SerializeField, Range(0f, 0.9f)] private float umbralMinimoLuz = 0.15f;
    [SerializeField, Min(0f)] private float intensidadMaximaTemblorLuz = 0.12f;
    [SerializeField, Range(1f, 4f)] private float curvaProgresionLuz = 2f;

    public Vector3 OffsetSacudidaActual { get; private set; }

    private float traumaActual;
    private GameObject objCanvasFeedback;
    private MarcoOndulanteUI marcoUI;
    private Coroutine rutinaMarco;
    private static Material materialParticulaCompartido;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AsegurarInstanciaEnEscena()
    {
        if (Instancia != null) return;
        GestorGameFeel existente = FindFirstObjectByType<GestorGameFeel>();
        if (existente != null) return;

        GameObject go = new GameObject("GestorGameFeel (Auto)");
        go.AddComponent<GestorGameFeel>();
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += AlCargarEscena;

        if (usarMarcoOndulanteDanio)
        {
            ReconstruirOverlayMarco();
        }
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (rutinaMarco != null)
        {
            StopCoroutine(rutinaMarco);
            rutinaMarco = null;
        }

        if (usarMarcoOndulanteDanio)
        {
            ReconstruirOverlayMarco();
        }
    }

    private void ReconstruirOverlayMarco()
    {
        if (objCanvasFeedback != null)
        {
            Destroy(objCanvasFeedback);
            objCanvasFeedback = null;
            marcoUI = null;
        }

        objCanvasFeedback = new GameObject("CanvasFeedbackDanio", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        objCanvasFeedback.transform.SetParent(transform, false);

        Canvas canvas = objCanvasFeedback.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;

        CanvasScaler scaler = objCanvasFeedback.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject objMarco = new GameObject("MarcoOndulanteDanio", typeof(RectTransform), typeof(CanvasRenderer), typeof(MarcoOndulanteUI));
        objMarco.transform.SetParent(objCanvasFeedback.transform, false);

        RectTransform rt = objMarco.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        marcoUI = objMarco.GetComponent<MarcoOndulanteUI>();
        marcoUI.raycastTarget = false;
        marcoUI.color = colorMarcoDanio;
        marcoUI.ActualizarParametros(grosorMarcoPixeles, amplitudOndaPixeles, frecuenciaOnda, velocidadOnda, 1f);
        marcoUI.gameObject.SetActive(false);
    }

    void Update()
    {
        Vector3 offsetTotal = Vector3.zero;

        if (traumaActual > 0f)
        {
            traumaActual = Mathf.Max(0f, traumaActual - decaimientoTrauma * Time.unscaledDeltaTime);
            float shake = traumaActual * traumaActual * magnitudMaximaShake;
            offsetTotal += new Vector3(
                Random.Range(-1f, 1f) * shake,
                Random.Range(-1f, 1f) * shake,
                0f
            );
        }

        if (temblorPorBarraDeLuz && GestorLuz.Instancia != null && Time.timeScale > 0.1f)
        {
            float pctLuz = GestorLuz.Instancia.PorcentajeLuz;
            if (pctLuz > umbralMinimoLuz)
            {
                float t = Mathf.InverseLerp(umbralMinimoLuz, 1f, pctLuz);
                float mag = intensidadMaximaTemblorLuz * Mathf.Pow(t, curvaProgresionLuz);
                offsetTotal += new Vector3(
                    Random.Range(-1f, 1f) * mag,
                    Random.Range(-1f, 1f) * mag,
                    0f
                );
            }
        }

        OffsetSacudidaActual = offsetTotal;
    }

    public void SacudirCamara(float cantidadTrauma)
    {
        traumaActual = Mathf.Clamp01(traumaActual + cantidadTrauma);
    }

    public void RegistrarGolpeAlJugador()
    {
        SacudirCamara(fuerzaShakeDanioJugador);

        if (intensidadZoomDanioJugador > 0f && CamaraSeguimiento.Instancia != null)
        {
            CamaraSeguimiento.Instancia.AplicarPunchZoom(intensidadZoomDanioJugador, velocidadRecuperacionZoom);
        }

        if (usarMarcoOndulanteDanio)
        {
            if (marcoUI == null || objCanvasFeedback == null)
            {
                ReconstruirOverlayMarco();
            }

            if (rutinaMarco != null) StopCoroutine(rutinaMarco);
            rutinaMarco = StartCoroutine(RutinaMarcoOndulante());
        }
    }

    private IEnumerator RutinaMarcoOndulante()
    {
        marcoUI.color = colorMarcoDanio;
        marcoUI.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        marcoUI.SetAllDirty();

        float tEntrada = 0f;
        float durEntrada = 0.08f;
        while (tEntrada < durEntrada)
        {
            tEntrada += Time.unscaledDeltaTime;
            float salidaNorm = 1f - Mathf.Clamp01(tEntrada / durEntrada);
            marcoUI.ActualizarParametros(grosorMarcoPixeles, amplitudOndaPixeles, frecuenciaOnda, velocidadOnda, salidaNorm);
            yield return null;
        }

        float tVisible = 0f;
        while (tVisible < duracionVisibleMarco)
        {
            tVisible += Time.unscaledDeltaTime;
            marcoUI.ActualizarParametros(grosorMarcoPixeles, amplitudOndaPixeles, frecuenciaOnda, velocidadOnda, 0f);
            yield return null;
        }

        float tSalida = 0f;
        float durSalida = Mathf.Max(0.05f, duracionSalidaFueraCamara);
        while (tSalida < durSalida)
        {
            tSalida += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(tSalida / durSalida);
            float salidaSuave = p * p;
            marcoUI.ActualizarParametros(grosorMarcoPixeles, amplitudOndaPixeles, frecuenciaOnda, velocidadOnda, salidaSuave);
            yield return null;
        }

        if (marcoUI != null)
        {
            marcoUI.gameObject.SetActive(false);
        }
        rutinaMarco = null;
    }

    public void GenerarChorroSangre(Vector3 posicion, Vector2 direccionSalida, Color colorSangre, int cantidad = 14, float fuerza = 1f)
    {
        if (materialParticulaCompartido == null)
        {
            Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s != null) materialParticulaCompartido = new Material(s);
        }

        if (direccionSalida.sqrMagnitude < 0.001f)
        {
            direccionSalida = Vector2.up;
        }
        direccionSalida.Normalize();

        GameObject obj = new GameObject("ChorroSangre");
        obj.transform.position = posicion;
        float angulo = Mathf.Atan2(direccionSalida.y, direccionSalida.x) * Mathf.Rad2Deg;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, angulo);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ParticleSystemRenderer psr = obj.GetComponent<ParticleSystemRenderer>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (materialParticulaCompartido != null) psr.sharedMaterial = materialParticulaCompartido;
        psr.sortingOrder = 45;

        var main = ps.main;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f * fuerza, 9.5f * fuerza);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
        main.startColor = colorSangre;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)cantidad) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 26f;
        shape.radius = 0.06f;
        shape.rotation = new Vector3(0f, 90f, 0f);

        var limitVel = ps.limitVelocityOverLifetime;
        limitVel.enabled = true;
        limitVel.dampen = 0.32f;
        limitVel.limit = 0.4f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f));

        ps.Play();
        Destroy(obj, 0.7f);
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
        }
    }

    private class MarcoOndulanteUI : MaskableGraphic
    {
        private float grosor = 42f;
        private float amplitud = 18f;
        private float frecuencia = 10f;
        private float velocidad = 9f;
        private float progresoFuera = 1f;

        private readonly UIVertex[] quadBuffer = new UIVertex[4];

        public void ActualizarParametros(float nuevoGrosor, float nuevaAmplitud, float nuevaFrecuencia, float nuevaVelocidad, float nuevoProgresoFuera)
        {
            grosor = nuevoGrosor;
            amplitud = nuevaAmplitud;
            frecuencia = nuevaFrecuencia;
            velocidad = nuevaVelocidad;
            progresoFuera = Mathf.Clamp01(nuevoProgresoFuera);
            SetVerticesDirty();
        }

        void Update()
        {
            if (isActiveAndEnabled && progresoFuera < 1f)
            {
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (progresoFuera >= 0.999f) return;

            Rect r = GetPixelAdjustedRect();
            if (r.width <= 1f || r.height <= 1f) return;

            float tiempo = Time.unscaledTime * velocidad;
            float alcanceMaximo = grosor + amplitud;
            float desplazamientoExterior = progresoFuera * alcanceMaximo;

            int segH = 64;
            int segV = 36;
            Color32 col = color;

            // Borde Superior
            for (int i = 0; i < segH; i++)
            {
                float t0 = i / (float)segH;
                float t1 = (i + 1) / (float)segH;
                float x0 = Mathf.Lerp(r.xMin, r.xMax, t0);
                float x1 = Mathf.Lerp(r.xMin, r.xMax, t1);

                float yExt = r.yMax + desplazamientoExterior;
                float yInt0 = yExt - grosor - (Mathf.Sin(t0 * frecuencia * Mathf.PI + tiempo) * 0.5f + 0.5f) * amplitud;
                float yInt1 = yExt - grosor - (Mathf.Sin(t1 * frecuencia * Mathf.PI + tiempo) * 0.5f + 0.5f) * amplitud;

                AgregarQuad(vh, new Vector2(x0, yInt0), new Vector2(x0, yExt), new Vector2(x1, yExt), new Vector2(x1, yInt1), col);
            }

            // Borde Inferior
            for (int i = 0; i < segH; i++)
            {
                float t0 = i / (float)segH;
                float t1 = (i + 1) / (float)segH;
                float x0 = Mathf.Lerp(r.xMin, r.xMax, t0);
                float x1 = Mathf.Lerp(r.xMin, r.xMax, t1);

                float yExt = r.yMin - desplazamientoExterior;
                float yInt0 = yExt + grosor + (Mathf.Sin(t0 * frecuencia * Mathf.PI - tiempo) * 0.5f + 0.5f) * amplitud;
                float yInt1 = yExt + grosor + (Mathf.Sin(t1 * frecuencia * Mathf.PI - tiempo) * 0.5f + 0.5f) * amplitud;

                AgregarQuad(vh, new Vector2(x0, yExt), new Vector2(x0, yInt0), new Vector2(x1, yInt1), new Vector2(x1, yExt), col);
            }

            // Borde Izquierdo
            for (int i = 0; i < segV; i++)
            {
                float t0 = i / (float)segV;
                float t1 = (i + 1) / (float)segV;
                float y0 = Mathf.Lerp(r.yMin, r.yMax, t0);
                float y1 = Mathf.Lerp(r.yMin, r.yMax, t1);

                float xExt = r.xMin - desplazamientoExterior;
                float xInt0 = xExt + grosor + (Mathf.Sin(t0 * frecuencia * Mathf.PI + tiempo * 1.1f) * 0.5f + 0.5f) * amplitud;
                float xInt1 = xExt + grosor + (Mathf.Sin(t1 * frecuencia * Mathf.PI + tiempo * 1.1f) * 0.5f + 0.5f) * amplitud;

                AgregarQuad(vh, new Vector2(xExt, y0), new Vector2(xExt, y1), new Vector2(xInt1, y1), new Vector2(xInt0, y0), col);
            }

            // Borde Derecho
            for (int i = 0; i < segV; i++)
            {
                float t0 = i / (float)segV;
                float t1 = (i + 1) / (float)segV;
                float y0 = Mathf.Lerp(r.yMin, r.yMax, t0);
                float y1 = Mathf.Lerp(r.yMin, r.yMax, t1);

                float xExt = r.xMax + desplazamientoExterior;
                float xInt0 = xExt - grosor - (Mathf.Sin(t0 * frecuencia * Mathf.PI - tiempo * 1.1f) * 0.5f + 0.5f) * amplitud;
                float xInt1 = xExt - grosor - (Mathf.Sin(t1 * frecuencia * Mathf.PI - tiempo * 1.1f) * 0.5f + 0.5f) * amplitud;

                AgregarQuad(vh, new Vector2(xInt0, y0), new Vector2(xInt1, y1), new Vector2(xExt, y1), new Vector2(xExt, y0), col);
            }
        }

        private void AgregarQuad(VertexHelper vh, Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3, Color32 col)
        {
            UIVertex vert = UIVertex.simpleVert;
            vert.color = col;

            vert.position = v0;
            quadBuffer[0] = vert;

            vert.position = v1;
            quadBuffer[1] = vert;

            vert.position = v2;
            quadBuffer[2] = vert;

            vert.position = v3;
            quadBuffer[3] = vert;

            vh.AddUIVertexQuad(quadBuffer);
        }
    }
}
