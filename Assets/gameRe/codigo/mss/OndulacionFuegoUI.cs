using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Graphic))]
public class OndulacionFuegoUI : BaseMeshEffect
{
    [Header("Ondulación Horizontal (Llamas)")]
    [SerializeField] private float amplitudX = 12f;
    [SerializeField] private float frecuenciaY = 0.04f;
    [SerializeField] private float velocidad = 4.5f;

    [Header("Turbulencia Secundaria")]
    [SerializeField] private float amplitudSecundaria = 4f;
    [SerializeField] private float frecuenciaSecundaria = 0.09f;

    [Header("Anclaje")]
    [SerializeField, Tooltip("Mantiene fija la base inferior del fuego y ondula hacia arriba.")]
    private bool anclarBaseInferior = true;

    [Header("Subdivisión de Malla")]
    [SerializeField, Range(4, 32)] private int subdivisionesVerticales = 16;

    protected override void OnEnable()
    {
        base.OnEnable();
    }

    void Update()
    {
        if (graphic != null)
        {
            graphic.SetVerticesDirty();
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;

        UIVertex v0 = default, v1 = default, v2 = default, v3 = default;
        if (vh.currentVertCount == 4)
        {
            vh.PopulateUIVertex(ref v0, 0);
            vh.PopulateUIVertex(ref v1, 1);
            vh.PopulateUIVertex(ref v2, 2);
            vh.PopulateUIVertex(ref v3, 3);

            vh.Clear();

            int filas = Mathf.Max(2, subdivisionesVerticales);
            float minY = v0.position.y;
            float maxY = v1.position.y;
            float altura = Mathf.Max(0.001f, maxY - minY);
            float tiempo = Time.unscaledTime * velocidad;

            for (int i = 0; i <= filas; i++)
            {
                float t = (float)i / filas;
                float factorBase = anclarBaseInferior ? Mathf.Pow(t, 1.3f) : 1f;

                float yActual = Mathf.Lerp(minY, maxY, t);
                float onda1 = Mathf.Sin(yActual * frecuenciaY - tiempo) * amplitudX;
                float onda2 = Mathf.Cos(yActual * frecuenciaSecundaria - tiempo * 1.6f) * amplitudSecundaria;
                float offsetX = (onda1 + onda2) * factorBase;

                UIVertex izq = InterpolarVertice(v0, v1, t);
                UIVertex der = InterpolarVertice(v3, v2, t);

                izq.position.x += offsetX;
                der.position.x += offsetX;

                vh.AddVert(izq);
                vh.AddVert(der);
            }

            for (int i = 0; i < filas; i++)
            {
                int idx = i * 2;
                vh.AddTriangle(idx, idx + 2, idx + 3);
                vh.AddTriangle(idx, idx + 3, idx + 1);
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
