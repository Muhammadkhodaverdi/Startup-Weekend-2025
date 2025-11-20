// GridCell.cs
using UnityEngine;

[System.Serializable]
public class GridCell
{
    public Vector3 worldPos;
    public int index;
    public float score = 0f;         // accumulated gaze score
    public bool isWallCell = false;  // true if cell is on/near wall
}
