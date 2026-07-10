/*
LIGHTNING ARTIST TOOLKIT v1.1.0

The Lightning Artist Toolkit was developed with support from:
   Canada Council on the Arts
   Eyebeam Art + Technology Center
   Ontario Arts Council
   Toronto Arts Council
   
Copyright (c) 2019 Nick Fox-Gieg
http://fox-gieg.com

~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~

# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
# 
#     http://www.apache.org/licenses/LICENSE-2.0
# 
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.
*/

using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SimpleJSON;
using ICSharpCode.SharpZipLib.Core;
using ICSharpCode.SharpZipLib.Zip;

public class LightningArtist : MonoBehaviour {

    [Header("~ Objects ~")]
    public Transform target;
    public LatkLayer layerPrefab;
    public LatkFrame framePrefab;
    public LatkStroke brushPrefab;
    public TextMesh textMesh;
    public AudioSource sound;
    public Animator animator;
    public Renderer floorRen;
    public Renderer[] animatorRen;

    public enum BrushMode { ADD, SURFACE, UNLIT };
    [Header("~ Brush Options ~")]
    public BrushMode brushMode = BrushMode.ADD;
    public Material[] brushMat;
    public Color mainColor = new Color(0.5f, 0.5f, 0.5f);
    public Color endColor = new Color(0.5f, 0.5f, 0.5f);
    public bool useEndColor = false;
    public bool fillMeshStrokes = false;
    public bool refineStrokes = false;
    public bool drawWhilePlaying = false;
    public float strokeLife = 5f;
    public bool killStrokes = false;
    public bool useCollisions = false;

    [Header("~ UI Options ~")]
    public float minDistance = -1f; //0.0001f;
    public float brushSize = 0.008f;
    [HideInInspector] public float pushSpeed = 0.01f;
    [HideInInspector] public float pushRange = 0.05f;
    [HideInInspector] public float eraseRange = 0.05f;
    [HideInInspector] public float colorPickRange = 0.05f;

    [Header("~ File Options ~")]
    public string readFileName = "LatkStrokes-saved.json";
    public bool readOnStart = false;
    public bool playOnStart = false;
    public string writeFileName = "LatkStrokes-saved.json";
    public bool useTimestamp = false;
    public bool writePressure = false;
    public bool createFrameWithLayer = false;
    public bool newLayerOnRead = false;
    public bool verbose = false;

    // NONE plays empty frames as empty. 
    // WRITE copies last good frame into empty frame (will save out). 
    // DISPLAY holds last good frame but doesn't copy (won't save out).
    public enum FillEmptyMethod { NONE, WRITE, DISPLAY };
    [Header("~ Display Options ~")]
    public FillEmptyMethod fillEmptyMethod = FillEmptyMethod.DISPLAY;
    public float frameInterval = 12f;
    public int onionSkinRange = 5;
    public int drawTrailLength = 4;
    public float frameBrightNormal = 0.5f;
    public float frameBrightDim = 0.05f;

    [HideInInspector] public List<LatkLayer> layerList;
    [HideInInspector] public int currentLayer = 0;
    [HideInInspector] public bool isDrawing = false;
    [HideInInspector] public JSONNode jsonNode;
    [HideInInspector] public bool clicked = false;
    [HideInInspector] public bool isReadingFile = false;
    [HideInInspector] public bool isWritingFile = false;
    [HideInInspector] public bool isPlaying = false;
    [HideInInspector] public bool showOnionSkin = false;

    [HideInInspector] public bool armReadFile = false;
    [HideInInspector] public bool armWriteFile = false;

    [HideInInspector] public Vector3 lastHit = Vector3.zero;
    [HideInInspector] public Vector3 thisHit = Vector3.zero;
    [HideInInspector] public string url;

    [HideInInspector] public string statusText = "";

    //private bool firstRun = true;
    private float lastFrameTime = 0f;
    private Renderer textMeshRen;
    //private int rememberFrame = 0;
    private float markTime = 0f;
    private Vector2 brushSizeRange = new Vector2(0f, 1f);

    private float normalizedFrameInterval = 0f;
    private string clipName = "Take 001";
    private int clipLayer = 0;
    private float animVal = 0f;
    private Vector3 lastTargetPos = Vector3.zero;

    private float consoleUpdateInterval = 0f;
    //private int debugTextCurrentFrame = 0;
    //private int debugTextLastFrame = 0;
    private int longestLayer = 0;
    private float brushSizeDelta = 0f;

    private Matrix4x4 transformMatrix;
    private Matrix4x4 cameraTransformMatrix;
    private Camera mainCam;
    private int statusFrame = -1;
    private int statusFrameCount = -1;
    private int statusLayer = -1;
    private int statusLayerCount = -1;
    private int statusLongestCount = -1;
    private string lastShownStatus = null;

    private Camera getMainCamera() {
        if (mainCam == null) mainCam = Camera.main;
        return mainCam;
    }

    public void updateTransformMatrix() {
        transformMatrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.localScale);
    }

    public void updateCameraTransformMatrix() {
        Transform camTransform = getMainCamera().transform;
        cameraTransformMatrix = Matrix4x4.TRS(camTransform.position, camTransform.rotation, camTransform.localScale);
    }

    public Vector3 applyTransformMatrix(Vector3 p) {
        return transformMatrix.MultiplyPoint3x4(p);
    }

    public Vector3 applyCameraTransformMatrix(Vector3 p) {
        return cameraTransformMatrix.MultiplyPoint3x4(p);
    }

    void Awake() {
        updateTransformMatrix();
        updateCameraTransformMatrix();
        if (textMesh != null) textMeshRen = textMesh.gameObject.GetComponent<Renderer>();
    }

    void Start() {
        if (!target) target = transform;

        if (floorRen != null) floorRen.enabled = false;

        frameInterval = 1f / frameInterval;
        if (animator != null) normalizedFrameInterval = frameInterval / animator.GetCurrentAnimatorStateInfo(clipLayer).length;

        instantiateLayer();
        instantiateFrame();

        if (readOnStart) {
            armReadFile = true;
        }

        brushSizeDelta = brushSize / 30f;
    }

    void Update() {
    	pushSpeed = pushRange = eraseRange = colorPickRange = brushSize;
    	
        if (armReadFile) {
            statusText = "READING...";
            StartCoroutine(readLatkStrokes());
            armReadFile = false;
        } else if (armWriteFile) {
            statusText = "WRITING...";
            StartCoroutine(writeLatkStrokes());
            armWriteFile = false;
        } else if (!isReadingFile && !isWritingFile) {
            if (useCollisions) updateCollision();

            for (int i = 0; i < layerList.Count; i++) {
                LatkLayer layer = layerList[i];
                if (layer.frameList.Count > 0 && !layer.frameList[layer.currentFrame].isDuplicate) {
                    layer.previousFrame = layer.currentFrame;
                }
            }

            if (isPlaying) {
                float t = 0f;
                if (sound != null) {
                    t = markTime + sound.time;
                } else {
                    t = Time.realtimeSinceStartup;
                }

                if ((sound != null && Time.realtimeSinceStartup > markTime + sound.clip.length) || (layerList[longestLayer].frameList.Count > 1 && t > lastFrameTime + frameInterval)) {
                    if (drawWhilePlaying) {
                        endStroke();
                        isDrawing = false;
                    }

                    lastFrameTime = t;

                    animVal += normalizedFrameInterval;
                    if (animVal > 1f) animVal = 1f;

                    for (int i = 0; i < layerList.Count; i++) {
                        LatkLayer layer = layerList[i];
                        // ~ ~ ~ ~ ~
                        if (killStrokes) {
                            List<LatkStroke> strokes = layer.frameList[layer.currentFrame].brushStrokeList;
                            if (strokes.Count > 0 && Time.realtimeSinceStartup > strokes[0].birthTime + strokeLife) {
                                inputEraseFirstStroke();
                            }
                        }
                        // ~ ~ ~ ~ ~
                        layer.frameList[layer.currentFrame].showFrame(false);
                        layer.currentFrame++;

                        if (layer.currentFrame > layer.frameList.Count - 1) {
                            layer.currentFrame = 0;

                            if (i == longestLayer) {
                                animVal = 0f;
                                markTime = Time.realtimeSinceStartup;
                                if (sound != null) {
                                    sound.time = 0f;
                                    sound.Stop();
                                    sound.Play();
                                }
                            }
                        }

                        if (fillEmptyMethod == FillEmptyMethod.DISPLAY && layer.frameList[layer.currentFrame].isDuplicate) {
                            layer.frameList[layer.previousFrame].showFrame(true);
                        } else {
                            layer.frameList[layer.previousFrame].showFrame(false);
                            layer.frameList[layer.currentFrame].showFrame(true);
                        }
                    }
                }
            } else {
                if (sound != null && sound.isPlaying && Time.realtimeSinceStartup > markTime + frameInterval) sound.Stop();
            }

            if (animator != null) animator.Play(clipName, clipLayer, animVal);

            // ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~

            if (isDrawing) {
                if (minDistance > 0f) {
                    if ((lastTargetPos - target.position).sqrMagnitude > minDistance * minDistance) buildStroke();
                } else {
                    buildStroke();
                }
            }

            if (clicked && !isDrawing) {
                beginStroke();
                LatkLayer layer = layerList[currentLayer];
                if (!useCollisions && drawWhilePlaying && isPlaying && layer.frameList.Count > 1 && layer.frameList[layer.previousFrame].brushStrokeList.Count > 0) {
                    List<LatkStroke> prevStrokes = layer.frameList[layer.previousFrame].brushStrokeList;
                    LatkStroke lastStroke = prevStrokes[prevStrokes.Count - 1];
                    LatkStroke newStroke = getLastStroke();
                    for (int pts = lastStroke.points.Count / drawTrailLength; pts < lastStroke.points.Count - 1; pts++) {
                        newStroke.points.Add(lastStroke.points[pts]);
                    }
                }
            }

            if (!clicked && isDrawing) {
                endStroke();
            }

            updateStatusText();
        }

        lastTargetPos = target.position;

        if (textMesh != null && statusText != lastShownStatus) {
            textMesh.text = statusText;
            lastShownStatus = statusText;
        }
    }

    // Rebuild the status string only when its inputs change, to avoid per-frame allocations.
    void updateStatusText() {
        LatkLayer layer = layerList[currentLayer];
        int longestCount = layerList[longestLayer].frameList.Count;

        if (layer.currentFrame == statusFrame && layer.frameList.Count == statusFrameCount &&
            currentLayer == statusLayer && layerList.Count == statusLayerCount && longestCount == statusLongestCount) {
            return;
        }

        statusFrame = layer.currentFrame;
        statusFrameCount = layer.frameList.Count;
        statusLayer = currentLayer;
        statusLayerCount = layerList.Count;
        statusLongestCount = longestCount;

        statusText = "frame " + (layer.currentFrame + 1) + " / " + layer.frameList.Count;
        if (layerList.Count > 1) statusText = "" + (currentLayer + 1) + ". " + statusText;
        if (layer.frameList.Count < longestCount) statusText += " (" + longestCount + ")";
    }

    int getLongestLayer() {
        int returns = 0;
        for (int i = 0; i < layerList.Count; i++) {
            if (layerList[i].frameList.Count > layerList[returns].frameList.Count) returns = i;
        }
        return returns;
    }

    void beginStroke() {
        if (useCollisions) {
            lastHit = Vector3.zero;
        }
        if (!drawWhilePlaying) isPlaying = false;
        isDrawing = true;
        instantiateStroke(mainColor);
        getLastStroke().setBrushColor(mainColor);
    }

    void buildStroke() {
        LatkStroke stroke = getLastStroke();
        if (useCollisions) {
            Vector3 p = getCollision();
            if (blockCollisions(p)) return;
            stroke.points.Add(p);
        } else {
            stroke.points.Add(target.position);
        }
        stroke.isDirty = true;
    }

    void endStroke() {
        if (!isPlaying) {
            LatkStroke stroke = getLastStroke();
            if (fillMeshStrokes) stroke.fillMesh();
            if (refineStrokes) stroke.refine();
        }
        isDrawing = false;
    }

    bool blockCollisions(Vector3 p) {
        bool returns = false;
        if (p == Vector3.zero) {
            returns = true;
            clicked = false;
            isDrawing = false;
        }
        return returns;
    }

    public void testRandomStrokes() {
        int numStrokes = 10;
        int numSegments = 4;
        float range = 5f;

        for (int i = 0; i < numStrokes; i++) {
            instantiateStroke(mainColor);
            randomStroke(getLastStroke(), numSegments, range);
        }
    }

    void randomStroke(LatkStroke _b, int _num, float _range) {
        for (int i = 0; i < _num; i++) {
            Vector3 v = new Vector3(Random.Range(-_range, _range), Random.Range(-_range, _range), Random.Range(-_range, _range));
            _b.points.Add(v);
        }
    }

    public void resetAll() {
        for (int i = 0; i < layerList[currentLayer].frameList.Count; i++) {
            layerList[currentLayer].frameList[i].reset();
            Destroy(layerList[currentLayer].frameList[i].gameObject);
        }

        layerList[currentLayer].frameList = new List<LatkFrame>();
        instantiateFrame();
        refreshFrame();
    }

    void changeFrame(int index) {
        isPlaying = false;
        frameMotor(index);
    }

    void frameMotor(int index) {
        for (int i = 0; i < layerList.Count; i++) {
            if (verbose) Debug.Log("Layer " + i + ", frame " + layerList[i].currentFrame);
            if (layerList[i].frameList.Count > 0) {
                layerList[i].frameList[layerList[i].currentFrame].showFrame(false);

                layerList[i].currentFrame += index;
                if (layerList[i].currentFrame < 0) {
                    layerList[i].currentFrame = layerList[i].frameList.Count - 1;
                } else if (layerList[i].currentFrame > layerList[i].frameList.Count - 1) {
                    layerList[i].currentFrame = 0;
                }
                layerList[i].frameList[layerList[i].currentFrame].showFrame(true);
            }

            if (i == longestLayer) animVal = normalizedFrameInterval * layerList[longestLayer].currentFrame; // TODO should this be longest layer?
        }
    }

    void jumpToFrame(int index) {
        int diff = 0;

        for (int i = 0; i < layerList.Count; i++) {

            if (index > layerList[i].currentFrame) {
                diff = index - layerList[i].currentFrame;
            } else if (index < layerList[i].currentFrame) {
                diff = layerList[i].currentFrame - index;
            }

            if (verbose) Debug.Log("currentFrame: " + layerList[i].currentFrame + "   index: " + index + "   diff: " + diff);
            changeFrame(diff);
        }
    }

    void showAllFrames(bool _b) {
        for (int i = 0; i < layerList[currentLayer].frameList.Count; i++) {
            if (i >= layerList[currentLayer].currentFrame - onionSkinRange && i <= layerList[currentLayer].currentFrame + onionSkinRange) {
                layerList[currentLayer].frameList[i].showFrame(_b);
            }

            if (_b) {
                if (i != layerList[currentLayer].currentFrame) {
                    layerList[currentLayer].frameList[i].setFrameBrightness(frameBrightDim);
                } else {
                    layerList[currentLayer].frameList[i].setFrameBrightness(frameBrightNormal);
                }
            } else {
                layerList[currentLayer].frameList[i].setFrameBrightness(frameBrightNormal);
            }
        }

        if (!_b) layerList[currentLayer].frameList[layerList[currentLayer].currentFrame].showFrame(true);
    }

    LatkStroke createStroke(Color c) {
        LatkStroke b = Instantiate(brushPrefab);
        if (brushMat[(int)brushMode]) b.mat = brushMat[(int)brushMode];
        b.brushSize = brushSize;
        b.brushColor = c;
        if (useEndColor) {
            b.brushEndColor = endColor;
        } else {
            b.brushEndColor = c;
        }
        b.transform.SetParent(getLastFrame().transform);
        return b;
    }

    void instantiateStroke(Color c) {
        LatkStroke b = createStroke(c);
        getLastFrame().brushStrokeList.Add(b);
    }

    public void inputInstantiateStroke(Color c, List<Vector3> points) {
        LatkStroke b = createStroke(c);
        b.points = points;
        getLastFrame().brushStrokeList.Add(b);
    }

	public void inputInstantiateStrokeHead(Color c, List<Vector3> points) {
        LatkStroke b = createStroke(c);
        b.points = points;
        getLastFrame().brushStrokeList.Insert(0, b);
	}

    void instantiateFrame() {
        LatkFrame f = Instantiate(framePrefab);
        f.transform.SetParent(layerList[currentLayer].transform);
        layerList[currentLayer].frameList.Add(f);
        longestLayer = getLongestLayer();
    }

    void instantiateLayer() {
        LatkLayer l = Instantiate(layerPrefab);
        l.transform.SetParent(transform);
        layerList.Add(l);
        if (verbose) Debug.Log("layerList has " + layerList.Count + " layers.");
    }

    void getBrushSizeRange() {
        List<float> allBrushSizes = new List<float>();

        for (int i=0; i<layerList.Count; i++) {
            for (int j=0; j<layerList[i].frameList.Count; j++) {
                for (int k=0; k<layerList[i].frameList[j].brushStrokeList.Count; k++) {
                    allBrushSizes.Add(layerList[i].frameList[j].brushStrokeList[k].brushSize);
                }
            }
        }

        allBrushSizes.Sort();
        brushSizeRange = new Vector2(allBrushSizes[0], allBrushSizes[allBrushSizes.Count-1]);
    }

    float getNormalizedBrushSize(float s) {
        return map(s, brushSizeRange.x, brushSizeRange.y, 0.1f, 1f);
    }

    float map(float s, float a1, float a2, float b1, float b2) {
        return b1 + (s - a1) * (b2 - b1) / (a2 - a1);
    }

    public IEnumerator readLatkStrokes() {
        Debug.Log("*** Begin reading...");
        isReadingFile = true;

        string ext = Path.GetExtension(readFileName).ToLower();
        Debug.Log("Found extension " + ext);
        bool useZip = (ext == ".latk" || ext == ".zip");

        for (int h = 0; h < layerList.Count; h++) {
            for (int i = 0; i < layerList[h].frameList.Count; i++) {
                Destroy(layerList[h].frameList[i].gameObject);
            }
            Destroy(layerList[h].gameObject);
        }
        layerList = new List<LatkLayer>();

        url = "";

        #if UNITY_ANDROID
		url = Path.Combine("jar:file://" + Application.dataPath + "!/assets/", readFileName);
        #endif

        #if UNITY_IOS
		url = Path.Combine("file://" + Application.dataPath + "/Raw", readFileName);
        #endif

        #if UNITY_EDITOR
        url = Path.Combine("file://" + Application.dataPath, readFileName);
        #endif

        #if UNITY_STANDALONE_WIN
        url = Path.Combine("file://" + Application.dataPath, readFileName);
        #endif

        #if UNITY_STANDALONE_OSX
		url = Path.Combine("file://" + Application.dataPath, readFileName);		
        #endif

        #if UNITY_WSA
		url = Path.Combine("file://" + Application.dataPath, readFileName);		
        #endif

        UnityWebRequest www = UnityWebRequest.Get(url);
        yield return www.SendWebRequest();

        Debug.Log("+++ File reading finished. Begin parsing...");
        yield return new WaitForSeconds(consoleUpdateInterval);

        if (useZip) {
            jsonNode = getJsonFromZip(www.downloadHandler.data);
        } else {
            jsonNode = JSON.Parse(www.downloadHandler.text);
        }

        JSONNode layersNode = jsonNode["grease_pencil"][0]["layers"];
        int totalFrames = layersNode[0]["frames"].Count;

        for (int f = 0; f < layersNode.Count; f++) {
            instantiateLayer();
            currentLayer = f;
            LatkLayer layer = layerList[currentLayer];
            JSONNode layerNode = layersNode[f];
            layer.info = layerNode["name"];
            JSONNode framesNode = layerNode["frames"];

            for (int h = 0; h < framesNode.Count; h++) {
                if (verbose) Debug.Log("Starting frame " + (layer.currentFrame + 1) + ".");
                instantiateFrame();
                layer.currentFrame = h;
                JSONNode frameNode = framesNode[h];

                try {
                    JSONNode parentLocation = frameNode["parent_location"];
                    float px = parentLocation[0].AsFloat / 10f;
                    float py = parentLocation[2].AsFloat / 10f;
                    float pz = parentLocation[1].AsFloat / 10f;
                    layer.frameList[h].parentPos = new Vector3(px, py, pz);
                } catch (UnityException e) {
                    Debug.Log(e.Message);
                }

                JSONNode strokesNode = frameNode["strokes"];
                for (int i = 0; i < strokesNode.Count; i++) {
                    JSONNode strokeNode = strokesNode[i];
                    JSONNode colorNode = strokeNode["color"];
                    Color c = new Color(colorNode[0].AsFloat, colorNode[1].AsFloat, colorNode[2].AsFloat);

                    instantiateStroke(c);
                    LatkStroke stroke = getLastStroke();
                    JSONNode pointsNode = strokeNode["points"];
                    int pointCount = pointsNode.Count;
                    if (stroke.points.Capacity < pointCount) stroke.points.Capacity = pointCount;
                    for (int j = 0; j < pointCount; j++) {
                        JSONNode co = pointsNode[j]["co"];
                        Vector3 p = applyTransformMatrix(new Vector3(co[0].AsFloat, co[1].AsFloat, co[2].AsFloat));
                        stroke.points.Add(p);
                    }

                    if (verbose) Debug.Log("Adding frame " + (layer.currentFrame + 1) + ": stroke " + (i + 1) + " of " + strokesNode.Count + ".");
                }
                statusText = "READING " + (layer.currentFrame + 1) + " / " + totalFrames;
                if (verbose) Debug.Log("Ending frame " + (layer.currentFrame + 1) + ".");
                yield return new WaitForSeconds(consoleUpdateInterval);
            }


            for (int h = 0; h < layer.frameList.Count; h++) {
                layer.currentFrame = h;
                layer.frameList[h].isDirty = true;
                if (checkEmptyFrame(h)) {
                    if (fillEmptyMethod == FillEmptyMethod.WRITE) {
                        copyFramePointsForward(h);
                    }
                }
            }

            layer.currentFrame = 0;

            for (int h = 0; h < layer.frameList.Count; h++) {
                layer.frameList[h].showFrame(h == layer.currentFrame);
            }
        }

        if (newLayerOnRead) {
            instantiateLayer();
            currentLayer = layerList.Count - 1;
            instantiateFrame();
        }

        Debug.Log("*** Read " + url);
        statusFrame = -1; // force the status text to rebuild
        isReadingFile = false;
        if (playOnStart) isPlaying = true;
    }

    public IEnumerator writeLatkStrokes() {
        Debug.Log("*** Begin writing...");
        isWritingFile = true;

        string ext = Path.GetExtension(writeFileName).ToLower();
        Debug.Log("Found extension " + ext);
        bool useZip = (ext == ".latk" || ext == ".zip");

        if (writePressure) getBrushSizeRange();

        StringBuilder sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append("\t\"creator\": \"unity\",\n");
        sb.Append("\t\"grease_pencil\":[\n");
        sb.Append("\t\t{\n");
        sb.Append("\t\t\t\"layers\":[\n");

        for (int hh = 0; hh < layerList.Count; hh++) {
            currentLayer = hh;
            LatkLayer layer = layerList[currentLayer];

            sb.Append("\t\t\t\t{\n");
            if (layer.info != null && layer.info != "") {
                sb.Append("\t\t\t\t\t\"name\": \"").Append(layer.info).Append("\",\n");
            } else {
                sb.Append("\t\t\t\t\t\"name\": \"UnityLayer ").Append(currentLayer + 1).Append("\",\n");
            }

            sb.Append("\t\t\t\t\t\"frames\":[\n");

            for (int h = 0; h < layer.frameList.Count; h++) {
                if (verbose) Debug.Log("Starting frame " + (layer.currentFrame + 1) + ".");
                layer.currentFrame = h;
                List<LatkStroke> strokes = layer.frameList[h].brushStrokeList;

                sb.Append("\t\t\t\t\t\t{\n");
                sb.Append("\t\t\t\t\t\t\t\"strokes\":[\n");
                for (int i = 0; i < strokes.Count; i++) {
                    LatkStroke stroke = strokes[i];
                    sb.Append("\t\t\t\t\t\t\t\t{\n");
                    Color color = stroke.brushColor;
                    sb.Append("\t\t\t\t\t\t\t\t\t\"color\":[");
                    sb.Append(color.r.ToString(CultureInfo.InvariantCulture)).Append(", ");
                    sb.Append(color.g.ToString(CultureInfo.InvariantCulture)).Append(", ");
                    sb.Append(color.b.ToString(CultureInfo.InvariantCulture)).Append("],\n");

                    if (stroke.points.Count > 0) {
                        string pressureVal = "1";
                        if (writePressure) pressureVal = getNormalizedBrushSize(stroke.brushSize).ToString(CultureInfo.InvariantCulture);

                        sb.Append("\t\t\t\t\t\t\t\t\t\"points\":[\n");
                        for (int j = 0; j < stroke.points.Count; j++) {
                            Vector3 pt = stroke.transform.TransformPoint(stroke.points[j]);

                            sb.Append("\t\t\t\t\t\t\t\t\t\t{\"co\":[");
                            sb.Append(pt.x.ToString(CultureInfo.InvariantCulture)).Append(", ");
                            sb.Append(pt.y.ToString(CultureInfo.InvariantCulture)).Append(", ");
                            sb.Append(pt.z.ToString(CultureInfo.InvariantCulture));
                            sb.Append("], \"pressure\":").Append(pressureVal).Append(", \"strength\":1}");

                            if (j == stroke.points.Count - 1) {
                                sb.Append("\n\t\t\t\t\t\t\t\t\t]\n");
                            } else {
                                sb.Append(",\n");
                            }
                        }
                    } else {
                        sb.Append("\t\t\t\t\t\t\t\t\t\"points\":[]\n");
                    }

                    if (i == strokes.Count - 1) {
                        sb.Append("\t\t\t\t\t\t\t\t}\n");
                    } else {
                        sb.Append("\t\t\t\t\t\t\t\t},\n");
                    }

                    if (verbose) Debug.Log("Adding frame " + (layer.currentFrame + 1) + ": stroke " + (i + 1) + " of " + strokes.Count + ".");
                }

                statusText = "WRITING " + (layer.currentFrame + 1) + " / " + layer.frameList.Count;
                if (verbose) Debug.Log("Ending frame " + (layer.currentFrame + 1) + ".");
                yield return new WaitForSeconds(consoleUpdateInterval);

                sb.Append("\t\t\t\t\t\t\t]\n");
                if (h == layer.frameList.Count - 1) {
                    sb.Append("\t\t\t\t\t\t}\n");
                } else {
                    sb.Append("\t\t\t\t\t\t},\n");
                }
            }

            sb.Append("\t\t\t\t\t]\n");
            if (currentLayer < layerList.Count - 1) {
                sb.Append("\t\t\t\t},\n");
            } else {
                sb.Append("\t\t\t\t}\n");
            }
        }

        yield return new WaitForSeconds(consoleUpdateInterval);
        Debug.Log("+++ Parsing finished. Begin file writing.");
        yield return new WaitForSeconds(consoleUpdateInterval);

        sb.Append("            ]\n"); // end layers
        sb.Append("        }\n");
        sb.Append("    ]\n");
        sb.Append("}");

        url = "";
        string tempName = "";
        if (useTimestamp) {
            string extO = "";
            if (useZip) {
                extO = ".latk";
            } else {
                extO = ".json";
            }
            tempName = writeFileName.Replace(extO, "");
            int timestamp = (int)(System.DateTime.UtcNow.Subtract(new System.DateTime(1970, 1, 1))).TotalSeconds;
            tempName += "_" + timestamp + extO;
        }

        url = Path.Combine(Application.dataPath, tempName);

#if UNITY_ANDROID
        //url = "/sdcard/Movies/" + tempName;
        url = Path.Combine(Application.persistentDataPath, tempName);
#endif

#if UNITY_IOS
		url = Path.Combine(Application.persistentDataPath, tempName);
#endif

        string output = sb.ToString();
        if (useZip) {
            saveJsonAsZip(url, tempName, output);
        } else {
            File.WriteAllText(url, output);
        }

        Debug.Log("*** Wrote " + url);
        statusFrame = -1; // force the status text to rebuild
        isWritingFile = false;

        yield return null;
    }

    void doErase() {
        List<LatkStroke> strokes = getLastFrame().brushStrokeList;
        float sqrEraseRange = eraseRange * eraseRange;
        int strokeToDelete = -1;

        // scan back to front so the newest matching stroke wins, then stop
        for (int i = strokes.Count - 1; i >= 0 && strokeToDelete == -1; i--) {
            Vector3 t = strokes[i].transform.InverseTransformPoint(target.position);

            for (int j = 0; j < strokes[i].points.Count; j++) {
                if ((strokes[i].points[j] - t).sqrMagnitude < sqrEraseRange) {
                    strokeToDelete = i;
                    break;
                }
            }
        }

        if (strokeToDelete > -1) {
            Destroy(strokes[strokeToDelete].gameObject);
            strokes.RemoveAt(strokeToDelete);
        }
    }

    void eraseLastStroke() {
        List<LatkStroke> strokes = getLastFrame().brushStrokeList;
        Destroy(strokes[strokes.Count - 1].gameObject);
        strokes.RemoveAt(strokes.Count - 1);
    }

    void eraseFirstStroke() {
        List<LatkStroke> strokes = getLastFrame().brushStrokeList;
        Destroy(strokes[0].gameObject);
        strokes.RemoveAt(0);
    }

    void doPush() {
        List<LatkStroke> strokes = getLastFrame().brushStrokeList;
        float sqrPushRange = pushRange * pushRange;

        for (int i = 0; i < strokes.Count; i++) {
            LatkStroke stroke = strokes[i];
            Vector3 t = stroke.transform.InverseTransformPoint(target.position);

            for (int j = 0; j < stroke.points.Count; j++) {
                if ((stroke.points[j] - t).sqrMagnitude < sqrPushRange) {
                    stroke.points[j] = Vector3.Lerp(stroke.points[j], t, pushSpeed);
                    stroke.isDirty = true;
                }
            }
        }
    }

    void doColorPick() {
        List<LatkStroke> strokes = getLastFrame().brushStrokeList;
        float sqrColorPickRange = colorPickRange * colorPickRange;

        for (int i = 0; i < strokes.Count; i++) {
            LatkStroke stroke = strokes[i];
            Vector3 t = stroke.transform.InverseTransformPoint(target.position);

            for (int j = 0; j < stroke.points.Count; j++) {
                if ((stroke.points[j] - t).sqrMagnitude < sqrColorPickRange) {
                    mainColor = new Color(stroke.brushColor.r, stroke.brushColor.g, stroke.brushColor.b);
                }
            }
        }
    }

    Vector3 tween3D(Vector3 v1, Vector3 v2, float e) {
        v1 += (v2 - v1) / e;
        return v1;
    }

    bool checkEmptyFrame(int _index) {
        if (_index > 0 && layerList[currentLayer].frameList[_index].brushStrokeList.Count == 0) {
            layerList[currentLayer].frameList[_index].isDuplicate = true;
            if (verbose) Debug.Log("Empty frame " + _index);
        } else {
            layerList[currentLayer].frameList[_index].isDuplicate = false;
        }
        return layerList[currentLayer].frameList[_index].isDuplicate;
    }

    void copyFramePointsForward(int index) {
        List<LatkStroke> prevStrokes = layerList[currentLayer].frameList[index - 1].brushStrokeList;
        List<LatkStroke> newStrokes = layerList[currentLayer].frameList[index].brushStrokeList;
        if (verbose) Debug.Log("Before copy (" + index + "): " + prevStrokes.Count + " " + newStrokes.Count);
        for (int i = 0; i < prevStrokes.Count; i++) {
            LatkStroke prevStroke = prevStrokes[i];
            instantiateStroke(mainColor);
            List<Vector3> newPoints = new List<Vector3>(prevStroke.points.Count);
            for (int j = 0; j < prevStroke.points.Count; j++) {
                newPoints.Add(prevStroke.transform.TransformPoint(prevStroke.points[j]));
            }
            newStrokes[i].setPoints(newPoints);
            newStrokes[i].setBrushSize(prevStroke.brushSize);
            newStrokes[i].setBrushColor(prevStroke.brushColor);
            newStrokes[i].isDirty = true;
        }
        if (verbose) Debug.Log("After copy (" + index + "): " + prevStrokes.Count + " " + newStrokes.Count);
    }

    // ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ 

    public void inputNewFrame() {
        //if (textMeshRen != null) textMeshRen.enabled = true;
        instantiateFrame();
        layerList[currentLayer].currentFrame = layerList[currentLayer].frameList.Count - 1;
        showAllFrames(showOnionSkin);
    }

    public void inputNewFrameAndCopy() {
        inputNewFrame();

        copyFramePointsForward(layerList[currentLayer].currentFrame);
    }

    void refreshFrame() {
        changeFrame(0);
    }

    public void inputPlay() {
        isPlaying = !isPlaying;

        showOnionSkin = false;
        inputHideFrames();

        for (int h = 0; h < layerList.Count; h++) {
            for (int i = 0; i < layerList[h].frameList.Count; i++) {
                layerList[h].frameList[i].showFrame(false);
            }
        }

        if (isPlaying) {
            doAudioPlay();
        } else {
            for (int h = 0; h < layerList.Count; h++) {
                layerList[h].frameList[layerList[h].currentFrame].showFrame(true);
            }
            doAudioStop();
        }

        //if (textMeshRen != null) textMeshRen.enabled = !isPlaying;

        if (animatorRen.Length != 0 && animatorRen[0] != null) {
            for (int i = 0; i < animatorRen.Length; i++) {
                animatorRen[i].enabled = !isPlaying;
            }
        }

        Debug.Log("isPlaying: " + isPlaying);
    }

    public void inputFrameBack() {
        //if (textMeshRen != null) textMeshRen.enabled = true;
        changeFrame(-1);
        doAudioPlay();
        if (showOnionSkin) inputShowFrames();
    }

    public void inputFrameForward() {
        //if (textMeshRen != null) textMeshRen.enabled = true;
        changeFrame(1);
        doAudioPlay();
        if (showOnionSkin) inputShowFrames();
    }

    public void inputFirstFrame() {
        jumpToFrame(0);
        changeFrame(0);
    }

    public void inputLastFrame() {
        int lastFrame = layerList[currentLayer].frameList.Count - 1;
        jumpToFrame(lastFrame);
        changeFrame(0);
    }

    public void inputShowFrames() {
        //if (textMeshRen != null) textMeshRen.enabled = true;
        if (floorRen != null) floorRen.enabled = true;
        showAllFrames(true);
    }

    public void inputHideFrames() {
        //if (textMeshRen != null) textMeshRen.enabled = true;
        if (floorRen != null) floorRen.enabled = false;
        showAllFrames(false);
    }

    public void inputErase() {
        doErase();
    }

    public void inputEraseLastStroke() {
        eraseLastStroke();
    }

    public void inputEraseFirstStroke() {
        eraseFirstStroke();
    }

    public void inputDeleteFrame() {
        isPlaying = false;
        if (layerList[currentLayer].frameList.Count > 1) { // more than one frame exists on this layer, so OK to delete this frame
            layerList[currentLayer].deleteFrame();
        } else {
            if (layerList.Count > 1) { // more than one layer exists, so OK to delete this layer
                try {
                    Destroy(layerList[currentLayer].gameObject);
                } catch (UnityException e) {
                    Debug.Log(e.Message);
                }
                layerList.RemoveAt(currentLayer);
                currentLayer--;
                if (currentLayer < 0) currentLayer = 0;
            } else { // we're down to one layer and one frame, so just clear the frame's strokes without deleting it
                layerList[currentLayer].frameList[layerList[currentLayer].currentFrame].reset();
            }
        }
        jumpToFrame(layerList[currentLayer].currentFrame);
    }

    public void inputPush() {
        doPush();
    }

    public void inputColorPick() {
        doColorPick();
    }

    public void inputRefreshFrame() {
        refreshFrame();
    }

    public void inputOnionSkin() {
        showOnionSkin = !showOnionSkin;
        if (showOnionSkin) {
            inputShowFrames();
        } else {
            inputHideFrames();
        }
    }

    public void inputNextLayer() {
        showOnionSkin = false;
        inputHideFrames();
        currentLayer++;
        if (currentLayer > layerList.Count - 1) currentLayer = 0;
    }

    public void inputPreviousLayer() {
        showOnionSkin = false;
        inputHideFrames();
        currentLayer--;
        if (currentLayer < 0) currentLayer = layerList.Count - 1;
    }

    public void inputNewLayer() {
        showOnionSkin = false;
        inputHideFrames();
        instantiateLayer();
        currentLayer = layerList.Count - 1;
        if (createFrameWithLayer && layerList[currentLayer].frameList.Count < 1) instantiateFrame();
    }

    public void brushSizeInc() {
        brushSize += brushSizeDelta;
    }

    public void brushSizeDec() {
        brushSize -= brushSizeDelta;
        if (brushSize < brushSizeDelta) {
            brushSize = brushSizeDelta;
        }
    }

    void doAudioPlay() {
        if (sound != null) {
            markTime = Time.realtimeSinceStartup;
            if (layerList[currentLayer].currentFrame * frameInterval <= sound.clip.length) {
                sound.time = layerList[currentLayer].currentFrame * frameInterval;
                sound.Stop();
                sound.Play();
            }
        }
    }

    void doAudioStop() {
        if (sound != null) {
            sound.Stop();
        }
    }

    public void updateCollision() {
        RaycastHit hit;
        Ray ray;

        ray = new Ray(target.position, target.forward);

        if (Physics.Raycast(ray, out hit)) {
            thisHit = hit.point;
        } else {
            thisHit = Vector3.zero;
        }
    }

    public Vector3 getCollision() {
        if (thisHit != Vector3.zero) {
            if (lastHit == Vector3.zero || Vector3.Distance(thisHit, lastHit) < 10f) {// brushSize) {
                lastHit = Vector3.Lerp(thisHit, getMainCamera().transform.position, 0.02f);
                return lastHit;
            } else {
                return Vector3.zero;
            }
        } else {
            return Vector3.zero;
        }
    }

    /*
    public Vector3 getCollision() {
        RaycastHit hit;
        Ray ray;

        ray = new Ray(target.position, target.forward);

        if (Physics.Raycast(ray, out hit)) {
            if (lastHit == Vector3.zero || Vector3.Distance(hit.point, lastHit) < (10f * scaleRef.localScale.z)) {// brushSize) {
                //Vector3 cam = Camera.main.ScreenToWorldPoint(hit.point); //applyCameraTransformMatrix(hit.point);
                lastHit = Vector3.Lerp(hit.point, Camera.main.transform.position, 0.02f);
                return lastHit;
            } else {
                return Vector3.zero;
            }
        } else {
            return Vector3.zero;
        }
    }
    */

    public LatkFrame getLastFrame() {
        LatkLayer layer = layerList[currentLayer];
        return layer.frameList[layer.currentFrame];
    }

    public LatkStroke getLastStroke() {
        LatkFrame frame = getLastFrame();
        LatkStroke stroke = frame.brushStrokeList[frame.brushStrokeList.Count - 1];
        return stroke;
    }

    public Vector3 getLastPoint() {
        LatkStroke stroke = getLastStroke();
        return stroke.points[stroke.points.Count - 1];
    }

    JSONNode getJsonFromZip(byte[] bytes) {
        // https://gist.github.com/r2d2rigo/2bd3a1cafcee8995374f

        MemoryStream fileStream = new MemoryStream(bytes, 0, bytes.Length);
        ZipFile zipFile = new ZipFile(fileStream);

        foreach (ZipEntry entry in zipFile) {
            if (Path.GetExtension(entry.Name).ToLower() == ".json") {
                Stream zippedStream = zipFile.GetInputStream(entry);
                StreamReader read = new StreamReader(zippedStream, true);
                string json = read.ReadToEnd();
                if (verbose) Debug.Log(json);
                return JSON.Parse(json);
            }
        }

        return null;
    }

    void saveJsonAsZip(string url, string fileName, string s) {
        // https://stackoverflow.com/questions/1879395/how-do-i-generate-a-stream-from-a-string
        // https://github.com/icsharpcode/SharpZipLib/wiki/Zip-Samples
        // https://stackoverflow.com/questions/8624071/save-and-load-memorystream-to-from-a-file

        MemoryStream memStreamIn = new MemoryStream();
        StreamWriter writer = new StreamWriter(memStreamIn);
        writer.Write(s);
        writer.Flush();
        memStreamIn.Position = 0;

        MemoryStream outputMemStream = new MemoryStream();
        ZipOutputStream zipStream = new ZipOutputStream(outputMemStream);

        zipStream.SetLevel(4); //0-9, 9 being the highest level of compression

        string fileNameMinusExtension = "";
        string[] nameTemp = fileName.Split('.');
        for (int i = 0; i < nameTemp.Length - 1; i++) {
            fileNameMinusExtension += nameTemp[i];
        }

        ZipEntry newEntry = new ZipEntry(fileNameMinusExtension + ".json");
        newEntry.DateTime = System.DateTime.Now;

        zipStream.PutNextEntry(newEntry);

        StreamUtils.Copy(memStreamIn, zipStream, new byte[4096]);
        zipStream.CloseEntry();

        zipStream.IsStreamOwner = false;    // False stops the Close also Closing the underlying stream.
        zipStream.Close();          // Must finish the ZipOutputStream before using outputMemStream.

        outputMemStream.Position = 0;

        using (FileStream file = new FileStream(url, FileMode.Create, System.IO.FileAccess.Write)) {
            byte[] bytes = new byte[outputMemStream.Length];
            outputMemStream.Read(bytes, 0, (int)outputMemStream.Length);
            file.Write(bytes, 0, bytes.Length);
            outputMemStream.Close();
        }

        /*
        // Alternative outputs:
        // ToArray is the cleaner and easiest to use correctly with the penalty of duplicating allocated memory.
        byte[] byteArrayOut = outputMemStream.ToArray();

        // GetBuffer returns a raw buffer raw and so you need to account for the true length yourself.
        byte[] byteArrayOut = outputMemStream.GetBuffer();
        long len = outputMemStream.Length;
        */
    }

}
