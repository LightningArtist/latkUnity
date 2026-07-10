using System.Collections.Generic;
using UnityEngine;

// Default stroke rendering backend, using the Unity LineRenderer.
public class LatkLineRenderer : LatkStrokeRenderer {

    [HideInInspector] public LineRenderer lineRen;

    private MaterialPropertyBlock block;
    private int colorID;
    private Vector3[] positionBuffer = new Vector3[0];

    private void Awake() {
        lineRen = GetComponent<LineRenderer>();
        if (lineRen == null) lineRen = gameObject.AddComponent<LineRenderer>();
        colorID = Shader.PropertyToID("_Color");
        block = new MaterialPropertyBlock();
        lineRen.enabled = false;
    }

    public override void updateGeometry(List<Vector3> points) {
        int count = points != null ? points.Count : 0;
        lineRen.enabled = count > 1;
        if (positionBuffer.Length < count) positionBuffer = new Vector3[Mathf.NextPowerOfTwo(count)];
        for (int i = 0; i < count; i++) {
            positionBuffer[i] = points[i];
        }
        lineRen.positionCount = count;
        // SetPositions ignores buffer entries past positionCount, so the oversized buffer is safe
        if (count > 0) lineRen.SetPositions(positionBuffer);
    }

    public override void setWidth(float width) {
        lineRen.startWidth = lineRen.endWidth = width;
    }

    public override void setColor(Color color) {
        block.SetColor(colorID, color);
        lineRen.SetPropertyBlock(block);
    }

    public override void setColors(Color startColor, Color endColor) {
        lineRen.startColor = startColor;
        lineRen.endColor = endColor;
    }

    public override void setStrokeMaterial(Material mat) {
        if (mat) lineRen.sharedMaterial = mat;
    }

    public override void setVisible(bool visible) {
        lineRen.enabled = visible && lineRen.positionCount > 1;
    }

    public override bool trySimplify(float tolerance, List<Vector3> points) {
        lineRen.Simplify(tolerance);
        int count = lineRen.positionCount;
        if (positionBuffer.Length < count) positionBuffer = new Vector3[Mathf.NextPowerOfTwo(count)];
        lineRen.GetPositions(positionBuffer);
        points.Clear();
        for (int i = 0; i < count; i++) {
            points.Add(positionBuffer[i]);
        }
        return true;
    }

}
