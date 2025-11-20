using System.Collections;
using UnityEngine;

public class AgentGazeScorer : MonoBehaviour
{
    [Header("References")]
    public Transform visionOrigin;
    public GridHeatmapManager gridManager;

    [Header("Vision Parameters")]
    public float gazeMaxDistance = 10f;
    [Range(0f, 180f)] public float gazeFOV = 60f;  // full cone angle
    public float angleFalloffPower = 2f;          // sharper falloff with higher
    public float distanceFalloffPower = 1f;
    public float scorePerHit = 1f;                // base score to add per check

    [Header("Update")]
    public float updateInterval = 0.1f;           // update frequency in seconds
    public bool useOcclusionRaycast = false;      // optional occlusion check (slower)
    public LayerMask occlusionMask;               // what blocks view (walls/obstacles)

    private RaycastHit[] rayHits = new RaycastHit[2];

    void Start()
    {
        if (visionOrigin == null) visionOrigin = transform;
        if (gridManager == null)
        {
            Debug.LogError("GridHeatmapManager reference missing.");
            enabled = false;
            return;
        }
        StartCoroutine(UpdateLoop());
    }

    IEnumerator UpdateLoop()
    {
        var wait = new WaitForSeconds(updateInterval);

        while (true)
        {
            ScoreCells();
            yield return wait;
        }
    }

    void ScoreCells()
    {
        var cells = gridManager.wallCells;
        Vector3 forward = visionOrigin.forward;
        Vector3 origin = visionOrigin.position;

        float halfAngle = gazeFOV * 0.5f * Mathf.Deg2Rad;
        float cosHalfAngle = Mathf.Cos(halfAngle);

        for (int i = 0; i < cells.Count; i++)
        {
            GridCell c = cells[i];
            Vector3 toCell = c.worldPos - origin;
            float dist = toCell.magnitude;
            if (dist > gazeMaxDistance) continue;

            Vector3 dir = toCell / dist;
            // Cone check using dot (no trig heavy calls)
            float dot = Vector3.Dot(forward, dir);
            if (dot < cosHalfAngle) continue; // outside cone

            // optional occlusion check (single raycast per cell -> can be heavy if many cells; leave opt-in)
            if (useOcclusionRaycast)
            {
                Ray ray = new Ray(origin, dir);
                int hitCount = Physics.RaycastNonAlloc(ray, rayHits, dist + 0.01f, occlusionMask);
                if (hitCount > 0)
                {
                    // if something hit before cell, it's occluded
                    // we consider occluded if any hit occurs (you can refine logic by checking distances)
                    continue;
                }
            }

            // compute score contribution: based on angle & distance (you can tune formula)
            // angleFactor: prefer center of cone (dot close to 1)
            float angleNormalized = Mathf.Pow(Mathf.Clamp01((dot - cosHalfAngle) / (1f - cosHalfAngle)), angleFalloffPower);
            float distNormalized = 1f - Mathf.Pow(Mathf.Clamp01(dist / gazeMaxDistance), distanceFalloffPower);

            float contribution = scorePerHit * angleNormalized * distNormalized;

            c.score += contribution;

            //if (c.score > gridManager.maxScoreSoFar) gridManager.maxScoreSoFar = c.score;
        }
    }
}
