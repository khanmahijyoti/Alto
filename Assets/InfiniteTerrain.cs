using UnityEngine;
using System.Collections.Generic;

public class EndlessMeshTerrain : MonoBehaviour
{
    [Header("Generator Settings")]
    public Transform player;
    public Material terrainMaterial;
    public int pointsPerChunk = 50;
    public float distanceBetweenPoints = 1f;
    public float terrainDepth = 50f;

    [Header("Unpredictable Noise")]
    public float amplitude = 5f;
    public float frequency = 0.1f;
    public float downwardSlope = 0.2f;
    public float noiseSeed;

    private List<GameObject> activeChunks = new List<GameObject>();
    private float lastX = 0f;
    private float chunkWidth;

    void Start()
    {
        noiseSeed = Random.Range(0f, 10000f);
        chunkWidth = (pointsPerChunk - 1) * distanceBetweenPoints;
        
        // Spawn first 3 chunks to start
        for (int i = 0; i < 3; i++) GenerateChunk();
    }

    void Update()
    {
        // If player is getting close to the end of our current terrain, spawn more
        if (player.position.x > lastX - (chunkWidth * 2))
        {
            GenerateChunk();
        }

        // Clean up old chunks far behind the player to save memory
        if (activeChunks.Count > 5 && activeChunks[0].transform.position.x < player.position.x - chunkWidth * 2)
        {
            Destroy(activeChunks[0]);
            activeChunks.RemoveAt(0);
        }
    }

    void GenerateChunk()
    {
        GameObject chunk = new GameObject("TerrainChunk");
        chunk.transform.SetParent(transform);
        chunk.layer = LayerMask.NameToLayer("Ground"); // CRUCIAL for your raycasts!

        MeshFilter mf = chunk.AddComponent<MeshFilter>();
        MeshRenderer mr = chunk.AddComponent<MeshRenderer>();
        EdgeCollider2D edge = chunk.AddComponent<EdgeCollider2D>();

        mr.material = terrainMaterial;

        Vector2[] colliderPoints = new Vector2[pointsPerChunk];
        Vector3[] vertices = new Vector3[pointsPerChunk * 2];
        int[] triangles = new int[(pointsPerChunk - 1) * 6];

        for (int i = 0; i < pointsPerChunk; i++)
        {
            float x = lastX + (i * distanceBetweenPoints);
            
            // --- THE UNPREDICTABLE MATH ---
            // Using PerlinNoise instead of Sine makes the hills look varied and natural
            float y = (Mathf.PerlinNoise(x * frequency + noiseSeed, 0) * amplitude) - (x * downwardSlope);
            
            colliderPoints[i] = new Vector2(x, y);
            vertices[i * 2] = new Vector3(x, y, 0); 
            vertices[i * 2 + 1] = new Vector3(x, y - terrainDepth, 0); 

            if (i < pointsPerChunk - 1)
            {
                int ti = i * 6;
                int vi = i * 2;
                triangles[ti] = vi; triangles[ti + 1] = vi + 2; triangles[ti + 2] = vi + 1;
                triangles[ti + 3] = vi + 1; triangles[ti + 4] = vi + 2; triangles[ti + 5] = vi + 3;
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mf.mesh = mesh;
        edge.points = colliderPoints;

        activeChunks.Add(chunk);
        lastX += chunkWidth; // Update the starting point for the next chunk
    }
}