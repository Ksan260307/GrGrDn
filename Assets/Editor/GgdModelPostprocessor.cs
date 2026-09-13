#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// とりこみ の したごしらえ。
/// ルートに のこる スケール 100 と じくの かいてん は ここでは いじらない ——
/// ModelImporter で ならそうと すると 180ど よけいに まわる。
/// かわりに ActorBuilder が じぶんの ルートで つつみ、その そとがわ だけを うごかす。
/// </summary>
public class GgdModelPostprocessor : AssetPostprocessor
{
    public override uint GetVersion() => 4;

    void OnPreprocessModel()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/Models")) return;

        var mi = (ModelImporter)assetImporter;

        mi.importAnimation = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        mi.importVisibility = false;
        mi.animationType = ModelImporterAnimationType.None;

        // フラットシェードの かどを のこす。
        mi.importNormals = ModelImporterNormals.Import;
        mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.optimizeMeshPolygons = false;
        mi.optimizeMeshVertices = false;
    }
}
#endif
