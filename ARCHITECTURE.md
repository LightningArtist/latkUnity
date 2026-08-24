# latkUnity Architecture

`latkUnity` is a Unity toolkit for creating, importing, exporting, and rendering volumetric animation, specifically supporting the Latk format, as well as Quill and Tilt Brush formats.

The architecture is built around a hierarchical data structure for animation (Layers -> Frames -> Strokes) driven by a central manager, and abstracted rendering and input systems.

## 1. Core Data Structure
The core animation data is structured hierarchically.

*   **`LightningArtist.cs`**: The central orchestration script (MonoBehaviour). It manages the global update loop, reading/writing of files (JSON and ZIP formats), layer management, and timeline playback/animation logic.
*   **`LatkLayer.cs`**: Represents a single animation layer. It holds a list of `LatkFrame` objects and manages the current frame index for playback.
*   **`LatkFrame.cs`**: Represents a single frame of animation within a layer. It holds a list of `LatkStroke` objects. It is responsible for toggling the visibility of its strokes during playback or onion skinning.
*   **`LatkStroke.cs`**: The lowest level data container, representing a single continuous drawn line. It contains a list of 3D points, color, and size information. It also handles stroke modification algorithms such as smoothing, splitting, point reduction, and generating filled meshes.

## 2. Rendering System
Stroke rendering is decoupled from the data representation, allowing for custom visual styles without modifying the core data structure.

*   **`LatkStrokeRenderer.cs`**: An abstract base class that defines the interface for rendering a stroke. `LatkStroke` communicates exclusively with this class to update geometry, width, and color.
*   **`LatkLineRenderer.cs`**: The default implementation of `LatkStrokeRenderer` that utilizes Unity's built-in `LineRenderer` component. Developers can subclass `LatkStrokeRenderer` to implement custom rendering logic (e.g., ribbon meshes, particles, custom shaders).

## 3. Input System
The `Input` module contains scripts that map hardware inputs to the drawing and playback functions in `LightningArtist`.

*   **`LatkInputKeys.cs`**: Keyboard controls for timeline management (new frame, play, onion skinning, layer cycling).
*   **`LatkInputMouse.cs` / `LatkInputTouch.cs` / `LatkInputGamepad.cs` / `LatkInputButtons.cs`**: Handle pointing and drawing actions from various devices.

## 4. Importers
The `Importers` module is responsible for parsing external volumetric drawing formats into the native Latk structures.

*   **`QuillLoader.cs`**: Parses Oculus Quill files (`.qbin` binary blobs and `Quill.json`), converting them into custom `QuillStroke` objects.
*   **`TiltLoader.cs`**: Parses Tilt Brush files (`.tilt` zip files and sketch data), converting them into custom `TiltStroke` objects.

## 5. Drawing and Generators
The `Drawing` module (`LatkCube.cs`, `LatkGrid.cs`, `LatkText.cs`, etc.) provides utility scripts that programmatically generate `LatkStroke` data to draw primitives or specialized shapes without requiring manual user input.

## 6. Playback
The `Playback` module provides scripts (`LatkPlayAnim.cs`, `LatkPlayAudio.cs`, `LatkPlayVideo.cs`) to synchronize the Latk animation playback loop with Unity's Animator system, AudioSources, or VideoPlayers.
