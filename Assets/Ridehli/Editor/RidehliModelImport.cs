using UnityEditor;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Import rules for the household prop kit (AssetStaging/Props -> Art/Props). The kit already
    /// ships UV0 for textures and a packed UV1 for lightmaps, so no secondary UVs are generated;
    /// meshes are not readable, use medium compression and keep their 1 unit = 1 m scale.
    /// Materials arrive with the exact slot names (M_Teak, M_Steel, ...) and are remapped to the
    /// shared Art/Materials library by RidehliProps.
    /// </summary>
    public sealed class RidehliModelImport : AssetPostprocessor
    {
        const string PropRoot = "Assets/Ridehli/Art/Props/";

        void OnPreprocessModel()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(PropRoot)) return;

            var importer = (ModelImporter)assetImporter;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.generateSecondaryUV = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.weldVertices = true;
            importer.useFileScale = true;
            importer.globalScale = 1f;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.preserveHierarchy = true;
            importer.sortHierarchyByName = false;
            importer.addCollider = false;
            importer.importConstraints = false;
        }
    }
}
