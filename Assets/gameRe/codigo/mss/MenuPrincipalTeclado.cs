using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuPrincipalTeclado : MonoBehaviour
{
    [Header("Opciones del Menú (En Orden Vertical)")]
    [SerializeField] private TMP_Text textoOpcionJugar;
    [SerializeField] private TMP_Text textoOpcionPantalla;
    [SerializeField] private TMP_Text textoOpcionCerrarJuego;

    [Header("Escena de Destino")]
    [SerializeField] private string nombreEscenaJuego = "Nivel1";

    [Header("Indicador Visual de Selección")]
    [SerializeField] private RectTransform cursorSeleccion;
    [SerializeField] private Vector2 offsetCursor = new Vector2(-28f, 0f);
    [SerializeField] private Color colorSeleccionado = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private Color colorNormal = new Color(0.82f, 0.82f, 0.86f, 1f);
    [SerializeField, Range(1f, 1.25f)] private float escalaSeleccionado = 1.08f;

    [Header("Música y Sonidos UI (Opcional)")]
    [SerializeField] private AudioClip musicaMenuPrincipal;
    [SerializeField] private AudioClip clipMoverOpcion;
    [SerializeField] private AudioClip clipConfirmarOpcion;

    private static readonly string[] etiquetasPantalla = { "1080p", "2K", "Maximized" };
    private static int indicePantallaActual = 0;
    private static bool pantallaInicializada;

    private TMP_Text[] opciones;
    private int indiceSeleccionado;
    private bool cargandoEscena;
    private int ultimoAnchoVentana;
    private int ultimoAltoVentana;
    private FullScreenMode ultimoModoPantalla;

    void Awake()
    {
        Time.timeScale = 1f;

        if (!pantallaInicializada)
        {
            indicePantallaActual = 0;
            AplicarModoPantalla(indicePantallaActual);
            pantallaInicializada = true;
        }
        else
        {
            SincronizarIndiceConVentanaActual();
        }

        opciones = new TMP_Text[]
        {
            textoOpcionJugar,
            textoOpcionPantalla,
            textoOpcionCerrarJuego
        };
    }

    void Start()
    {
        indiceSeleccionado = 0;
        ultimoAnchoVentana = Screen.width;
        ultimoAltoVentana = Screen.height;
        ultimoModoPantalla = Screen.fullScreenMode;
        ActualizarTextoModoPantalla();
        ActualizarVisualSeleccion();

        if (musicaMenuPrincipal != null)
        {
            Sonido.ReproducirMusica(musicaMenuPrincipal);
        }
    }

    void Update()
    {
        if (cargandoEscena) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        VerificarCambioExternoVentana();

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
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            {
                CambiarModoPantalla(-1);
            }
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            {
                CambiarModoPantalla(1);
            }
        }

        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            EjecutarOpcionActual();
        }
    }

    private void VerificarCambioExternoVentana()
    {
        if (Screen.width != ultimoAnchoVentana || Screen.height != ultimoAltoVentana || Screen.fullScreenMode != ultimoModoPantalla)
        {
            ultimoAnchoVentana = Screen.width;
            ultimoAltoVentana = Screen.height;
            ultimoModoPantalla = Screen.fullScreenMode;
            SincronizarIndiceConVentanaActual();
            ActualizarTextoModoPantalla();
        }
    }

    private void SincronizarIndiceConVentanaActual()
    {
        if (EstaVentanaMaximizada())
        {
            indicePantallaActual = 2;
        }
        else if (Mathf.Abs(Screen.width - 2560) <= 16 && Mathf.Abs(Screen.height - 1440) <= 16)
        {
            indicePantallaActual = 1;
        }
        else if (Mathf.Abs(Screen.width - 1920) <= 16 && Mathf.Abs(Screen.height - 1080) <= 16)
        {
            indicePantallaActual = 0;
        }
    }

    private void CambiarSeleccion(int direccion)
    {
        int total = opciones.Length;
        indiceSeleccionado = (indiceSeleccionado + direccion + total) % total;

        ActualizarVisualSeleccion();
        if (clipMoverOpcion != null) Sonido.Tocar(clipMoverOpcion, 0.75f, 0.96f, 1.04f, 0f);
    }

    private void EjecutarOpcionActual()
    {
        if (indiceSeleccionado == 0)
        {
            if (clipConfirmarOpcion != null) Sonido.Tocar(clipConfirmarOpcion, 0.85f, 1f, 1f, 0f);
            cargandoEscena = true;
            SceneManager.LoadScene(nombreEscenaJuego);
        }
        else if (indiceSeleccionado == 1)
        {
            CambiarModoPantalla(1);
        }
        else if (indiceSeleccionado == 2)
        {
            if (clipConfirmarOpcion != null) Sonido.Tocar(clipConfirmarOpcion, 0.85f, 1f, 1f, 0f);
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }

    private void CambiarModoPantalla(int direccion)
    {
        int total = etiquetasPantalla.Length;
        indicePantallaActual = (indicePantallaActual + direccion + total) % total;

        AplicarModoPantalla(indicePantallaActual);
        if (clipMoverOpcion != null) Sonido.Tocar(clipMoverOpcion, 0.7f, 1f, 1f, 0f);
    }

    private void AplicarModoPantalla(int indice)
    {
        switch (indice)
        {
            case 0: // 1080p
                Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
                ultimoAnchoVentana = 1920;
                ultimoAltoVentana = 1080;
                ultimoModoPantalla = FullScreenMode.Windowed;
                break;

            case 1: // 2K
                Screen.SetResolution(2560, 1440, FullScreenMode.Windowed);
                ultimoAnchoVentana = 2560;
                ultimoAltoVentana = 1440;
                ultimoModoPantalla = FullScreenMode.Windowed;
                break;

            case 2: // Maximized Window
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.MaximizedWindow);
                ultimoAnchoVentana = Display.main.systemWidth;
                ultimoAltoVentana = Display.main.systemHeight;
                ultimoModoPantalla = FullScreenMode.MaximizedWindow;
                break;
        }

        ActualizarTextoModoPantalla();
    }

    private bool EstaVentanaMaximizada()
    {
        if (Screen.fullScreenMode == FullScreenMode.MaximizedWindow || Screen.fullScreen)
        {
            return true;
        }

        if (indicePantallaActual != 2) return false;

        int anchoPantalla = Display.main.systemWidth;
        int altoPantalla = Display.main.systemHeight;
        return Screen.width >= anchoPantalla - 30 && Screen.height >= altoPantalla - 110;
    }

    private void ActualizarTextoModoPantalla()
    {
        if (textoOpcionPantalla == null) return;
        textoOpcionPantalla.text = etiquetasPantalla[Mathf.Clamp(indicePantallaActual, 0, etiquetasPantalla.Length - 1)];
    }

    private void ActualizarVisualSeleccion()
    {
        for (int i = 0; i < opciones.Length; i++)
        {
            TMP_Text txt = opciones[i];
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
}
