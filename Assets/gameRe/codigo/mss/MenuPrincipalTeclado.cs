using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuPrincipalTeclado : MonoBehaviour
{
    [Header("Opciones del Menú (En Orden Vertical)")]
    [SerializeField] private TMP_Text textoOpcionJugar;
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

    private TMP_Text[] opciones;
    private int indiceSeleccionado;
    private bool cargandoEscena;

    void Awake()
    {
        Time.timeScale = 1f;
        opciones = new TMP_Text[]
        {
            textoOpcionJugar,
            textoOpcionCerrarJuego
        };
    }

    void Start()
    {
        indiceSeleccionado = 0;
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

        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
        {
            CambiarSeleccion(-1);
        }
        else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
        {
            CambiarSeleccion(1);
        }

        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            EjecutarOpcionActual();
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
        if (clipConfirmarOpcion != null) Sonido.Tocar(clipConfirmarOpcion, 0.85f, 1f, 1f, 0f);

        if (indiceSeleccionado == 0)
        {
            cargandoEscena = true;
            SceneManager.LoadScene(nombreEscenaJuego);
        }
        else if (indiceSeleccionado == 1)
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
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
