using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class ProceduralBuildingGenerator : MonoBehaviour
{
    // Groupes de couleurs officiels de Campus Tycoon (Niveaux 1, 2 et 3)
    public enum CampusGroup
    {
        Marron,     // Cafétéria, Salle de TP
        BleuCiel,   // Bibliothèque, Salle de projet
        Rose,       // FabLab, Salle de robotique
        Orange,     // Amphi A, Amphi B
        Rouge,      // Bureau du BDE, Direction
        Or          // Niveau 3 : Incubateur de start-ups, Laboratoire de recherche
    }

    [Header("État Campus Tycoon (Règles du jeu)")]
    [Tooltip("0 = Terrain nu (affiche la bordure/borne du propriétaire si acheté), 1 = Niv.1 (5R), 2 = Niv.2 (12R), 3 = Niv.3 (22R)")]
    [Range(0, 3)] public int buildingLevel = 0;

    [Tooltip("-1 = Aucun propriétaire, 0 = Joueur Humain, 1 = Rival IA 1, 2 = Rival IA 2")]
    [Range(-1, 2)] public int ownerId = -1;

    [Tooltip("Groupe de couleur du terrain sur le campus")]
    public CampusGroup campusGroup = CampusGroup.Orange;

    [Header("Dimensions Géométriques")]
    [Min(0.6f)] public float baseWidth = 1.8f;
    [Min(0.6f)] public float baseDepth = 1.6f;
    [Min(0.05f)] public float foundationHeight = 0.14f;
    [Min(0.3f)] public float floorHeight = 0.55f;
    [Min(0.2f)] public float roofHeight = 0.45f;

    [Header("Palette de Couleurs (Synchronisée avec le Plateau / Personnages)")]
    public Color wallColor = new Color(0.97f, 0.96f, 0.93f); // Pierre claire universitaire bien contrastée
    public Color unownedRoofColor = new Color(0.32f, 0.35f, 0.40f); // Ardoise neutre
    public Color[] playerOwnerColors = new Color[]
    {
        new Color(0.18f, 0.52f, 0.95f), // ID 0 : Joueur 0
        new Color(0.90f, 0.22f, 0.25f), // ID 1 : Joueur 1
        new Color(0.20f, 0.78f, 0.42f)  // ID 2 : Joueur 2
    };

    [Header("Options Techniques")]
    public bool updateCollider = true;

    private Mesh generatedMesh;
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();

    // 3 sous-maillages pour colorer indépendamment Socle, Murs et Toit
    private readonly List<int> trisSocleGroup = new List<int>(); // Submesh 0
    private readonly List<int> trisWalls = new List<int>();      // Submesh 1
    private readonly List<int> trisRoofOwner = new List<int>();  // Submesh 2

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;
    private MaterialPropertyBlock propBlock;
    private Color customGroupColorOverride = Color.clear;
    private Coroutine popCoroutine;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    void Awake()
    {
        RebuildMesh();
    }

    void OnValidate()
    {
        customGroupColorOverride = Color.clear;
        RebuildMesh();
    }

    /// <summary>
    /// Synchronise la palette de couleurs des propriétaires avec les personnages actifs de la partie.
    /// </summary>
    public void ApplyPlayerPalette(Color[] palette)
    {
        if (palette == null || palette.Length == 0) return;
        playerOwnerColors = new Color[palette.Length];
        for (int i = 0; i < palette.Length; i++)
        {
            playerOwnerColors[i] = palette[i];
        }
        ApplyVisualColors();
    }

    /// <summary>
    /// Appelé par le moteur logique ou les événements Observer (OnPropertyUpgraded).
    /// </summary>
    public void SetBuildingLevel(int level)
    {
        buildingLevel = Mathf.Clamp(level, 0, 3);
        RebuildMesh();
    }

    /// <summary>
    /// Appelé lors de l'achat (OnPropertyBought) ou de l'initialisation de la case.
    /// Colorie le toit/bordure selon le propriétaire (-1 à 2) et le socle selon la couleur du groupe.
    /// </summary>
    public void SetOwnerVisual(int newOwnerId, Color groupColor)
    {
        ownerId = Mathf.Clamp(newOwnerId, -1, 2);
        customGroupColorOverride = groupColor;
        RebuildMesh();
    }

    /// <summary>
    /// Surcharge pratique utilisant directement l'énumération des groupes de Campus Tycoon.
    /// </summary>
    public void SetCampusBuildingState(int level, int newOwnerId, CampusGroup group, bool playPopAnimation = false)
    {
        buildingLevel = Mathf.Clamp(level, 0, 3);
        ownerId = Mathf.Clamp(newOwnerId, -1, 2);
        campusGroup = group;
        customGroupColorOverride = Color.clear;
        RebuildMesh();

        if (playPopAnimation && Application.isPlaying && gameObject.activeInHierarchy)
        {
            PlayBuildPopAnimation();
        }
    }

    /// <summary>
    /// Animation élastique courte de construction / achat sur l'axe vertical.
    /// </summary>
    public void PlayBuildPopAnimation()
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy) return;
        if (popCoroutine != null) StopCoroutine(popCoroutine);
        popCoroutine = StartCoroutine(PopScaleCoroutine());
    }

    private IEnumerator PopScaleCoroutine()
    {
        float duration = 0.32f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Overshoot doux (easeOutBack)
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float scaleY = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            scaleY = Mathf.Clamp(scaleY, 0.25f, 1.25f);
            float scaleXZ = Mathf.Lerp(0.88f, 1f, t);
            transform.localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
            yield return null;
        }
        transform.localScale = Vector3.one;
        popCoroutine = null;
    }

    /// <summary>
    /// Renvoie la hauteur locale approximative du sommet visuel du bâtiment selon son niveau (0 à 3)
    /// pour ancrer proprement le badge propriétaire 3D juste au-dessus.
    /// </summary>
    public float GetVisualTopHeight()
    {
        if (buildingLevel <= 0) return ownerId >= 0 ? foundationHeight + 0.66f : foundationHeight + 0.10f;
        if (buildingLevel == 1) return foundationHeight + (floorHeight * 1.08f) + (roofHeight * 1.22f);
        if (buildingLevel == 2) return foundationHeight + (floorHeight * 1.92f) + (roofHeight * 1.18f);
        return foundationHeight + (floorHeight * 2.55f) + (roofHeight * 2.15f) + 0.24f;
    }

    /// <summary>
    /// Reconstruit le maillage procédural complet selon le niveau (0 à 3).
    /// </summary>
    public void RebuildMesh()
    {
        if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
        if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
        if (meshCollider == null) meshCollider = GetComponent<MeshCollider>();

        if (generatedMesh == null)
        {
            generatedMesh = new Mesh { name = "CampusBuilding_Mesh" };
        }
        else
        {
            generatedMesh.Clear();
        }

        vertices.Clear();
        uvs.Clear();
        trisSocleGroup.Clear();
        trisWalls.Clear();
        trisRoofOwner.Clear();

        // 1. Dalle de fondation aux couleurs du Groupe (Toujours visible, même au Niveau 0)
        AddBox(Vector3.zero, baseWidth, baseDepth, 0f, foundationHeight, trisSocleGroup);

        if (buildingLevel == 0)
        {
            // Niveau 0 : Dalle intérieure de terrain constructible (sobre et vide tant que libre)
            float slabTop = foundationHeight + 0.03f;
            AddBox(Vector3.zero, baseWidth * 0.82f, baseDepth * 0.82f, foundationHeight, slabTop, trisWalls);

            // Si le terrain est acheté sans amélioration (ownerId >= 0),
            // bordure épaisse surélevée + mât avec fanion bien visible aux couleurs du propriétaire
            if (ownerId >= 0)
            {
                float borderW = baseWidth * 0.94f;
                float borderD = baseDepth * 0.92f;
                float borderThickness = Mathf.Min(baseWidth, baseDepth) * 0.14f;
                float borderYMax = slabTop + 0.10f;

                float halfZ = (borderD - borderThickness) * 0.5f;
                float halfX = (borderW - borderThickness) * 0.5f;
                AddBox(new Vector3(0f, 0f, -halfZ), borderW, borderThickness, foundationHeight, borderYMax, trisRoofOwner);
                AddBox(new Vector3(0f, 0f, halfZ), borderW, borderThickness, foundationHeight, borderYMax, trisRoofOwner);
                AddBox(new Vector3(-halfX, 0f, 0f), borderThickness, borderD - 2f * borderThickness, foundationHeight, borderYMax, trisRoofOwner);
                AddBox(new Vector3(halfX, 0f, 0f), borderThickness, borderD - 2f * borderThickness, foundationHeight, borderYMax, trisRoofOwner);

                // Socle + mât + grand fanion propriétaire au centre de la parcelle
                Vector3 polePos = new Vector3(-borderW * 0.16f, 0f, 0f);
                AddBox(polePos, 0.24f, 0.24f, slabTop, slabTop + 0.10f, trisRoofOwner);
                AddBox(polePos, 0.07f, 0.07f, slabTop + 0.10f, slabTop + 0.62f, trisWalls);
                AddBox(polePos + new Vector3(0.24f, 0f, 0f), 0.44f, 0.08f, slabTop + 0.34f, slabTop + 0.60f, trisRoofOwner);
            }
        }
        else if (buildingLevel == 1)
        {
            // NIVEAU 1 (5R) : Pavillon de campus très identifiable (socle propriétaire + corniche ceinturante + grand toit pentu + porche)
            float w = baseWidth * 0.76f;
            float d = baseDepth * 0.76f;
            float hWall = floorHeight * 1.08f;
            float yTop = foundationHeight + hWall;

            // Liseré de base couleur propriétaire autour du bâtiment
            AddBox(Vector3.zero, w * 1.12f, d * 1.12f, foundationHeight, foundationHeight + 0.09f, trisRoofOwner);
            // Corps principal murs clairs
            AddBox(Vector3.zero, w, d, foundationHeight + 0.09f, yTop - 0.09f, trisWalls);
            // Corniche supérieure couleur propriétaire faisant le tour des 4 façades
            AddBox(Vector3.zero, w * 1.08f, d * 1.08f, yTop - 0.09f, yTop, trisRoofOwner);

            // Porche avant avec toiture propriétaire
            float porchW = w * 0.42f;
            float porchD = d * 0.24f;
            Vector3 porchCenter = new Vector3(0f, 0f, -(d * 0.5f + porchD * 0.44f));
            AddBox(porchCenter, porchW, porchD, foundationHeight, foundationHeight + hWall * 0.62f, trisWalls);
            AddPitchedRoof(porchCenter, porchW * 1.22f, porchD * 1.22f, foundationHeight + hWall * 0.62f, foundationHeight + hWall * 0.90f, trisRoofOwner);

            // Grand toit à 2 pans débordant et pentu aux couleurs du propriétaire
            AddPitchedRoof(Vector3.zero, w * 1.20f, d * 1.24f, yTop, yTop + roofHeight * 1.22f, trisRoofOwner);
        }
        else if (buildingLevel == 2)
        {
            // NIVEAU 2 (12R) : Bâtiment universitaire moyen (2 étages + aile latérale + cheminée + bandeaux propriétaire)
            float mainW = baseWidth * 0.64f;
            float mainD = baseDepth * 0.78f;
            float yTopMain = foundationHeight + (floorHeight * 1.92f);

            Vector3 mainCenter = new Vector3(-baseWidth * 0.12f, 0f, 0f);
            // Socle + murs + ceinture intermédiaire + corniche haute en couleur propriétaire
            AddBox(mainCenter, mainW * 1.10f, mainD * 1.10f, foundationHeight, foundationHeight + 0.09f, trisRoofOwner);
            AddBox(mainCenter, mainW, mainD, foundationHeight + 0.09f, yTopMain - 0.08f, trisWalls);
            AddBox(mainCenter, mainW * 1.08f, mainD * 1.08f, foundationHeight + floorHeight * 0.92f, foundationHeight + floorHeight * 1.06f, trisRoofOwner);
            AddBox(mainCenter, mainW * 1.08f, mainD * 1.08f, yTopMain - 0.08f, yTopMain, trisRoofOwner);
            AddPitchedRoof(mainCenter, mainW * 1.18f, mainD * 1.20f, yTopMain, yTopMain + roofHeight * 1.18f, trisRoofOwner);

            float wingW = baseWidth * 0.40f;
            float wingD = baseDepth * 0.60f;
            float yTopWing = foundationHeight + (floorHeight * 1.28f);
            Vector3 wingCenter = new Vector3(baseWidth * 0.24f, 0f, -baseDepth * 0.04f);

            AddBox(wingCenter, wingW * 1.10f, wingD * 1.10f, foundationHeight, foundationHeight + 0.09f, trisRoofOwner);
            AddBox(wingCenter, wingW, wingD, foundationHeight + 0.09f, yTopWing - 0.07f, trisWalls);
            AddBox(wingCenter, wingW * 1.08f, wingD * 1.08f, yTopWing - 0.07f, yTopWing, trisRoofOwner);
            AddPitchedRoof(wingCenter, wingW * 1.18f, wingD * 1.20f, yTopWing, yTopWing + (roofHeight * 0.90f), trisRoofOwner);

            Vector3 chimneyPos = mainCenter + new Vector3(-mainW * 0.28f, 0f, mainD * 0.22f);
            AddBox(chimneyPos, 0.18f, 0.18f, yTopMain + roofHeight * 0.2f, yTopMain + roofHeight * 1.18f, trisWalls);
        }
        else if (buildingLevel >= 3)
        {
            // NIVEAU 3 (22R) : Grand Complexe / Amphi Prestigieux (Double corps + toit mansardé + haute flèche propriétaire)
            float mainW = baseWidth * 0.90f;
            float mainD = baseDepth * 0.80f;
            float h1 = foundationHeight + (floorHeight * 1.38f);
            float h2 = h1 + (floorHeight * 1.17f);

            AddBox(Vector3.zero, mainW * 1.08f, mainD * 1.08f, foundationHeight, foundationHeight + 0.10f, trisRoofOwner);
            AddBox(Vector3.zero, mainW, mainD, foundationHeight + 0.10f, h1, trisWalls);
            // Corniche de séparation entre les 2 étages en couleur propriétaire
            AddBox(Vector3.zero, mainW * 1.08f, mainD * 1.08f, h1, h1 + 0.11f, trisRoofOwner);

            float upperW = mainW * 0.80f;
            float upperD = mainD * 0.80f;
            AddBox(Vector3.zero, upperW, upperD, h1 + 0.11f, h2 - 0.08f, trisWalls);
            AddBox(Vector3.zero, upperW * 1.08f, upperD * 1.08f, h2 - 0.08f, h2, trisRoofOwner);

            Vector3 frontCenter = new Vector3(0f, 0f, -(mainD * 0.5f + 0.10f));
            AddBox(frontCenter, mainW * 0.44f, 0.24f, foundationHeight, h2 + 0.05f, trisWalls);
            AddPitchedRoof(frontCenter, mainW * 0.52f, 0.30f, h2 + 0.05f, h2 + roofHeight * 0.85f, trisRoofOwner);

            AddMansardRoof(Vector3.zero, upperW * 1.16f, upperD * 1.16f, upperW * 0.56f, upperD * 0.56f, h2, h2 + roofHeight * 1.18f, trisRoofOwner);

            float spireBaseY = h2 + roofHeight * 1.18f;
            AddBox(Vector3.zero, upperW * 0.24f, upperD * 0.24f, spireBaseY, spireBaseY + 0.24f, trisWalls);
            AddPyramidSpire(Vector3.zero, upperW * 0.30f, upperD * 0.30f, spireBaseY + 0.24f, spireBaseY + 0.24f + roofHeight * 0.97f, trisRoofOwner);
        }

        generatedMesh.SetVertices(vertices);
        generatedMesh.SetUVs(0, uvs);
        generatedMesh.subMeshCount = 3;
        generatedMesh.SetTriangles(trisSocleGroup, 0);
        generatedMesh.SetTriangles(trisWalls, 1);
        generatedMesh.SetTriangles(trisRoofOwner, 2);

        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        meshFilter.sharedMesh = generatedMesh;

        EnsureThreeMaterialSlots();
        ApplyVisualColors();

        if (updateCollider && meshCollider != null && generatedMesh.vertexCount > 0)
        {
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = generatedMesh;
        }
    }

    private void EnsureThreeMaterialSlots()
    {
        if (meshRenderer == null || meshRenderer.sharedMaterial == null) return;

        Material baseMat = meshRenderer.sharedMaterial;
        Material[] currentMats = meshRenderer.sharedMaterials;

        if (currentMats.Length != 3 || currentMats[0] == null || currentMats[1] == null || currentMats[2] == null)
        {
            meshRenderer.sharedMaterials = new Material[] { baseMat, baseMat, baseMat };
        }
    }

    public void ApplyVisualColors()
    {
        if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer == null) return;

        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        Color groupCol = customGroupColorOverride != Color.clear
            ? customGroupColorOverride
            : GetColorForCampusGroup(campusGroup);

        Color roofCol = unownedRoofColor;
        if (ownerId >= 0 && ownerId < playerOwnerColors.Length)
        {
            roofCol = playerOwnerColors[ownerId];
        }

        SetSubmeshColor(0, groupCol);
        SetSubmeshColor(1, wallColor);
        SetSubmeshColor(2, roofCol);
    }

    private void SetSubmeshColor(int submeshIndex, Color color)
    {
        if (submeshIndex >= meshRenderer.sharedMaterials.Length) return;

        meshRenderer.GetPropertyBlock(propBlock, submeshIndex);
        propBlock.SetColor(BaseColorId, color);
        propBlock.SetColor(ColorId, color);
        meshRenderer.SetPropertyBlock(propBlock, submeshIndex);
    }

    public static Color GetColorForCampusGroup(CampusGroup group)
    {
        switch (group)
        {
            case CampusGroup.Marron:   return new Color(0.55f, 0.32f, 0.18f);
            case CampusGroup.BleuCiel: return new Color(0.38f, 0.75f, 0.95f);
            case CampusGroup.Rose:     return new Color(0.92f, 0.38f, 0.68f);
            case CampusGroup.Orange:   return new Color(0.95f, 0.55f, 0.15f);
            case CampusGroup.Rouge:    return new Color(0.85f, 0.18f, 0.18f);
            case CampusGroup.Or:       return new Color(0.95f, 0.78f, 0.15f);
            default:                   return Color.gray;
        }
    }

    // ==================== PRIMITIVES GÉOMÉTRIQUES PROCÉDURALES ====================

    private void AddBox(Vector3 center, float w, float d, float yMin, float yMax, List<int> targetTris)
    {
        float hw = w * 0.5f;
        float hd = d * 0.5f;
        float cx = center.x;
        float cz = center.z;

        AddQuad(new Vector3(cx - hw, yMin, cz - hd), new Vector3(cx - hw, yMax, cz - hd), new Vector3(cx + hw, yMax, cz - hd), new Vector3(cx + hw, yMin, cz - hd), targetTris);
        AddQuad(new Vector3(cx + hw, yMin, cz + hd), new Vector3(cx + hw, yMax, cz + hd), new Vector3(cx - hw, yMax, cz + hd), new Vector3(cx - hw, yMin, cz + hd), targetTris);
        AddQuad(new Vector3(cx - hw, yMin, cz + hd), new Vector3(cx - hw, yMax, cz + hd), new Vector3(cx - hw, yMax, cz - hd), new Vector3(cx - hw, yMin, cz - hd), targetTris);
        AddQuad(new Vector3(cx + hw, yMin, cz - hd), new Vector3(cx + hw, yMax, cz - hd), new Vector3(cx + hw, yMax, cz + hd), new Vector3(cx + hw, yMin, cz + hd), targetTris);
        AddQuad(new Vector3(cx - hw, yMax, cz - hd), new Vector3(cx - hw, yMax, cz + hd), new Vector3(cx + hw, yMax, cz + hd), new Vector3(cx + hw, yMax, cz - hd), targetTris);
    }

    private void AddPitchedRoof(Vector3 center, float w, float d, float yBase, float yRidge, List<int> targetTris)
    {
        float hw = w * 0.5f;
        float hd = d * 0.5f;
        float cx = center.x;
        float cz = center.z;

        Vector3 ridgeL = new Vector3(cx - hw, yRidge, cz);
        Vector3 ridgeR = new Vector3(cx + hw, yRidge, cz);

        AddQuad(new Vector3(cx - hw, yBase, cz - hd), ridgeL, ridgeR, new Vector3(cx + hw, yBase, cz - hd), targetTris);
        AddQuad(new Vector3(cx + hw, yBase, cz + hd), ridgeR, ridgeL, new Vector3(cx - hw, yBase, cz + hd), targetTris);

        AddTriangle(new Vector3(cx - hw, yBase, cz + hd), ridgeL, new Vector3(cx - hw, yBase, cz - hd), trisWalls);
        AddTriangle(new Vector3(cx + hw, yBase, cz - hd), ridgeR, new Vector3(cx + hw, yBase, cz + hd), trisWalls);
    }

    private void AddMansardRoof(Vector3 center, float wBot, float dBot, float wTop, float dTop, float yBot, float yTop, List<int> targetTris)
    {
        float hwb = wBot * 0.5f, hdb = dBot * 0.5f;
        float hwt = wTop * 0.5f, hdt = dTop * 0.5f;
        float cx = center.x, cz = center.z;

        AddQuad(new Vector3(cx - hwb, yBot, cz - hdb), new Vector3(cx - hwt, yTop, cz - hdt), new Vector3(cx + hwt, yTop, cz - hdt), new Vector3(cx + hwb, yBot, cz - hdb), targetTris);
        AddQuad(new Vector3(cx + hwb, yBot, cz + hdb), new Vector3(cx + hwt, yTop, cz + hdt), new Vector3(cx - hwt, yTop, cz + hdt), new Vector3(cx - hwb, yBot, cz + hdb), targetTris);
        AddQuad(new Vector3(cx - hwb, yBot, cz + hdb), new Vector3(cx - hwt, yTop, cz + hdt), new Vector3(cx - hwt, yTop, cz - hdt), new Vector3(cx - hwb, yBot, cz - hdb), targetTris);
        AddQuad(new Vector3(cx + hwb, yBot, cz - hdb), new Vector3(cx + hwt, yTop, cz - hdt), new Vector3(cx + hwt, yTop, cz + hdt), new Vector3(cx + hwb, yBot, cz + hdb), targetTris);

        AddQuad(new Vector3(cx - hwt, yTop, cz - hdt), new Vector3(cx - hwt, yTop, cz + hdt), new Vector3(cx + hwt, yTop, cz + hdt), new Vector3(cx + hwt, yTop, cz - hdt), targetTris);
    }

    private void AddPyramidSpire(Vector3 center, float w, float d, float yBase, float yPeak, List<int> targetTris)
    {
        float hw = w * 0.5f, hd = d * 0.5f;
        float cx = center.x, cz = center.z;
        Vector3 peak = new Vector3(cx, yPeak, cz);

        AddTriangle(new Vector3(cx - hw, yBase, cz - hd), peak, new Vector3(cx + hw, yBase, cz - hd), targetTris);
        AddTriangle(new Vector3(cx + hw, yBase, cz + hd), peak, new Vector3(cx - hw, yBase, cz + hd), targetTris);
        AddTriangle(new Vector3(cx - hw, yBase, cz + hd), peak, new Vector3(cx - hw, yBase, cz - hd), targetTris);
        AddTriangle(new Vector3(cx + hw, yBase, cz - hd), peak, new Vector3(cx + hw, yBase, cz + hd), targetTris);
    }

    private void AddQuad(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, List<int> targetTris)
    {
        int i = vertices.Count;
        vertices.Add(v0); vertices.Add(v1); vertices.Add(v2); vertices.Add(v3);
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));

        targetTris.Add(i); targetTris.Add(i + 1); targetTris.Add(i + 2);
        targetTris.Add(i); targetTris.Add(i + 2); targetTris.Add(i + 3);
    }

    private void AddTriangle(Vector3 v0, Vector3 v1, Vector3 v2, List<int> targetTris)
    {
        int i = vertices.Count;
        vertices.Add(v0); vertices.Add(v1); vertices.Add(v2);
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0.5f, 1f)); uvs.Add(new Vector2(1f, 0f));

        targetTris.Add(i); targetTris.Add(i + 1); targetTris.Add(i + 2);
    }
}
