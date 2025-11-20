using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class GridHeatmapManager : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private Vector3 gridOrigin = Vector3.zero;
    [SerializeField] private int sizeX = 40;
    [SerializeField] private int sizeY = 10;
    [SerializeField] private int sizeZ = 40;
    [SerializeField] private float cellSize = 0.5f;

    [Header("Wall Detection")]
    [SerializeField] private LayerMask wallLayerMask;     // layer(s) that represent walls
    [SerializeField] private float checkSphereRadius = 0.22f;
    [SerializeField] private float wallThreshold = 0.1f;  // if physics overlap then it's wall cell

    [Header("Heatmap Visualization")]
    [SerializeField] private Gradient cellGradient;
    [SerializeField] private float maxScoreSoFar = 1.0f;

    [Header("Performance")]
    [SerializeField] private bool debugDrawCells = false;
    [SerializeField] private float updateInterval = 0.5f;

    private float timeSinceLastUpdate = 0f;

    // internal
    [HideInInspector] public List<GridCell> wallCells = new List<GridCell>();
    private ParticleSystem ps;
    private ParticleSystem.Particle[] particles;

    void Start()
    {
        ps = GetComponent<ParticleSystem>();
        BuildGridAndFindWallCells();
        SetupParticles();
    }
    void Update()
    {
        timeSinceLastUpdate += Time.deltaTime;
        if (timeSinceLastUpdate >= updateInterval)
        {
            UpdateParticlesFromScores();
            timeSinceLastUpdate = 0f;
        }
    }
    void BuildGridAndFindWallCells()
    {
        wallCells.Clear();
        int index = 0;

        Vector3 start = gridOrigin;
        for (int x = 0; x < sizeX; x++)
        {
            for (int y = 0; y < sizeY; y++)
            {
                for (int z = 0; z < sizeZ; z++)
                {
                    Vector3 cellCenter = start + new Vector3(
                        (x + 0.5f) * cellSize,
                        (y + 0.5f) * cellSize,
                        (z + 0.5f) * cellSize
                    );

                    // CheckSphere to see if this cell is overlapping a wall
                    if (Physics.CheckSphere(cellCenter, checkSphereRadius, wallLayerMask))
                    {
                        GridCell c = new GridCell() { worldPos = cellCenter, index = index, isWallCell = true };
                        wallCells.Add(c);
                    }
                    index++;
                }
            }
        }

        Debug.Log($"Grid built. wallCells count: {wallCells.Count}");
    }
    void SetupParticles()
    {
        if (ps == null)
        {
            Debug.LogWarning("No ParticleSystem assigned or found.");
            return;
        }

        int n = wallCells.Count;
        particles = new ParticleSystem.Particle[n];

        for (int i = 0; i < n; i++)
        {
            particles[i].position = wallCells[i].worldPos;
            particles[i].startSize = cellSize * 1.1f;
            particles[i].startLifetime = float.MaxValue;
            particles[i].remainingLifetime = float.MaxValue;
            particles[i].startColor = Color.blue;
        }

        ps.SetParticles(particles, n);
    }
    // Public - call to update particle colors from external scorer
    public void UpdateParticlesFromScores()
    {
        if (ps == null || particles == null) return;
        int n = wallCells.Count;

        for (int i = 0; i < n; i++)
        {
            float normalized = 0f;
            if (maxScoreSoFar > 0f) normalized = Mathf.Clamp01(wallCells[i].score / maxScoreSoFar);
            Color c = cellGradient.Evaluate(normalized);
            particles[i].startColor = c;
            // position might change if you want particle to float slightly - keep it fixed for now
            particles[i].position = wallCells[i].worldPos;
        }
        ps.SetParticles(particles, n);
    }
    private void OnDrawGizmos()
    {
        DrawGrid();
    }

    void DrawGrid()
    {
        if (!debugDrawCells) return;

        Gizmos.color = Color.white;
        for (int y = 0; y <= sizeY; y++)
            for (int z = 0; z <= sizeZ; z++)
                DrawLine(gridOrigin + new Vector3(0, y * cellSize, z * cellSize),
                         gridOrigin + new Vector3(sizeX * cellSize, y * cellSize, z * cellSize));

        for (int x = 0; x <= sizeX; x++)
            for (int z = 0; z <= sizeZ; z++)
                DrawLine(gridOrigin + new Vector3(x * cellSize, 0, z * cellSize),
                         gridOrigin + new Vector3(x * cellSize, sizeY * cellSize, z * cellSize));

        for (int x = 0; x <= sizeX; x++)
            for (int y = 0; y <= sizeY; y++)
                DrawLine(gridOrigin + new Vector3(x * cellSize, y * cellSize, 0),
                         gridOrigin + new Vector3(x * cellSize, y * cellSize, sizeZ * cellSize));
    }

    void DrawLine(Vector3 a, Vector3 b)
    {
        Gizmos.DrawLine(a, b);
    }
}
