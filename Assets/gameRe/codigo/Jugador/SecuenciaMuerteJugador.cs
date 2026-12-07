using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Vida))]
public class SecuenciaMuerteJugador : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteJugador;
    [SerializeField] private Animator animJugador;
    [SerializeField] private AnimationClip clipMuerte;
    [SerializeField, Tooltip("Opcional: arrastra CameraPJ aquí. Si se deja vacío, la busca automáticamente.")]
    private Camera camaraObjetivo;

    [Header("Tiempos de la Secuencia")]
    [SerializeField, Min(0f)] private float pausaImpactoInicial = 0.16f;
    [SerializeField, Min(0.2f)] private float duracionDesintegracion = 1.1f;
    [SerializeField, Min(0.1f)] private float duracionPostDesintegracion = 0.4f;
    [SerializeField, Min(0.1f)] private float duracionFadeFinalNegro = 0.75f;
    [SerializeField] private Color colorFondoMuerte = Color.black;

    [Header("Juice: Haz de Luz Cenital (Detrás del Jugador)")]
    [SerializeField] private bool usarHazDeLuz = true;
    [SerializeField, Min(8)] private int pixelesPorUnidad = 32;
    [SerializeField, Min(1f)] private float anchoHazUnidades = 2.6f;
    [SerializeField, Min(4f)] private float altoHazUnidades = 14f;
    [SerializeField] private Vector2 offsetHaz = new Vector2(0f, -0.35f);
    [SerializeField] private Color colorHazExterior = new Color(0.55f, 0.82f, 1f, 0.28f);
    [SerializeField] private Color colorHazNucleo = new Color(1f, 0.97f, 0.88f, 0.65f);
    [SerializeField] private Color colorDesintegracion = new Color(1f, 0.92f, 0.55f, 1f);
    [SerializeField, Range(10, 100)] private int maxParticulasLuz = 55;

    [Header("Juice: Cámara (Zoom y Centrado)")]
    [SerializeField] private bool hacerZoomCamara = true;
    [SerializeField, Range(0.35f, 0.95f), Tooltip("0.62 acerca bastante la cámara y centra al jugador.")]
    private float factorZoomFinal = 0.62f;
    [SerializeField, Min(0f)] private float intensidadSacudidaGolpe = 0.25f;
    [SerializeField, Min(0f)] private float intensidadVibracion = 0.03f;

    [Header("Transición de Escena")]
    [SerializeField] private string nombreEscenaAlMorir;

    private Vida vida;
    private Jugador jugador;
    private AtaqueJugador ataque;
    private Rigidbody2D rb;
    private Material materialOriginalJugador;
    private bool secuenciaIniciada;

    private static Sprite spriteTelonCompartido;
    private static Material materialPixelCompartido;

    private struct ParticulaLuz
    {
        public Vector2 pos;
        public Vector2 vel;
        public float vida;
        public float vidaMax;
        public int tamPx;
    }

    void Awake()
    {
        TryGetComponent(out vida);
        TryGetComponent(out jugador);
        TryGetComponent(out ataque);
        TryGetComponent(out rb);

        if (!animJugador) animJugador = GetComponentInChildren<Animator>();

        if (!spriteJugador)
        {
            if (animJugador != null && animJugador.TryGetComponent(out SpriteRenderer srAnim))
            {
                spriteJugador = srAnim;
            }
            else
            {
                TryGetComponent(out spriteJugador);
                if (!spriteJugador) spriteJugador = GetComponentInChildren<SpriteRenderer>();
            }
        }

        if (spriteJugador != null)
        {
            materialOriginalJugador = spriteJugador.sharedMaterial;
        }

        vida.EstablecerConservarAlMorir(true);
        vida.AlMorir.AddListener(IniciarSecuenciaMuerte);
    }

    void Start()
    {
        if (camaraObjetivo == null)
        {
            camaraObjetivo = BuscarCamaraJugador();
        }

        if (GestorProgresoSalas.IntentarObtenerCheckpointEnEscenaActual(out Vector3 posCheckpoint))
        {
            transform.position = posCheckpoint;
            if (rb != null) rb.position = posCheckpoint;
        }
    }

    private Camera BuscarCamaraJugador()
    {
        if (camaraObjetivo != null) return camaraObjetivo;

        GameObject objCamPJ = GameObject.Find("CameraPJ");
        if (objCamPJ != null)
        {
            Camera c = objCamPJ.GetComponentInChildren<Camera>(true);
            if (c != null) return c;
        }

        if (Camera.main != null) return Camera.main;

        return FindFirstObjectByType<Camera>();
    }

    private void IniciarSecuenciaMuerte()
    {
        if (secuenciaIniciada) return;
        secuenciaIniciada = true;

        StartCoroutine(RutinaMuerteHelltaker());
    }

    private IEnumerator RutinaMuerteHelltaker()
    {
        if (jugador != null) jugador.enabled = false;
        if (ataque != null) ataque.enabled = false;

        if (TryGetComponent(out ImpactoJugador impacto))
        {
            impacto.StopAllCoroutines();
            impacto.enabled = false;
        }

        if (TryGetComponent(out IndicadorAtaque ind))
        {
            ind.CancelarAviso();
            ind.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (GestorLuz.Instancia != null)
        {
            GestorLuz.Instancia.EstablecerPlegariaActiva(false);
        }

        if (GestorGameFeel.Instancia != null)
        {
            GestorGameFeel.Instancia.StopAllCoroutines();
            GestorGameFeel.Instancia.enabled = false;
        }

        SpriteRenderer[] srsHijos = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srsHijos.Length; i++)
        {
            if (srsHijos[i] != null && srsHijos[i] != spriteJugador)
            {
                srsHijos[i].enabled = false;
            }
        }

        Canvas[] todosLosCanvas = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < todosLosCanvas.Length; i++)
        {
            if (todosLosCanvas[i] != null) todosLosCanvas[i].enabled = false;
        }

        Light2D[] todasLasLuces = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        bool existeLuzGlobal = false;
        for (int i = 0; i < todasLasLuces.Length; i++)
        {
            if (todasLasLuces[i] == null) continue;

            if (todasLasLuces[i].lightType == Light2D.LightType.Global)
            {
                todasLasLuces[i].enabled = true;
                todasLasLuces[i].color = Color.white;
                todasLasLuces[i].intensity = 1f;
                existeLuzGlobal = true;
            }
            else
            {
                todasLasLuces[i].enabled = false;
            }
        }

        if (!existeLuzGlobal)
        {
            GameObject objLuzGlobal = new GameObject("LuzGlobalMuerte");
            Light2D nuevaGlobal = objLuzGlobal.AddComponent<Light2D>();
            nuevaGlobal.lightType = Light2D.LightType.Global;
            nuevaGlobal.color = Color.white;
            nuevaGlobal.intensity = 1f;
        }

        Time.timeScale = 0f;

        AsegurarMaterialPixel();
        AsegurarSpriteTelon();

        Camera cam = BuscarCamaraJugador();
        Transform raizCamara = cam != null ? (cam.transform.parent != null ? cam.transform.parent : cam.transform) : null;

        int capaMasAlta = ObtenerSortingLayerMasAlta();
        SpriteRenderer telonFondo = CrearTelonPantalla("TelonNegroFondo", capaMasAlta, 30000, colorFondoMuerte, cam);

        // 1. Jugador POR DELANTE del haz de luz (30005 > 30002) y en el frame 0 de muerte
        if (spriteJugador != null)
        {
            spriteJugador.enabled = true;
            if (materialOriginalJugador != null) spriteJugador.sharedMaterial = materialOriginalJugador;
            spriteJugador.color = Color.white;
            spriteJugador.sortingLayerID = capaMasAlta;
            spriteJugador.sortingOrder = 30005;
        }

        float duracionAnim = 0.75f;
        if (animJugador != null)
        {
            animJugador.enabled = true;
            animJugador.updateMode = AnimatorUpdateMode.UnscaledTime;

            if (clipMuerte != null)
            {
                animJugador.Play(clipMuerte.name, -1, 0f);
                animJugador.speed = 0f;
                animJugador.Update(0f);
                duracionAnim = clipMuerte.length;
            }
        }

        // 2. Liberar CameraPJ (scripts de seguimiento, Cinemachine y PixelPerfectCamera)
        Vector3 posInicialCam = raizCamara != null ? raizCamara.position : Vector3.zero;
        float sizeInicialCam = 5f;
        if (cam != null && hacerZoomCamara)
        {
            LiberarControlCamara(cam);
            sizeInicialCam = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
        }

        Vector3 centroJugador = spriteJugador != null ? spriteJugador.transform.position : transform.position;
        Vector3 posObjetivoCam = new Vector3(centroJugador.x, centroJugador.y + 0.15f, posInicialCam.z);

        // Pausa breve en el impacto inicial
        float tInicial = pausaImpactoInicial;
        while (tInicial > 0f)
        {
            tInicial -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (animJugador != null) animJugador.speed = 1f;

        // 3. Crear lienzo del haz de luz (sortingOrder = 30002 -> DETRÁS del jugador)
        int ppu = Mathf.Max(8, pixelesPorUnidad);
        int anchoHazPx = Mathf.Max(24, Mathf.CeilToInt(anchoHazUnidades * ppu));
        int altoHazPx = Mathf.Max(48, Mathf.CeilToInt(altoHazUnidades * ppu));

        Texture2D texHaz = new Texture2D(anchoHazPx, altoHazPx, TextureFormat.RGBA32, false);
        texHaz.filterMode = FilterMode.Point;
        texHaz.wrapMode = TextureWrapMode.Clamp;

        Color32[] bufferHazLimpio = new Color32[anchoHazPx * altoHazPx];
        Color32[] bufferHazTrabajo = new Color32[anchoHazPx * altoHazPx];

        GameObject objHaz = new GameObject("HazLuzDetrasJugador");
        objHaz.transform.position = new Vector3(centroJugador.x + offsetHaz.x, centroJugador.y + offsetHaz.y, 0f);

        SpriteRenderer srHaz = objHaz.AddComponent<SpriteRenderer>();
        if (materialPixelCompartido != null) srHaz.sharedMaterial = materialPixelCompartido;
        srHaz.sprite = Sprite.Create(texHaz, new Rect(0, 0, anchoHazPx, altoHazPx), new Vector2(0.5f, 0.04f), ppu);
        srHaz.sortingLayerID = capaMasAlta;
        srHaz.sortingOrder = 30002;
        srHaz.enabled = usarHazDeLuz;

        List<ParticulaLuz> particulas = new List<ParticulaLuz>(maxParticulasLuz);
        WaitForEndOfFrame finDeFrame = new WaitForEndOfFrame();

        // 4. FASE A: Caída del rayo de luz + flash blanco + arranque del zoom
        float durCaidaRayo = 0.12f;
        float tRayo = 0f;
        Shader shaderSolido = Shader.Find("GUI/Text Shader");
        Material matFlash = shaderSolido != null ? new Material(shaderSolido) : null;
        if (matFlash != null && spriteJugador != null) spriteJugador.sharedMaterial = matFlash;

        while (tRayo < durCaidaRayo)
        {
            float dt = Time.unscaledDeltaTime;
            tRayo += dt;
            float p = Mathf.Clamp01(tRayo / durCaidaRayo);

            if (usarHazDeLuz)
            {
                DibujarHazAnimado(bufferHazLimpio, bufferHazTrabajo, anchoHazPx, altoHazPx, ppu, Mathf.Lerp(1.6f, 1.1f, p), p, 1.4f, particulas);
                texHaz.SetPixels32(bufferHazTrabajo);
                texHaz.Apply(false);
            }

            if (cam != null && hacerZoomCamara)
            {
                float pZoom = (1f - Mathf.Pow(1f - p, 2f)) * 0.4f;
                Vector2 shake = Random.insideUnitCircle * (intensidadSacudidaGolpe * (1f - p * 0.3f));
                Vector3 posCam = Vector3.Lerp(posInicialCam, posObjetivoCam, pZoom) + (Vector3)shake;
                float sizeCam = Mathf.Lerp(sizeInicialCam, sizeInicialCam * factorZoomFinal, pZoom);
                AplicarCamara(cam, raizCamara, posCam, sizeCam);
                if (telonFondo != null) telonFondo.transform.position = new Vector3(posCam.x, posCam.y, 0f);
            }

            yield return finDeFrame;
        }

        if (matFlash != null)
        {
            if (spriteJugador != null && materialOriginalJugador != null) spriteJugador.sharedMaterial = materialOriginalJugador;
            Destroy(matFlash);
        }

        // Esperar un poco mientras termina la pose de caída antes de desintegrar
        float tEsperaAnim = Mathf.Min(duracionAnim * 0.5f, 0.3f);
        float tAnim = 0f;
        while (tAnim < tEsperaAnim)
        {
            float dt = Time.unscaledDeltaTime;
            tAnim += dt;
            float pLocal = tAnim / Mathf.Max(0.01f, tEsperaAnim);

            ActualizarParticulas(particulas, dt);
            if (usarHazDeLuz)
            {
                DibujarHazAnimado(bufferHazLimpio, bufferHazTrabajo, anchoHazPx, altoHazPx, ppu, 1.05f, 1f, 1.1f, particulas);
                texHaz.SetPixels32(bufferHazTrabajo);
                texHaz.Apply(false);
            }

            if (cam != null && hacerZoomCamara)
            {
                float pZoom = Mathf.Lerp(0.4f, 0.55f, pLocal);
                Vector3 posCam = Vector3.Lerp(posInicialCam, posObjetivoCam, pZoom);
                float sizeCam = Mathf.Lerp(sizeInicialCam, sizeInicialCam * factorZoomFinal, pZoom);
                AplicarCamara(cam, raizCamara, posCam, sizeCam);
                if (telonFondo != null) telonFondo.transform.position = new Vector3(posCam.x, posCam.y, 0f);
            }

            yield return finDeFrame;
        }

        // 5. FASE B: Desintegración simple por código
        if (animJugador != null) animJugador.enabled = false;

        SpriteMask mascaraRecorte = null;
        GameObject objMascara = null;
        Texture2D texMascara = null;

        if (spriteJugador != null)
        {
            spriteJugador.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;

            objMascara = new GameObject("MascaraDesintegracionSimple");
            objMascara.transform.position = centroJugador;
            mascaraRecorte = objMascara.AddComponent<SpriteMask>();
            mascaraRecorte.isCustomRangeActive = true;
            mascaraRecorte.frontSortingLayerID = capaMasAlta;
            mascaraRecorte.frontSortingOrder = 30006;
            mascaraRecorte.backSortingLayerID = capaMasAlta;
            mascaraRecorte.backSortingOrder = 30004;

            texMascara = CrearTexturaMascaraDither(32, 32);
            mascaraRecorte.sprite = Sprite.Create(texMascara, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 16f);
        }

        float tDesint = 0f;
        float durDes = Mathf.Max(0.25f, duracionDesintegracion);
        Vector3 posBaseJugador = spriteJugador != null ? spriteJugador.transform.position : transform.position;
        Vector3 escalaBaseJugador = spriteJugador != null ? spriteJugador.transform.localScale : Vector3.one;

        while (tDesint < durDes)
        {
            float dt = Time.unscaledDeltaTime;
            tDesint += dt;
            float p = Mathf.Clamp01(tDesint / durDes);
            float pSuave = p * p * (3f - 2f * p);

            if (spriteJugador != null)
            {
                spriteJugador.color = Color.Lerp(Color.white, colorDesintegracion, Mathf.Clamp01(pSuave * 1.4f));
                spriteJugador.transform.localScale = new Vector3(
                    escalaBaseJugador.x * Mathf.Lerp(1f, 0.72f, pSuave),
                    escalaBaseJugador.y * Mathf.Lerp(1f, 1.25f, pSuave),
                    escalaBaseJugador.z
                );

                float jitterX = Mathf.Sin(Time.unscaledTime * 75f) * (0.035f * (1f - p));
                spriteJugador.transform.position = posBaseJugador + new Vector3(jitterX, pSuave * 0.18f, 0f);

                if (texMascara != null)
                {
                    ActualizarTexturaMascaraDither(texMascara, pSuave);
                }
            }

            if (particulas.Count < maxParticulasLuz && Random.value < 0.75f)
            {
                particulas.Add(new ParticulaLuz
                {
                    pos = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.1f, 0.9f)),
                    vel = new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(1.4f, 3.1f)),
                    vida = 0f,
                    vidaMax = Random.Range(0.35f, 0.7f),
                    tamPx = Random.value > 0.65f ? 2 : 1
                });
            }

            ActualizarParticulas(particulas, dt);

            if (usarHazDeLuz)
            {
                float anchoHaz = Mathf.Lerp(1.05f, 0.75f, pSuave) + Mathf.Sin(Time.unscaledTime * 32f) * 0.04f;
                DibujarHazAnimado(bufferHazLimpio, bufferHazTrabajo, anchoHazPx, altoHazPx, ppu, anchoHaz, 1f, 1.15f, particulas);
                texHaz.SetPixels32(bufferHazTrabajo);
                texHaz.Apply(false);
            }

            if (cam != null && hacerZoomCamara)
            {
                float pZoom = Mathf.Lerp(0.55f, 1f, pSuave);
                Vector2 vib = Random.insideUnitCircle * (intensidadVibracion * (1f - p * 0.5f));
                Vector3 posCam = Vector3.Lerp(posInicialCam, posObjetivoCam, pZoom) + (Vector3)vib;
                float sizeCam = Mathf.Lerp(sizeInicialCam, sizeInicialCam * factorZoomFinal, pZoom);
                AplicarCamara(cam, raizCamara, posCam, sizeCam);
                if (telonFondo != null) telonFondo.transform.position = new Vector3(posCam.x, posCam.y, 0f);
            }

            yield return finDeFrame;
        }

        if (spriteJugador != null)
        {
            spriteJugador.maskInteraction = SpriteMaskInteraction.None;
            spriteJugador.enabled = false;
        }
        if (objMascara != null) Destroy(objMascara);
        if (texMascara != null) Destroy(texMascara);

        // 6. FASE C: Colapso del haz de luz
        float tPost = 0f;
        float durPost = Mathf.Max(0.15f, duracionPostDesintegracion);
        while (tPost < durPost)
        {
            float dt = Time.unscaledDeltaTime;
            tPost += dt;
            float p = Mathf.Clamp01(tPost / durPost);

            ActualizarParticulas(particulas, dt);
            if (usarHazDeLuz)
            {
                float anchoColapso = Mathf.Lerp(0.75f, 0.03f, p * p);
                float intColapso = Mathf.Lerp(1.1f, 0f, p);
                DibujarHazAnimado(bufferHazLimpio, bufferHazTrabajo, anchoHazPx, altoHazPx, ppu, anchoColapso, 1f, intColapso, particulas);
                texHaz.SetPixels32(bufferHazTrabajo);
                texHaz.Apply(false);
            }

            yield return finDeFrame;
        }

        srHaz.enabled = false;

        // 7. Fundido final a negro
        SpriteRenderer telonFrente = CrearTelonPantalla("TelonFadeFinal", capaMasAlta, 30010, new Color(0f, 0f, 0f, 0f), cam);

        float tFade = 0f;
        float dFade = Mathf.Max(0.1f, duracionFadeFinalNegro);
        while (tFade < dFade)
        {
            tFade += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(tFade / dFade);
            telonFrente.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }

        if (texHaz != null) Destroy(texHaz);

        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(nombreEscenaAlMorir))
        {
            SceneManager.LoadScene(nombreEscenaAlMorir);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private Texture2D CrearTexturaMascaraDither(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] transparentes = new Color32[w * h];
        tex.SetPixels32(transparentes);
        tex.Apply(false);
        return tex;
    }

    private void ActualizarTexturaMascaraDither(Texture2D tex, float progreso)
    {
        int w = tex.width;
        int h = tex.height;
        Color32[] pix = new Color32[w * h];
        Color32 opaco = new Color32(255, 255, 255, 255);
        Color32 vacio = new Color32(0, 0, 0, 0);

        for (int y = 0; y < h; y++)
        {
            float alturaDesdeArriba = 1f - (y / (float)Mathf.Max(1, h - 1));
            for (int x = 0; x < w; x++)
            {
                float rawHash = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
                float hash = rawHash - Mathf.Floor(rawHash);
                float umbralPixel = alturaDesdeArriba * 0.72f + hash * 0.28f;
                pix[y * w + x] = umbralPixel < progreso ? opaco : vacio;
            }
        }

        tex.SetPixels32(pix);
        tex.Apply(false);
    }

    private void ActualizarParticulas(List<ParticulaLuz> particulas, float dt)
    {
        for (int i = particulas.Count - 1; i >= 0; i--)
        {
            ParticulaLuz p = particulas[i];
            p.vida += dt;
            if (p.vida >= p.vidaMax)
            {
                particulas.RemoveAt(i);
                continue;
            }

            float ondaX = Mathf.Sin((p.vida * 15f) + i) * 0.3f;
            p.pos += new Vector2((p.vel.x + ondaX) * dt, p.vel.y * dt);
            particulas[i] = p;
        }
    }

    private void DibujarHazAnimado(
        Color32[] limpio,
        Color32[] trabajo,
        int anchoPx,
        int altoPx,
        int ppu,
        float factorAncho,
        float factorAlturaDrop,
        float intensidad,
        List<ParticulaLuz> particulas)
    {
        Array.Copy(limpio, trabajo, limpio.Length);

        int centroX = anchoPx / 2;
        int centroBaseY = Mathf.RoundToInt(ppu * 0.55f);
        int yInicioRayo = Mathf.RoundToInt(Mathf.Lerp(altoPx - 1, centroBaseY, factorAlturaDrop));
        float ondaPulso = 1f + Mathf.Sin(Time.unscaledTime * 28f) * 0.06f;

        Color colExtBase = colorHazExterior;
        Color colNucBase = colorHazNucleo;

        for (int y = yInicioRayo; y < altoPx; y++)
        {
            float tAltura = (y - centroBaseY) / (float)Mathf.Max(1, altoPx - centroBaseY);
            float fadeArriba = Mathf.Pow(1f - tAltura, 1.15f);
            float cono = Mathf.Lerp(1f, 0.58f, tAltura) * factorAncho * ondaPulso;

            float semiAnchoExt = Mathf.Max(1f, (anchoPx * 0.45f) * cono);
            float semiAnchoNuc = Mathf.Max(0.5f, (anchoPx * 0.21f) * cono);

            for (int x = 0; x < anchoPx; x++)
            {
                float distX = Mathf.Abs(x - centroX);
                if (distX > semiAnchoExt) continue;

                float borde = 1f - Mathf.Clamp01(distX / semiAnchoExt);
                Color c = colExtBase;
                c.a = Mathf.Clamp01(c.a * fadeArriba * Mathf.Lerp(0.35f, 1f, borde) * intensidad);

                if (distX <= semiAnchoNuc)
                {
                    Color cn = colNucBase;
                    cn.a = Mathf.Clamp01(cn.a * fadeArriba * intensidad);
                    if (cn.a > c.a) c = cn;
                }

                trabajo[y * anchoPx + x] = c;
            }
        }

        if (factorAlturaDrop > 0.1f)
        {
            float radioSueloX = anchoPx * 0.45f * factorAncho * ondaPulso;
            float radioSueloY = ppu * 0.42f;
            float ondaAnillo = (Time.unscaledTime * 2.2f) % 1f;

            for (int y = 0; y < anchoPx && y < altoPx; y++)
            {
                float dy = (y - centroBaseY) / Mathf.Max(1f, radioSueloY);
                if (Mathf.Abs(dy) > 1.2f) continue;

                for (int x = 0; x < anchoPx; x++)
                {
                    float dx = (x - centroX) / Mathf.Max(1f, radioSueloX);
                    float distElipse = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distElipse > 1.15f) continue;

                    Color cHalo = distElipse <= 0.45f ? colNucBase : colExtBase;
                    cHalo.a = Mathf.Clamp01(cHalo.a * (1f - distElipse * 0.72f) * intensidad);

                    if (Mathf.Abs(distElipse - ondaAnillo) < 0.06f)
                    {
                        cHalo = colNucBase;
                        cHalo.a = Mathf.Clamp01(cHalo.a * (1f - ondaAnillo) * 1.3f);
                    }

                    int idx = y * anchoPx + x;
                    Color32 nuevo = cHalo;
                    if (nuevo.a > trabajo[idx].a)
                    {
                        trabajo[idx] = nuevo;
                    }
                }
            }
        }

        Color32 colPart = colorDesintegracion;
        for (int i = 0; i < particulas.Count; i++)
        {
            ParticulaLuz p = particulas[i];
            float fadePart = 1f - (p.vida / p.vidaMax);
            int px = centroX + Mathf.RoundToInt(p.pos.x * ppu);
            int py = centroBaseY + Mathf.RoundToInt(p.pos.y * ppu);

            colPart.a = (byte)(255 * fadePart);

            for (int ox = 0; ox < p.tamPx; ox++)
            {
                for (int oy = 0; oy < p.tamPx; oy++)
                {
                    int tx = px + ox;
                    int ty = py + oy;
                    if (tx >= 0 && tx < anchoPx && ty >= 0 && ty < altoPx)
                    {
                        trabajo[ty * anchoPx + tx] = colPart;
                    }
                }
            }
        }
    }

    private void LiberarControlCamara(Camera cam)
        {
            // Apagar solo el script de seguimiento (CamaraSeguimiento) o Cinemachine/PixelPerfect,
            // SIN tocar UniversalAdditionalCameraData ni Volume (postprocesado)
            if (cam.TryGetComponent(out CamaraSeguimiento seg))
            {
                seg.enabled = false;
            }

            MonoBehaviour[] enCamara = cam.GetComponents<MonoBehaviour>();
            for (int i = 0; i < enCamara.Length; i++)
            {
                if (enCamara[i] == null) continue;
                string nombreTipo = enCamara[i].GetType().Name;
                if (nombreTipo.Contains("Cinemachine") || nombreTipo.Contains("PixelPerfect") || nombreTipo.Contains("Seguimiento"))
                {
                    enCamara[i].enabled = false;
                }
            }
        }

    private void AplicarCamara(Camera cam, Transform raizCamara, Vector3 pos, float size)
    {
        if (raizCamara != null)
        {
            raizCamara.position = pos;
        }
        cam.transform.position = pos;

        if (cam.orthographic) cam.orthographicSize = size;
        else cam.fieldOfView = size;
    }

    private static void AsegurarMaterialPixel()
    {
        if (materialPixelCompartido != null) return;
        Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (s != null) materialPixelCompartido = new Material(s);
    }

    private void AsegurarSpriteTelon()
    {
        if (spriteTelonCompartido != null) return;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] pix = new Color[16];
        for (int i = 0; i < 16; i++) pix[i] = Color.white;
        tex.SetPixels(pix);
        tex.Apply();

        spriteTelonCompartido = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    private int ObtenerSortingLayerMasAlta()
    {
        SortingLayer[] layers = SortingLayer.layers;
        if (layers != null && layers.Length > 0)
        {
            return layers[layers.Length - 1].id;
        }
        return spriteJugador != null ? spriteJugador.sortingLayerID : 0;
    }

    private SpriteRenderer CrearTelonPantalla(string nombre, int sortingLayerId, int sortingOrder, Color colorInicial, Camera cam)
    {
        GameObject obj = new GameObject(nombre);
        Vector3 posCentro = cam != null ? cam.transform.position : transform.position;
        posCentro.z = 0f;
        obj.transform.position = posCentro;
        obj.transform.localScale = new Vector3(500f, 500f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        if (materialPixelCompartido != null) sr.sharedMaterial = materialPixelCompartido;
        sr.sprite = spriteTelonCompartido;
        sr.sortingLayerID = sortingLayerId;
        sr.sortingOrder = sortingOrder;
        sr.color = colorInicial;

        return sr;
    }

    void OnDestroy()
    {
        if (Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }
    }
}
