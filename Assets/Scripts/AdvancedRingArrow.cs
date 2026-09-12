using UnityEngine;

public class AdvancedRingArrow : MonoBehaviour 
{
    [Header("Arrow Components")]
    public LineRenderer mainLine;
    public LineRenderer arrowHead1;
    public LineRenderer arrowHead2;
    
    [Header("Arrow Settings")]
    public float maxArrowDistance = 20f;
    public float minArrowDistance = 3f;
    public float arrowHeadSize = 1.5f;
    public float arrowHeadAngle = 25f;
    public Color arrowColor = Color.cyan;
    
    [Header("References")]
    public Transform droneTransform;
    public Transform currentTargetRing;
    
    void Start() 
    {
        SetupLineRenderers();
    }
    
    void SetupLineRenderers() 
    {
        if (mainLine == null) mainLine = gameObject.AddComponent<LineRenderer>();
        mainLine.positionCount = 2;
        mainLine.startWidth = 0.15f;
        mainLine.endWidth = 0.05f;
        mainLine.material = CreateArrowMaterial();
        
        SetupArrowHeadLine(ref arrowHead1);
        SetupArrowHeadLine(ref arrowHead2);
    }
    
    void SetupArrowHeadLine(ref LineRenderer line) 
    {
        if (line == null) {
            GameObject go = new GameObject("ArrowHead");
            go.transform.SetParent(transform);
            line = go.AddComponent<LineRenderer>();
        }
        
        line.positionCount = 2;
        line.startWidth = 0.1f;
        line.endWidth = 0.02f;
        line.material = CreateArrowMaterial();
    }
    
    Material CreateArrowMaterial() 
    {
        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = arrowColor;
        return mat;
    }
    
    void Update() 
    {
        if (droneTransform != null && currentTargetRing != null) 
        {
            UpdateArrow();
        }
    }
    
    void UpdateArrow() 
    {
        Vector3 dronePos = droneTransform.position;
        Vector3 ringPos = currentTargetRing.position;
        float distance = Vector3.Distance(dronePos, ringPos);
   
        bool showArrow = distance >= minArrowDistance && distance <= maxArrowDistance;
        SetArrowVisibility(showArrow);
        
        if (!showArrow) return;

        Vector3 direction = (ringPos - dronePos).normalized;
        float arrowLength = Mathf.Min(distance * 0.3f, 8f); 
        Vector3 arrowEnd = dronePos + direction * arrowLength;
        
        mainLine.SetPosition(0, dronePos + droneTransform.forward * 1f); 
        mainLine.SetPosition(1, arrowEnd);
        
        UpdateArrowHead(arrowEnd, direction);
    }
    
    void UpdateArrowHead(Vector3 arrowTip, Vector3 direction) 
    {
        Vector3 perpendicular = Vector3.Cross(direction, Vector3.up);
        if (perpendicular.magnitude < 0.1f) {
            perpendicular = Vector3.Cross(direction, Vector3.right);
        }
        perpendicular = perpendicular.normalized;
        
        Vector3 arrowHeadDir1 = Quaternion.AngleAxis(arrowHeadAngle, perpendicular) * -direction;
        Vector3 arrowHeadDir2 = Quaternion.AngleAxis(-arrowHeadAngle, perpendicular) * -direction;
        
        Vector3 arrowHeadEnd1 = arrowTip + arrowHeadDir1 * arrowHeadSize;
        Vector3 arrowHeadEnd2 = arrowTip + arrowHeadDir2 * arrowHeadSize;
        
        arrowHead1.SetPosition(0, arrowTip);
        arrowHead1.SetPosition(1, arrowHeadEnd1);
        
        arrowHead2.SetPosition(0, arrowTip);
        arrowHead2.SetPosition(1, arrowHeadEnd2);
    }
    
    void SetArrowVisibility(bool visible) 
    {
        mainLine.enabled = visible;
        arrowHead1.enabled = visible;
        arrowHead2.enabled = visible;
    }
    
    public void SetTargetRing(Transform newTarget) 
    {
        currentTargetRing = newTarget;
    }
}
