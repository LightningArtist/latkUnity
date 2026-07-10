using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TiltStroke : MonoBehaviour {

    private LatkStrokeRenderer ren;

	private void Awake() {
        ren = LatkStrokeRenderer.getOrAdd(gameObject);
	}

	public void init(List<Vector3> _positions, float _brushSize, Color _brushColor) {
        ren.updateGeometry(_positions);
        ren.setWidth(_brushSize);
        ren.setColors(_brushColor, _brushColor);
    }

}
