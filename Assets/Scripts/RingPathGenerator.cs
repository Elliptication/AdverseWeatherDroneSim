using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class RingPathGenerator : MonoBehaviour 
{

    private RingCourseWithArrow ringCourseWithArrow;

    [Header("Flight Path Definition")]
    public Vector3 startPoint = Vector3.zero;
    public Vector3 endPoint = Vector3.forward * 50f;
    public AnimationCurve pathCurve = AnimationCurve.Linear(0, 0, 1, 0); // Y deviation over path length
    public float pathWidth = 10f; // Lateral deviation from straight flight path
    
    [Header("Vertical Variation")]
    public float verticalVariation = 5f; // Additional random vertical variation
    public AnimationCurve verticalIntensityCurve = AnimationCurve.EaseInOut(0, 0.3f, 1, 1f); // How much vertical variation over course
    public bool usePerlinNoise = true; // Use Perlin noise for smooth vertical changes
    public float perlinNoiseScale = 0.1f; // Scale of Perlin noise sampling
    public Vector2 perlinOffset = Vector2.zero; // Offset for Perlin noise sampling
    
    [Header("Ring Generation")]
    public GameObject ringPrefab;
    public int numberOfRings = 15;
    public Vector2 ringSpacing = new Vector2(8f, 15f); // Min/Max distance between rings along flight path
    
    [Header("Ring Orientation")]
    public bool orientRingsPerpendicularToPath = true; // Rings face the flight direction
    [Range(0f, 360f)] public float ringRotationVariance = 30f; // Random roll around flight axis
    public bool smoothDirectionTransitions = true; // Smooth direction changes between rings
    
    [Header("Difficulty Progression")]
    public AnimationCurve ringScaleCurve = AnimationCurve.Linear(0, 2f, 1, 0.8f); // Scale over course progress
    public AnimationCurve lateralDeviationCurve = AnimationCurve.Linear(0, 0.2f, 1, 1f); // Lateral randomness over progress
    
    private List<GameObject> generatedRings = new List<GameObject>();
    private List<Vector3> ringPositions = new List<Vector3>();
    private List<Vector3> flightDirections = new List<Vector3>();

    [ContextMenu("Generate Directional Path Course")]

    private void Start()
    {
        ringCourseWithArrow = FindAnyObjectByType<RingCourseWithArrow>();
    }

    public void GenerateDirectionalPathCourse()
    {
        ClearExistingRings();
        ringPositions.Clear();
        flightDirections.Clear();

        Vector3 primaryFlightDirection = (endPoint - startPoint).normalized;
        float totalPathLength = Vector3.Distance(startPoint, endPoint);

        float currentDistance = 0f;
        int ringIndex = 0;
        Vector3 lastFlightDirection = primaryFlightDirection;

        while (currentDistance < totalPathLength && ringIndex < numberOfRings)
        {
            float progress = currentDistance / totalPathLength;

            // Generate ring position along flight path
            Vector3 position = GenerateRingPositionOnFlightPath(progress, primaryFlightDirection);
            ringPositions.Add(position);

            // Calculate flight direction at this ring
            Vector3 flightDirection = CalculateFlightDirectionAtRing(ringIndex, primaryFlightDirection, lastFlightDirection);
            flightDirections.Add(flightDirection);

            CreateDirectionalRing(position, flightDirection, progress, ringIndex);

            lastFlightDirection = flightDirection;

            // Calculate next ring distance along flight path
            float nextDistance = Random.Range(ringSpacing.x, ringSpacing.y);
            currentDistance += nextDistance;
            ringIndex++;
        }

        GameObject[] ringArray = new GameObject[generatedRings.Count];

        for (int i = 0; i < generatedRings.Count; i++)
        {
            ringArray[i] = generatedRings[i];
        }

        ringCourseWithArrow.SetRingArray(ringArray);

        Debug.Log($"Generated {generatedRings.Count} rings along flight path from {startPoint} to {endPoint}");
    }
    
    Vector3 GenerateRingPositionOnFlightPath(float progress, Vector3 primaryFlightDirection) 
    {
        // Base position along straight flight path
        Vector3 basePosition = Vector3.Lerp(startPoint, endPoint, progress);
        
        // Add vertical deviation based on curve
        float verticalOffset = pathCurve.Evaluate(progress);
        
        // Add additional vertical variation
        float additionalVertical = 0f;
        float verticalIntensity = verticalIntensityCurve.Evaluate(progress);
        
        if (usePerlinNoise) 
        {
            // Use Perlin noise for smooth vertical variation
            float noiseValue = Mathf.PerlinNoise(progress * perlinNoiseScale + perlinOffset.x, perlinOffset.y);
            additionalVertical = (noiseValue - 0.5f) * 2f * verticalVariation * verticalIntensity;
        } 
        else 
        {
            // Use random variation
            additionalVertical = Random.Range(-verticalVariation, verticalVariation) * verticalIntensity;
        }
        
        // FIXED: Actually apply both vertical offsets
        basePosition += Vector3.up * (verticalOffset * 30 + additionalVertical);
        
        // Add lateral deviation perpendicular to flight direction
        Vector3 lateralDirection = Vector3.Cross(primaryFlightDirection, Vector3.up).normalized;
        if (lateralDirection.magnitude < 0.1f) 
        {
            lateralDirection = Vector3.Cross(primaryFlightDirection, Vector3.right).normalized;
        }
        
        float lateralAmount = lateralDeviationCurve.Evaluate(progress);
        float lateralOffset = Random.Range(-pathWidth * lateralAmount, pathWidth * lateralAmount);
        basePosition += lateralDirection * lateralOffset;
        
        return basePosition;
    }
    
    Vector3 CalculateFlightDirectionAtRing(int ringIndex, Vector3 primaryDirection, Vector3 lastDirection) 
    {
        if (ringIndex == 0) 
        {
            return primaryDirection;
        }
        
        if (smoothDirectionTransitions && ringIndex > 0) 
        {
            // Calculate direction based on movement between ring positions
            Vector3 movementDirection = (ringPositions[ringIndex] - ringPositions[ringIndex - 1]).normalized;
            
            // Blend with primary direction for consistency
            float blendFactor = 0.7f; // How much to favor actual movement vs primary direction
            Vector3 blendedDirection = Vector3.Slerp(primaryDirection, movementDirection, blendFactor).normalized;
            
            // Smooth with previous direction to avoid abrupt changes
            return Vector3.Slerp(lastDirection, blendedDirection, 0.8f).normalized;
        }
        
        return primaryDirection;
    }
    
    void CreateDirectionalRing(Vector3 position, Vector3 flightDirection, float progress, int index) 
    {
        GameObject ring = Instantiate(ringPrefab, position, Quaternion.identity, transform);
        ring.name = $"FlightRing_{index:00}";
        
        // Scale based on progression
        float scale = ringScaleCurve.Evaluate(progress);
        ring.transform.localScale = Vector3.one * scale;
        
        // Orient ring perpendicular to flight direction
        if (orientRingsPerpendicularToPath) 
        {
            // Ring should face the flight direction (be perpendicular to flight path)
            Quaternion lookRotation = Quaternion.LookRotation(flightDirection);
            
            // Add random rotation around the flight axis for variety
            if (ringRotationVariance > 0) 
            {
                float randomRoll = Random.Range(-ringRotationVariance, ringRotationVariance);
                lookRotation *= Quaternion.AngleAxis(randomRoll, Vector3.forward);
            }
            
            ring.transform.rotation = lookRotation;
        }
        
        // Setup ring detector
        RingDetector detector = ring.GetComponent<RingDetector>();
        if (detector != null) 
        {
            detector.ringIndex = index;
        }
        
        generatedRings.Add(ring);
    }
    
    void ClearExistingRings() 
    {
        foreach (GameObject ring in generatedRings) 
        {
            if (ring != null) 
            {
                DestroyImmediate(ring);
            }
        }
        generatedRings.Clear();
    }
    
    // Get flight path information for other systems
    public Vector3[] GetFlightPath() 
    {
        return ringPositions.ToArray();
    }
    
    public Vector3[] GetFlightDirections() 
    {
        return flightDirections.ToArray();
    }
    
    public Vector3 GetFlightDirectionAtRing(int ringIndex) 
    {
        if (ringIndex >= 0 && ringIndex < flightDirections.Count) 
        {
            return flightDirections[ringIndex];
        }
        return (endPoint - startPoint).normalized;
    }

    public void ClearCourse()
    {
        ClearExistingRings();
    }
    
    void OnDrawGizmosSelected() 
    {
        // Draw primary flight path line
        Gizmos.color = Color.red;
        Gizmos.DrawLine(startPoint, endPoint);
        DrawArrowGizmo(endPoint, (endPoint - startPoint).normalized);
        
        // Draw flight path boundaries
        Vector3 primaryDirection = (endPoint - startPoint).normalized;
        Vector3 lateralDirection = Vector3.Cross(primaryDirection, Vector3.up).normalized;
        if (lateralDirection.magnitude < 0.1f) 
        {
            lateralDirection = Vector3.Cross(primaryDirection, Vector3.right).normalized;
        }
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(startPoint + lateralDirection * pathWidth, endPoint + lateralDirection * pathWidth);
        Gizmos.DrawLine(startPoint - lateralDirection * pathWidth, endPoint - lateralDirection * pathWidth);
        
        // Draw start and end points
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startPoint, 2f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(endPoint, 2f);
        
        // Draw actual flight path and ring orientations
        if (ringPositions.Count > 0) 
        {
            // Draw flight path through rings
            Gizmos.color = Color.magenta;
            for (int i = 1; i < ringPositions.Count; i++) 
            {
                Gizmos.DrawLine(ringPositions[i-1], ringPositions[i]);
            }
            
            // Draw ring positions and orientations
            for (int i = 0; i < ringPositions.Count; i++) 
            {
                // Ring position
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(ringPositions[i], 1f);
                
                // Flight direction through ring
                if (i < flightDirections.Count) 
                {
                    Vector3 flightDir = flightDirections[i];
                    
                    // Draw flight direction arrow
                    Gizmos.color = Color.blue;
                    Gizmos.DrawRay(ringPositions[i], flightDir * 4f);
                    DrawArrowGizmo(ringPositions[i] + flightDir * 4f, flightDir);
                    
                    // Draw ring plane (perpendicular to flight direction)
                    Vector3 perpendicular1 = Vector3.Cross(flightDir, Vector3.up).normalized;
                    if (perpendicular1.magnitude < 0.1f) 
                    {
                        perpendicular1 = Vector3.Cross(flightDir, Vector3.right).normalized;
                    }
                    Vector3 perpendicular2 = Vector3.Cross(flightDir, perpendicular1).normalized;
                    
                    Gizmos.color = Color.white;
                    float ringRadius = 2f;
                    // Draw ring outline
                    for (int j = 0; j < 12; j++) 
                    {
                        float angle1 = (j / 12f) * Mathf.PI * 2f;
                        float angle2 = ((j + 1) / 12f) * Mathf.PI * 2f;
                        
                        Vector3 point1 = ringPositions[i] + perpendicular1 * Mathf.Cos(angle1) * ringRadius + perpendicular2 * Mathf.Sin(angle1) * ringRadius;
                        Vector3 point2 = ringPositions[i] + perpendicular1 * Mathf.Cos(angle2) * ringRadius + perpendicular2 * Mathf.Sin(angle2) * ringRadius;
                        
                        Gizmos.DrawLine(point1, point2);
                    }
                }
            }
        }
        
        // Draw path curve preview (vertical deviation) with variation envelope
        Gizmos.color = Color.cyan;
        for (float t = 0; t <= 1f; t += 0.05f) 
        {
            Vector3 pos = Vector3.Lerp(startPoint, endPoint, t);
            pos += Vector3.up * pathCurve.Evaluate(t) * 30;
            
            // Show vertical variation envelope
            float verticalIntensity = verticalIntensityCurve.Evaluate(t);
            float maxVerticalVar = verticalVariation * verticalIntensity;
            
            Gizmos.DrawWireSphere(pos, 0.3f);
            
            // Draw vertical variation bounds
            if (verticalVariation > 0) 
            {
                Gizmos.color = Color.gray;
                Gizmos.DrawWireSphere(pos + Vector3.up * maxVerticalVar, 0.1f);
                Gizmos.DrawWireSphere(pos - Vector3.up * maxVerticalVar, 0.1f);
                Gizmos.color = Color.cyan;
            }
        }
        
        #if UNITY_EDITOR
        // Draw labels
        UnityEditor.Handles.Label(startPoint + Vector3.up * 3f, "Flight Start");
        UnityEditor.Handles.Label(endPoint + Vector3.up * 3f, "Flight End");
        UnityEditor.Handles.Label(Vector3.Lerp(startPoint, endPoint, 0.5f) + Vector3.up * 8f, 
            $"Rings perpendicular to flight path\nPath Width: {pathWidth}m\nVertical Variation: {verticalVariation}m\nRings: {numberOfRings}");
        #endif
    }
    
    void DrawArrowGizmo(Vector3 position, Vector3 direction) 
    {
        Vector3 right = Vector3.Cross(direction, Vector3.up).normalized;
        if (right.magnitude < 0.1f) right = Vector3.Cross(direction, Vector3.right).normalized;
        
        Vector3 arrowHead1 = position + (direction * -2f + right * 1f);
        Vector3 arrowHead2 = position + (direction * -2f - right * 1f);
        
        Gizmos.DrawLine(position, arrowHead1);
        Gizmos.DrawLine(position, arrowHead2);
    }
}