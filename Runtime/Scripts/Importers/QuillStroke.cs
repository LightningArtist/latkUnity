using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class QuillStroke : MonoBehaviour {

    private LatkStrokeRenderer ren;

	private void Awake() {
        ren = LatkStrokeRenderer.getOrAdd(gameObject);
	}

	public void init(List<Vector3> _positions, List<Color> _colors, List<float> _widths) {
        // Every Quill vertex stores color and pressure, but as a shortcut you can take the middle color and width value for the stroke
        float brushSize = _widths[(int) (_widths.Count / 2)];
        Color brushColor = _colors[(int) (_colors.Count / 2)];

        ren.updateGeometry(_positions);
        ren.setWidth(brushSize);
        ren.setColors(brushColor, brushColor);
    }

}
