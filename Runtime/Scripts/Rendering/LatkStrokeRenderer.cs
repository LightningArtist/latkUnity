using System.Collections.Generic;
using UnityEngine;

// Rendering backend for a stroke. LatkStroke and the importers only talk to this class;
// to render strokes with something other than a LineRenderer, subclass this and put it
// on the brush prefab. When a prefab has no LatkStrokeRenderer, the LineRenderer-backed
// LatkLineRenderer is added automatically for backwards compatibility.
public abstract class LatkStrokeRenderer : MonoBehaviour {

    // Push the current point list to the underlying renderer. A count under 2 should hide the stroke.
    public abstract void updateGeometry(List<Vector3> points);

    public abstract void setWidth(float width);

    // Set a single flat color for the whole stroke.
    public abstract void setColor(Color color);

    // Backends without gradient support fall back to the start color.
    public virtual void setColors(Color startColor, Color endColor) {
        setColor(startColor);
    }

    public abstract void setStrokeMaterial(Material mat);

    public abstract void setVisible(bool visible);

    // Optional point reduction. Backends that support it must write the reduced
    // points back into the list and return true.
    public virtual bool trySimplify(float tolerance, List<Vector3> points) {
        return false;
    }

    public static LatkStrokeRenderer getOrAdd(GameObject go) {
        LatkStrokeRenderer ren = go.GetComponent<LatkStrokeRenderer>();
        if (ren == null) ren = go.AddComponent<LatkLineRenderer>();
        return ren;
    }

}
