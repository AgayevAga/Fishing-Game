using UnityEditor;

namespace LanternCove.EditorTools
{
    /// Every Blender model in Models/ comes in the same way: colours painted on the mesh, no
    /// materials or animation of its own, normals as authored. Sources are in ArtSource/.
    public class ModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/LanternCove/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false; m.importBlendShapes = false; m.importCameras = false; m.importLights = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.meshCompression = ModelImporterMeshCompression.Low;
            m.isReadable = true;   // the scene builder and the rock colliders read them
        }
    }
}
