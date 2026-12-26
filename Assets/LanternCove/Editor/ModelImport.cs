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
            bool bones = assetPath.Contains("/Models/Whale/") || assetPath.Contains("/Models/Shark/");       // the whale has a skeleton, moved by Whale.cs: it must come in with its joints
            m.animationType = bones ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (bones) { m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.optimizeGameObjects = false; m.optimizeBones = false; }
            m.importAnimation = false; m.importBlendShapes = false; m.importCameras = false; m.importLights = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.meshCompression = bones ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Low;
            m.isReadable = true;   // the scene builder and the rock colliders read them
            if (assetPath.Contains("/Models/City/")) { m.meshCompression = ModelImporterMeshCompression.Off; m.optimizeMeshPolygons = m.optimizeMeshVertices = false; }
        }
    }
}
