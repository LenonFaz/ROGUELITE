using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Graphic))]
public class EfectoDibujadoNoiseUI : BaseMeshEffect
{
    [Header("Estilo Dibujado (Boiling Line)")]
    [SerializeField, Range(1f, 24f)] private float cuadrosPorSegundo = 8f;
    [SerializeField] private float intensidadDesplazamiento = 2.5f;
    [SerializeField] private float escalaRuido = 0.05f;

    [Header("Subdivisión de Malla")]
    [SerializeField, Range(2, 16)] private int subdivisiones = 6;

    private float semillaActual;
    private float timerCuadro;

    protected override void OnEnable()
    {
        base.OnEnable();
        semillaActual = Random.Range(0f, 1000f);
    }

    void Update()
    {
        timerCuadro += Time.unscaledDeltaTime;
        float intervalo = 1f / Mathf.Max(1f, cuadrosPorSegundo);

        if (timerCuadro >= intervalo)
        {
            timerCuadro %= intervalo;
            semillaActual = Random.Range(0f, 1000f);
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount != 4) return;

        UIVertex v0 = default, v1 = default, v2 = default, v3 = default;
        vh.PopulateUIVertex(ref v0, 0);
        vh.PopulateUIVertex(ref v1, 1);
        vh.PopulateUIVertex(ref v2, 2);
        vh.PopulateUIVertex(ref v3, 3);

        vh.Clear();

        int n = Mathf.Max(2, subdivisiones);

        for (int y = 0; y <= n; y++)
        {
            float ty = (float)y / n;
            UIVertex izq = InterpolarVertice(v0, v1, ty);
            UIVertex der = InterpolarVertice(v3, v2, ty);

            for (int x = 0; x <= n; x++)
            {
                float tx = (float)x / n;
                UIVertex punto = InterpolarVertice(izq, der, tx);

                float nx = (Mathf.PerlinNoise(punto.position.x * escalaRuido + semillaActual, punto.position.y * escalaRuido) * 2f - 1f) * intensidadDesplazamiento;
                float ny = (Mathf.PerlinNoise(punto.position.y * escalaRuido, punto.position.x * escalaRuido + semillaActual + 53.7f) * 2f - 1f) * intensidadDesplazamiento;

                punto.position.x += nx;
                punto.position.y += ny;

                vh.AddVert(punto);
            }
        }

        int stride = n + 1;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                int i0 = y * stride + x;
                int i1 = i0 + stride;
                int i2 = i1 + 1;
                int i3 = i0 + 1;

                vh.AddTriangle(i0, i1, i2);
                vh.AddTriangle(i0, i2, i3);
            }
        }
    }

    private UIVertex InterpolarVertice(UIVertex a, UIVertex b, float t)
    {
        UIVertex res = new UIVertex();
        res.position = Vector3.Lerp(a.position, b.position, t);
        res.uv0 = Vector2.Lerp(a.uv0, b.uv0, t);
        res.color = Color.Lerp(a.color, b.color, t);
        res.normal = a.normal;
        res.tangent = a.tangent;
        return res;
    }
}
