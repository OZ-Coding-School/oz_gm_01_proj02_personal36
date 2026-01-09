using UnityEngine;

public class Tile : MonoBehaviour
{
    public Vector2Int gridPosition;
    public MeshRenderer meshRenderer;
    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();    
    }
    
    public void SetColor(Color color)
    {
        meshRenderer.material.color = color;   
    }
}

