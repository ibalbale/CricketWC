using UnityEngine;
using System.Collections.Generic;

public static class CricketBallAppearance
{
    public static void Build(Transform root, Material leather)
    {
        // Sphere is already scaled to 72 mm diameter. Coordinates below
        // are in its unit-diameter local space. All seam geometry is visual.
        Material thread = new Material(leather);
        thread.color = new Color(.69f, .61f, .47f);
        if (thread.HasProperty("_Smoothness")) thread.SetFloat("_Smoothness", .27f);
        var verts = new List<Vector3>(); var triangles = new List<int>();
        for (int row = -1; row <= 1; row += 2)
        {
            for (int k = 0; k < 64; k++)
            {
                float a = k * Mathf.PI * 2f / 64;
                float z = row * .033f;
                int start = verts.Count;
                for (int side = 0; side < 4; side++)
                {
                    float angle = a + ((side & 1) == 0 ? -.014f : .014f);
                    float y = z + (side < 2 ? -.009f : .009f);
                    float r = Mathf.Sqrt(.25f - y*y) + .006f;
                    verts.Add(new Vector3(r*Mathf.Cos(angle), y, r*Mathf.Sin(angle)));
                }
                triangles.AddRange(new[]{start,start+2,start+1,start+1,start+2,start+3});
            }
        }
        var seam = new GameObject("Raised leather stitches");
        seam.transform.SetParent(root, false);
        var mesh = new Mesh { name = "Ball seam stitches" };
        mesh.SetVertices(verts); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
        seam.AddComponent<MeshFilter>().sharedMesh = mesh;
        seam.AddComponent<MeshRenderer>().sharedMaterial = thread;
    }
}
