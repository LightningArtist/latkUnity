using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LatkFrame : MonoBehaviour {

    public Vector3 parentPos = Vector3.zero;
    public LatkLayer parentLayer;

    [HideInInspector] public List<LatkStroke> brushStrokeList;
	[HideInInspector] public bool isDuplicate = false;

    // Setting this true wakes the frame; it refreshes on the next Update and sleeps again,
    // so clean frames cost no per-frame work.
    public bool isDirty {
        get { return dirty; }
        set {
            dirty = value;
            if (dirty) enabled = true;
        }
    }

    private bool dirty = false;

    private void Update() {
		if (dirty) refresh();
        enabled = false;
	}

	public void showFrame(bool _b) {
		for (int i = 0; i < brushStrokeList.Count; i++) {
			brushStrokeList[i].gameObject.SetActive(_b);
			brushStrokeList[i].isDirty = dirty;
		}

        dirty = false;
	}

	public void refresh() {
		if (brushStrokeList != null) {
			for (int i=0; i<brushStrokeList.Count; i++) {
				brushStrokeList[i].isDirty = true;
			}
		}

        dirty = false;
	}

	public void reset() {
		if (brushStrokeList != null) {
			for (int i=0; i<brushStrokeList.Count; i++) {
				Destroy(brushStrokeList[i].gameObject);
			}
			brushStrokeList = new List<LatkStroke>();
		}
	}

    public void setFrameBrightness(float _f) {
        for (int i = 0; i < brushStrokeList.Count; i++) {
            brushStrokeList[i].setBrushBrightness(_f);
        }
    }

}
