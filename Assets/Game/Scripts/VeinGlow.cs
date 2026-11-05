using UnityEngine;

public class VeinGlow : MonoBehaviour
{
    public SpriteRenderer GlowRenderer { get; private set; }

    void Awake()
    {
        GlowRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetColor(Color color)
    {
        if (GlowRenderer != null)
            GlowRenderer.color = color;
    }
}