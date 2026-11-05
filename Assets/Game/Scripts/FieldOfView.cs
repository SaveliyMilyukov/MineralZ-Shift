using System.Collections.Generic;
using UnityEngine;

public class FieldOfView : MonoBehaviour
{
    [Header("FOV Settings")]
    public float viewDistance = 10f;
    [Range(0, 360)] public float viewAngle = 360f;
    public int rayCount = 50;
    public LayerMask obstacleMask; 
    
    [Tooltip("Отступ внутрь стены, чтобы саму стену было видно. Для тайлов 1х1 ставим 0.5")]
    public float wallPadding = 0.5f;

    [Header("Screen Coverage")]
    [Tooltip("Насколько далеко тьма уходит за экран")]
    public float outerRadius = 50f; 

    private Mesh _mesh;
    private Vector3 _origin;

    void Start()
    {
        _mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = _mesh;
    }

    void LateUpdate()
    {
        _origin = transform.position;
        GenerateMesh();
    }

    private void GenerateMesh()
    {
        int stepCount = Mathf.RoundToInt(viewAngle * rayCount / 360f);
        float stepAngleSize = viewAngle / stepCount;
        
        List<Vector3> viewPoints = new List<Vector3>();
        
        for (int i = 0; i <= stepCount; i++)
        {
            float angle = transform.eulerAngles.z - viewAngle / 2 + stepAngleSize * i;
            ViewCastInfo newViewCast = ViewCast(angle);
            viewPoints.Add(newViewCast.Point);
            
            // Отладка (можно убрать)
            Debug.DrawLine(_origin, newViewCast.Point, newViewCast.Hit ? Color.red : Color.green);
        }

        int vertexCount = viewPoints.Count * 2;
        Vector3[] vertices = new Vector3[vertexCount];
        int[] triangles = new int[(viewPoints.Count - 1) * 6];

        for (int i = 0; i < viewPoints.Count; i++)
        {
            Vector3 dir = (viewPoints[i] - _origin).normalized;
            if (dir == Vector3.zero) dir = Vector3.right;
            
            vertices[i * 2] = transform.InverseTransformPoint(viewPoints[i]);
            vertices[i * 2 + 1] = transform.InverseTransformPoint(_origin + dir * outerRadius);
        }

        for (int i = 0; i < viewPoints.Count - 1; i++)
        {
            int vIndex = i * 6;
            int inner1 = i * 2;
            int outer1 = i * 2 + 1;
            int inner2 = (i + 1) * 2;
            int outer2 = (i + 1) * 2 + 1;

            triangles[vIndex] = inner1;
            triangles[vIndex + 1] = outer1;
            triangles[vIndex + 2] = inner2;

            triangles[vIndex + 3] = outer1;
            triangles[vIndex + 4] = outer2;
            triangles[vIndex + 5] = inner2;
        }

        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.triangles = triangles;
        _mesh.RecalculateNormals();
    }

    private ViewCastInfo ViewCast(float globalAngle)
    {
        Vector3 dir = Quaternion.Euler(0, 0, globalAngle) * Vector3.right;
        RaycastHit2D hit = Physics2D.Raycast(_origin, dir, viewDistance, obstacleMask);
        
        if (hit.collider != null)
        {
            // ИСПРАВЛЕНИЕ: приводим hit.point к Vector3
            Vector3 hitPoint3D = new Vector3(hit.point.x, hit.point.y, 0f);
            
            // Проталкиваем точку внутрь стены, чтобы меш тьмы начинался ЗА стеной
            Vector3 paddedPoint = hitPoint3D + dir * wallPadding;
            return new ViewCastInfo(true, paddedPoint, hit.distance + wallPadding);
        }
        
        return new ViewCastInfo(false, _origin + dir * viewDistance, viewDistance);
    }

    public struct ViewCastInfo
    {
        public bool Hit;
        public Vector3 Point;
        public float Dist;
        
        public ViewCastInfo(bool hit, Vector3 point, float dist)
        {
            Hit = hit; Point = point; Dist = dist;
        }
    }
}