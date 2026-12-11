using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuPausa : MonoBehaviour
{
    public static MenuPausa Instancia { get; private set; }
    public static bool EstaPausado { get; private set; }
    public static bool DialogoActivo { get; set; }
    public static int FrameDespausa { get; private set; } = -10;

    private static bool pantallaCompletaInicializada;

    [Header("Panel Principal")]
    [SerializeField] private GameObject panelPausa;

    [Header("Paneles de Diálogo (Bloqueo Automático de Pausa)")]
    [SerializeField] private GameObject[] panelesDialogoUI;

    [Header("Opciones del Menú (En Orden Vertical)")]
    [SerializeField] private TMP_Text textoOpcionReanudar;
    [SerializeField] private TMP_Text textoOpcionPantalla;
    [SerializeField] private TMP_Text textoOpcionSFX;
    [SerializeField] private Slider sliderVolumenSFX;
    [SerializeField] private TMP_Text textoPorcentajeSFX;
    [SerializeField] private TMP_Text textoOpcionMusica;
    [SerializeField] private Slider sliderVolumenMusica;
    [SerializeField] private TMP_Text textoPorcentajeMusica;
    [SerializeField] private TMP_Text textoOpcionMenuPrincipal;
    [SerializeField] private TMP_Text textoOpcionCerrarJuego;

    [Header("Textos de Modo de Pantalla")]
    [SerializeField] private string etiquetaFullscreen = "Fullscreen";
    [SerializeField] private string etiquetaWindowed = "Windowed";

    [Header("Indicador Visual de Selección")]
    [SerializeField] private RectTransform cursorSeleccion;
    [SerializeField] private Vector2 offsetCursor = new Vector2(-24f, 0f);
    [SerializeField] private Color colorSeleccionado = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private Color colorNormal = new Color(0.82f, 0.82f, 0.86f, 1f);
    [SerializeField, Range(1f, 1.2f)] private float escalaSeleccionado = 1.06f;

    [Header("Ajustes de Volumen por Teclado")]
    [SerializeField, Range(0.01f, 0.25f)] private float pasoVolumenPorToque = 0.05f;
    [SerializeField, Min(0.05f)] private float velocidadRepetirTecla = 0.12f;

    [Header("Escenas y Música Opcional")]
    [SerializeField] private string nombreEscenaMenuPrincipal = "MenuPrincipal";
    [SerializeField] private AudioSource fuenteMusicaEscena;

    [Header("Audio de Navegación UI (Opcional)")]
    [SerializeField] private AudioClip clipAbrirPausa;
    [SerializeField] private AudioClip clipCerrarPausa;
    [SerializeField] private AudioClip clipMoverOpcion;
    [SerializeField] private AudioClip clipConfirmarOpcion;

    private TMP_Text[] listaTextosOpciones;
    private int indiceSeleccionado;
    private float timerRepeticionHorizontal;
    private int frameCambioEstado;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        EstaPausado = false;
        DialogoActivo = false;
        FrameDespausa = -10;
        Time.timeScale = 1f;

        if (!pantallaCompletaInicializada)
        {
            AplicarModoPantalla(true);
            pantallaCompletaInicializada = true;
        }

        if (fuenteMusicaEscena != null)
        {
            Sonido.RegistrarFuenteMusicaExterna(fuenteMusicaEscena);
        }

        listaTextosOpciones = new TMP_Text[]
        {
            textoOpcionReanudar,
            textoOpcionPantalla,
            textoOpcionSFX,
            textoOpcionMusica,
            textoOpcionMenuPrincipal,
            textoOpcionCerrarJuego
        };

        if (panelPausa != null)
        {
            CanvasGroup cg = panelPausa.GetComponent<CanvasGroup>();
            if (cg == null) cg = panelPausa.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            panelPausa.SetActive(false);
        }
    }

    void Start()
    {
        InicializarSliders();
        ActualizarTextoModoPantalla();
    }

    private void InicializarSliders()
    {
        if (sliderVolumenSFX != null)
        {
            sliderVolumenSFX.interactable = false;
            sliderVolumenSFX.minValue = 0f;
            sliderVolumenSFX.maxValue = 1f;
            sliderVolumenSFX.value = Sonido.VolumenSFX;
            ActualizarTextoPorcentaje(textoPorcentajeSFX, sliderVolumenSFX.value);
        }

        if (sliderVolumenMusica != null)
        {
            sliderVolumenMusica.interactable = false;
            sliderVolumenMusica.minValue = 0f;
            sliderVolumenMusica.maxValue = 1f;
            sliderVolumenMusica.value = Sonido.VolumenMusica;
            ActualizarTextoPorcentaje(textoPorcentajeMusica, sliderVolumenMusica.value);
        }
    }

    private bool HayAlgunDialogoActivo()
    {
        if (DialogoActivo) return true;

        if (panelesDialogoUI != null)
        {
            for (int i = 0; i < panelesDialogoUI.Length; i++)
            {
                if (panelesDialogoUI[i] != null && panelesDialogoUI[i].activeInHierarchy)
                {
                    return true;
                }
            }
        }

        return false;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (Time.frameCount == frameCambioEstado) return;

        bool presionoEnter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

        if (!EstaPausado)
        {
            if (HayAlgunDialogoActivo()) return;

            if (presionoEnter)
            {
                Pausar();
            }
            return;
        }

        if (presionoEnter || kb.escapeKey.wasPressedThisFrame)
        {
            Reanudar();
            return;
        }

        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
        {
            CambiarSeleccion(-1);
        }
        else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
        {
            CambiarSeleccion(1);
        }

        if (indiceSeleccionado == 1)
        {
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame ||
                kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            {
                AlternarModoPantalla();
            }
        }
        else if (indiceSeleccionado == 2 || indiceSeleccionado == 3)
        {
            ManejarAjusteVolumenTeclado(kb);
        }

        if (kb.spaceKey.wasPressedThisFrame)
        {
            EjecutarOpcionActual();
        }
    }

    private void CambiarSeleccion(int direccion)
    {
        int total = listaTextosOpciones.Length;
        indiceSeleccionado = (indiceSeleccionado + direccion + total) % total;
        timerRepeticionHorizontal = 0f;

        ActualizarVisualSeleccion();
        if (clipMoverOpcion != null) Sonido.Tocar(clipMoverOpcion, 0.7f, 0.96f, 1.04f, 0f);
    }

    private void ManejarAjusteVolumenTeclado(Keyboard kb)
    {
        bool izqPresionada = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
        bool derPresionada = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;

        bool izqMantenida = kb.leftArrowKey.isPressed || kb.aKey.isPressed;
        bool derMantenida = kb.rightArrowKey.isPressed || kb.dKey.isPressed;

        int dir = 0;
        if (izqPresionada)
        {
            dir = -1;
            timerRepeticionHorizontal = velocidadRepetirTecla * 2f;
        }
        else if (derPresionada)
        {
            dir = 1;
            timerRepeticionHorizontal = velocidadRepetirTecla * 2f;
        }
        else if (izqMantenida || derMantenida)
        {
            timerRepeticionHorizontal -= Time.unscaledDeltaTime;
            if (timerRepeticionHorizontal <= 0f)
            {
                dir = izqMantenida ? -1 : 1;
                timerRepeticionHorizontal = velocidadRepetirTecla;
            }
        }

        if (dir == 0) return;

        if (indiceSeleccionado == 2)
        {
            float nuevo = Mathf.Clamp01(Mathf.Round((Sonido.VolumenSFX + dir * pasoVolumenPorToque) * 100f) / 100f);
            Sonido.VolumenSFX = nuevo;
            if (sliderVolumenSFX != null) sliderVolumenSFX.value = nuevo;
            ActualizarTextoPorcentaje(textoPorcentajeSFX, nuevo);
            if (clipMoverOpcion != null) Sonido.Tocar(clipMoverOpcion, 0.65f, 0.95f, 1.05f, 0f);
        }
        else if (indiceSeleccionado == 3)
        {
            float nuevo = Mathf.Clamp01(Mathf.Round((Sonido.VolumenMusica + dir * pasoVolumenPorToque) * 100f) / 100f);
            Sonido.VolumenMusica = nuevo;
            if (sliderVolumenMusica != null) sliderVolumenMusica.value = nuevo;
            ActualizarTextoPorcentaje(textoPorcentajeMusica, nuevo);
            if (clipMoverOpcion != null) Sonido.Tocar(clipMoverOpcion, 0.65f, 0.95f, 1.05f, 0f);
        }
    }

    private void EjecutarOpcionActual()
    {
        switch (indiceSeleccionado)
        {
            case 0:
                Reanudar();
                break;
            case 1:
                AlternarModoPantalla();
                break;
            case 2:
            case 3:
                break;
            case 4:
                if (clipConfirmarOpcion != null) Sonido.Tocar(clipConfirmarOpcion, 0.8f, 1f, 1f, 0f);
                IrAlMenuPrincipal();
                break;
            case 5:
                if (clipConfirmarOpcion != null) Sonido.Tocar(clipConfirmarOpcion, 0.8f, 1f, 1f, 0f);
                CerrarJuego();
                break;
        }
    }

    private void AlternarModoPantalla()
    {
        AplicarModoPantalla(!Screen.fullScreen);
        if (clipMoverOpcion != null) Sonido.Tocar(clipMoverOpcion, 0.7f, 1f, 1f, 0f);
    }

    private void AplicarModoPantalla(bool fullscreen)
    {
        if (fullscreen)
        {
            Resolution nativa = Screen.currentResolution;
            Screen.SetResolution(nativa.width, nativa.height, FullScreenMode.FullScreenWindow);
        }
        else
        {
            int anchoVentana = Mathf.Max(640, Mathf.RoundToInt(Display.main.systemWidth * 0.75f));
            int altoVentana = Mathf.Max(360, Mathf.RoundToInt(Display.main.systemHeight * 0.75f));
            Screen.SetResolution(anchoVentana, altoVentana, FullScreenMode.Windowed);
        }

        ActualizarTextoModoPantalla();
    }

    private void ActualizarTextoModoPantalla()
    {
        if (textoOpcionPantalla != null)
        {
            textoOpcionPantalla.text = Screen.fullScreen ? etiquetaFullscreen : etiquetaWindowed;
        }
    }

    private void ActualizarVisualSeleccion()
    {
        for (int i = 0; i < listaTextosOpciones.Length; i++)
        {
            TMP_Text txt = listaTextosOpciones[i];
            if (txt == null) continue;

            bool esActual = i == indiceSeleccionado;
            txt.color = esActual ? colorSeleccionado : colorNormal;
            txt.rectTransform.localScale = esActual ? Vector3.one * escalaSeleccionado : Vector3.one;

            if (esActual && cursorSeleccion != null)
            {
                cursorSeleccion.gameObject.SetActive(true);
                cursorSeleccion.position = txt.rectTransform.position;
                cursorSeleccion.anchoredPosition += offsetCursor;
            }
        }
    }

    public void Pausar()
    {
        if (EstaPausado || HayAlgunDialogoActivo()) return;

        EstaPausado = true;
        frameCambioEstado = Time.frameCount;
        Time.timeScale = 0f;

        BloquearJugador(true);

        indiceSeleccionado = 0;
        ActualizarTextoModoPantalla();
        if (panelPausa != null) panelPausa.SetActive(true);
        ActualizarVisualSeleccion();

        if (clipAbrirPausa != null) Sonido.Tocar(clipAbrirPausa, 0.8f, 1f, 1f, 0f);
    }

    public void Reanudar()
    {
        if (!EstaPausado) return;

        EstaPausado = false;
        frameCambioEstado = Time.frameCount;
        FrameDespausa = Time.frameCount;
        Time.timeScale = 1f;

        if (panelPausa != null) panelPausa.SetActive(false);
        BloquearJugador(false);

        if (clipCerrarPausa != null) Sonido.Tocar(clipCerrarPausa, 0.8f, 1f, 1f, 0f);
    }

    private void BloquearJugador(bool bloquear)
    {
        Jugador jug = Jugador.Instancia;
        if (jug == null) return;

        PlayerInput pInput = jug.GetComponent<PlayerInput>();
        AtaqueJugador atk = jug.GetComponent<AtaqueJugador>();
        Animator animJug = jug.GetComponentInChildren<Animator>();

        if (bloquear)
        {
            jug.LimpiarEntradasPorPausa();
            if (pInput != null) pInput.enabled = false;
            if (atk != null) atk.EstablecerBloqueoExterno(true);
            if (animJug != null) animJug.speed = 0f;
        }
        else
        {
            jug.LimpiarEntradasPorPausa();
            if (animJug != null) animJug.speed = 1f;
            if (atk != null) atk.EstablecerBloqueoExterno(false);
            if (pInput != null) pInput.enabled = true;
        }
    }

    private void ActualizarTextoPorcentaje(TMP_Text texto, float valor)
    {
        if (texto != null)
        {
            texto.text = Mathf.RoundToInt(valor * 100f) + "%";
        }
    }

    public void IrAlMenuPrincipal()
    {
        EstaPausado = false;
        DialogoActivo = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nombreEscenaMenuPrincipal);
    }

    public void CerrarJuego()
    {
        EstaPausado = false;
        DialogoActivo = false;
        Time.timeScale = 1f;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            EstaPausado = false;
            DialogoActivo = false;
            Time.timeScale = 1f;
            Instancia = null;
        }
    }
}
