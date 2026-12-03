using UnityEngine;

public static class TriangleMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        Mesh mesh = new Mesh();

        float halfW = width * 0.5f;
        float halfD = depth * 0.5f;

        // 4 corners of the base, plus 1 point at the top
        Vector3[] vertices = new Vector3[5]
        {
            new Vector3(-halfW, 0, -halfD), //bottom front-left
            new Vector3( halfW, 0, -halfD), //bottom front-right
            new Vector3( halfW, 0,  halfD), //bottom back-right
            new Vector3(-halfW, 0,  halfD), //bottom back-left
            new Vector3( 0, height, 0)     //top
        };

        int[] triangles = new int[]
        {

            0, 4, 1, 
            1, 4, 2, 
            2, 4, 3, 
            3, 4, 0,
            // Bottom base
            0, 1, 2,
            0, 2, 3
        };

        Vector2[] uvs = new Vector2[5]
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f)
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}