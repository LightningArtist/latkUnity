# latkUnity
Read and write Latk files in Unity. (Last tested with Unity 2018 LTS, 2019 LTS.)

To use in a Unity project, add the repo folder to your Assets folder, or download a package from Releases.

To include as a package (Unity 2018.4 and later), edit your project's ./Packages/manifest.json file:
```
"org.lightningartist.latk": "https://github.com/LightningArtist/latkUnity.git"  
```

To include in a Unity git project as a submodule, go to your project root in the terminal and type:
```
git submodule add https://github.com/LightningArtist/latkUnity ./Assets/latkUnity

```

## Custom stroke rendering

Strokes are rendered through the abstract `LatkStrokeRenderer` component rather than using the Unity LineRenderer directly. The default implementation, `LatkLineRenderer`, wraps a LineRenderer and is added automatically at runtime when a brush prefab has no `LatkStrokeRenderer`, so the included prefabs work unchanged.

To render strokes with something else (mesh ribbons, particles, custom shaders, etc.), subclass `LatkStrokeRenderer`, implement its abstract methods (`updateGeometry`, `setWidth`, `setColor`, `setStrokeMaterial`, `setVisible`), and add your component to the brush prefab in place of the LineRenderer. `LatkStroke`, `TiltStroke`, and `QuillStroke` will use it automatically.
