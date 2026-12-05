using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
public class ProceduralTileView : MonoBehaviour
{
    public enum TileCategory
    {
        Corner,     // La Rentrée, Colle, Foyer étudiant, Rattrapage
        Property,   // Terrains constructibles (Marron à Or)
        Station,    // RER A, Bus du campus
        EventCard,  // Carte Événement
        Company,    // Machine à café
        Tax,        // Frais de scolarité
        Special     // Roulette du BDE (Niveau 3)
    }

    [Header("Identité de la Case (Campus Tycoon)")]
    public int tileIndex;
    public string tileName;
    public int price;
    public TileCategory category;
    public ProceduralBuildingGenerator.CampusGroup propertyGroup;

    [Header("Références Visuelles & Ancrages")]
    public ProceduralBuildingGenerator buildingInstance;
    public Transform buildingAnchor;
    public Transform[] pawnSlots = new Transform[3];
    public Transform[] collePrisonSlots = new Transform[3];

    [Header("Marqueurs Spéciaux (Gares / Compagnie / Roulette / Sélection)")]
    public GameObject specialOwnerMarkerRoot;
    public MeshRenderer[] specialOwnerRenderers = new MeshRenderer[0];
    public Transform rouletteWheelTransform;

    private Mesh tileMesh;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock propBlock;
    private TextMesh labelTextMesh;
    private GameObject highlightFrame;
    private bool isHighlighted;

    // Indicateurs unifiés d'appartenance (toutes cases achetables : Terrains Niv. 0..3, Gares, Compagnie)
    private GameObject ownerFrameRoot;
    private MeshRenderer[] ownerFrameInnerRenderers = new MeshRenderer[0];
    private MeshRenderer[] ownerFrameOuterRenderers = new MeshRenderer[0];
    private GameObject ownerBadgeRoot;
    private Transform ownerBadgeStem;
    private Transform ownerBadgeBillboard;
    private MeshRenderer ownerBadgeBorderRenderer;
    private MeshRenderer ownerBadgeSwatchRenderer;
    private TextMesh ownerBadgeTextMesh;
    private static Material sharedUnlitBadgeMat;

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<int> trisBaseSlab = new List<int>();   // Submesh 0 : Dalle trottoir
    private readonly List<int> trisHeaderBand = new List<int>(); // Submesh 1 : Bandeau couleur

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public void InitializeTile(
        int index,
        string nameLabel,
        int cost,
        TileCategory cat,
        ProceduralBuildingGenerator.CampusGroup group,
        float width,
        float depth,
        float height,
        Material sharedMat)
    {
        tileIndex = index;
        tileName = nameLabel;
        price = cost;
        category = cat;
        propertyGroup = group;

        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        if (sharedMat != null)
        {
            meshRenderer.sharedMaterials = new Material[] { sharedMat, sharedMat };
        }

        BuildProceduralTileMesh(width, depth, height);
        ApplyTileColors();
        SetupAnchorsAndLabel(width, depth, height);
        SetupHighlightIndicator(width, depth, height, sharedMat);

        if (category == TileCategory.Property || category == TileCategory.Station || category == TileCategory.Company)
        {
            SetupOwnerVisualIndicators(width, depth, height, sharedMat);
        }

        BoxCollider col = GetComponent<BoxCollider>();
        col.size = new Vector3(width, height + 0.1f, depth);
        col.center = new Vector3(0f, (height + 0.1f) * 0.5f, 0f);
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying || ownerBadgeBillboard == null || ownerBadgeRoot == null || !ownerBadgeRoot.activeSelf) return;
        Camera cam = Camera.main;
        if (cam != null)
        {
            ownerBadgeBillboard.rotation = cam.transform.rotation;
        }
    }

    private static Material GetOrCreateUnlitBadgeMaterial(Material fallback)
    {
        if (sharedUnlitBadgeMat != null) return sharedUnlitBadgeMat;
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh != null)
        {
            sharedUnlitBadgeMat = new Material(sh) { name = "Auto_OwnerBadge_Unlit_Mat", enableInstancing = true };
            return sharedUnlitBadgeMat;
        }
        return fallback;
    }

    /// <summary>
    /// Crée le cadre périmétrique bi-contraste autour de la case + le badge 3D flottant (VOUS / IA 1 / IA 2)
    /// pour rendre l'appartenance immédiatement lisible sur toute la carte (de jour comme de nuit).
    /// </summary>
    private void SetupOwnerVisualIndicators(float width, float depth, float height, Material sharedMat)
    {
        Material badgeMat = GetOrCreateUnlitBadgeMaterial(sharedMat);

        // 1. Cadre périmétrique bi-contraste autour de toute la case (liseré blanc/or + bordure épaisse couleur joueur)
        Transform oldFrame = transform.Find("TileOwnerFrame");
        if (oldFrame != null)
        {
            if (Application.isPlaying) Destroy(oldFrame.gameObject);
            else DestroyImmediate(oldFrame.gameObject);
        }

        GameObject frameRoot = new GameObject("TileOwnerFrame");
        frameRoot.transform.SetParent(transform, false);

        float outerY = height + 0.018f;
        float innerY = height + 0.032f;
        float outerT = 0.13f;
        float innerT = 0.085f;
        float fw = width * 0.96f;
        float fd = depth * 0.96f;

        MeshRenderer[] outerBars = new MeshRenderer[4];
        outerBars[0] = CreateMarkerPart(frameRoot.transform, "OF_Out_Front", new Vector3(0f, outerY, -fd * 0.5f + outerT * 0.5f), new Vector3(fw, 0.032f, outerT), badgeMat);
        outerBars[1] = CreateMarkerPart(frameRoot.transform, "OF_Out_Back", new Vector3(0f, outerY, fd * 0.5f - outerT * 0.5f), new Vector3(fw, 0.032f, outerT), badgeMat);
        outerBars[2] = CreateMarkerPart(frameRoot.transform, "OF_Out_Left", new Vector3(-fw * 0.5f + outerT * 0.5f, outerY, 0f), new Vector3(outerT, 0.032f, fd), badgeMat);
        outerBars[3] = CreateMarkerPart(frameRoot.transform, "OF_Out_Right", new Vector3(fw * 0.5f - outerT * 0.5f, outerY, 0f), new Vector3(outerT, 0.032f, fd), badgeMat);

        MeshRenderer[] innerBars = new MeshRenderer[4];
        innerBars[0] = CreateMarkerPart(frameRoot.transform, "OF_In_Front", new Vector3(0f, innerY, -fd * 0.5f + outerT * 0.5f), new Vector3(fw - 0.04f, 0.036f, innerT), badgeMat);
        innerBars[1] = CreateMarkerPart(frameRoot.transform, "OF_In_Back", new Vector3(0f, innerY, fd * 0.5f - outerT * 0.5f), new Vector3(fw - 0.04f, 0.036f, innerT), badgeMat);
        innerBars[2] = CreateMarkerPart(frameRoot.transform, "OF_In_Left", new Vector3(-fw * 0.5f + outerT * 0.5f, innerY, 0f), new Vector3(innerT, 0.036f, fd - 0.04f), badgeMat);
        innerBars[3] = CreateMarkerPart(frameRoot.transform, "OF_In_Right", new Vector3(fw * 0.5f - outerT * 0.5f, innerY, 0f), new Vector3(innerT, 0.036f, fd - 0.04f), badgeMat);

        ownerFrameRoot = frameRoot;
        ownerFrameOuterRenderers = outerBars;
        ownerFrameInnerRenderers = innerBars;
        ownerFrameRoot.SetActive(false);

        // 2. Panonceau / Badge propriétaire flottant (toujours face caméra) au-dessus de buildingAnchor
        if (buildingAnchor == null) return;

        Transform oldBadge = buildingAnchor.Find("OwnerBadge3D");
        if (oldBadge != null)
        {
            if (Application.isPlaying) Destroy(oldBadge.gameObject);
            else DestroyImmediate(oldBadge.gameObject);
        }

        GameObject bRoot = new GameObject("OwnerBadge3D");
        bRoot.transform.SetParent(buildingAnchor, false);
        bRoot.transform.localPosition = Vector3.zero;

        // Fine tige verticale reliant le bâtiment/terrain au badge
        MeshRenderer stemMr = CreateMarkerPart(bRoot.transform, "BadgeStem", new Vector3(0f, 0.5f, 0f), new Vector3(0.045f, 0.5f, 0.045f), sharedMat);
        ApplyBlockColor(stemMr, new Color(0.88f, 0.90f, 0.95f));
        ownerBadgeStem = stemMr.transform;

        GameObject bb = new GameObject("BadgeBillboard");
        bb.transform.SetParent(bRoot.transform, false);
        bb.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        ownerBadgeBillboard = bb.transform;

        // Cadre extérieur coloré (couleur du joueur)
        ownerBadgeBorderRenderer = CreateMarkerPart(bb.transform, "BadgeBorder", new Vector3(0f, 0f, 0.025f), new Vector3(1.54f, 0.46f, 0.03f), badgeMat);
        // Fond ardoise sombre très contrasté (lisible de jour comme de nuit)
        MeshRenderer innerBg = CreateMarkerPart(bb.transform, "BadgeInnerBg", new Vector3(0f, 0f, 0.006f), new Vector3(1.40f, 0.35f, 0.024f), badgeMat);
        ApplyBlockColor(innerBg, new Color(0.06f, 0.08f, 0.13f));
        // Pastille gauche couleur joueur
        ownerBadgeSwatchRenderer = CreateMarkerPart(bb.transform, "BadgeLeftSwatch", new Vector3(-0.58f, 0f, -0.008f), new Vector3(0.20f, 0.35f, 0.022f), badgeMat);

        // Texte 3D gras face caméra (-Z local)
        GameObject txtGo = new GameObject("BadgeText");
        txtGo.transform.SetParent(bb.transform, false);
        txtGo.transform.localPosition = new Vector3(0.11f, 0f, -0.030f);
        ownerBadgeTextMesh = txtGo.AddComponent<TextMesh>();
        ownerBadgeTextMesh.fontSize = 48;
        ownerBadgeTextMesh.characterSize = 0.044f;
        ownerBadgeTextMesh.fontStyle = FontStyle.Bold;
        ownerBadgeTextMesh.anchor = TextAnchor.MiddleCenter;
        ownerBadgeTextMesh.alignment = TextAlignment.Center;
        ownerBadgeTextMesh.color = Color.white;
        ownerBadgeTextMesh.text = "";

        ownerBadgeRoot = bRoot;
        ownerBadgeRoot.SetActive(false);
    }

    /// <summary>
    /// Met à jour tous les indicateurs 3D d'appartenance (cadre périmétrique, badge flottant VOUS/IA + étoiles, fanion).
    /// </summary>
    public void SetOwnerVisual(int ownerId, Color ownerColor, int buildingLevel = 0)
    {
        bool owned = ownerId >= 0;

        if (ownerFrameRoot != null)
        {
            ownerFrameRoot.SetActive(owned);
            if (owned)
            {
                Color outerTrim = (ownerId == 0)
                    ? new Color(1.0f, 0.86f, 0.22f)   // Liseré OR pour les biens du joueur humain (VOUS)
                    : new Color(0.95f, 0.96f, 1.0f);  // Liseré BLANC net pour détacher les biens des IA
                for (int i = 0; i < ownerFrameOuterRenderers.Length; i++) ApplyBlockColor(ownerFrameOuterRenderers[i], outerTrim);
                for (int i = 0; i < ownerFrameInnerRenderers.Length; i++) ApplyBlockColor(ownerFrameInnerRenderers[i], ownerColor);
            }
        }

        if (ownerBadgeRoot != null)
        {
            ownerBadgeRoot.SetActive(owned);
            if (owned)
            {
                float topH;
                if (buildingInstance != null)
                {
                    topH = buildingInstance.GetVisualTopHeight();
                }
                else
                {
                    topH = (category == TileCategory.Station || category == TileCategory.Company) ? 0.82f : 0.55f;
                }

                float badgeY = topH + 0.42f;
                if (ownerBadgeBillboard != null)
                {
                    ownerBadgeBillboard.localPosition = new Vector3(0f, badgeY, 0f);
                }
                if (ownerBadgeStem != null)
                {
                    float stemBottom = Mathf.Max(0.12f, topH - 0.08f);
                    float stemTop = badgeY - 0.22f;
                    float stemHeight = Mathf.Max(0.12f, stemTop - stemBottom);
                    ownerBadgeStem.localPosition = new Vector3(0f, stemBottom + stemHeight * 0.5f, 0f);
                    ownerBadgeStem.localScale = new Vector3(0.045f, stemHeight, 0.045f);
                }

                Color borderCol = (ownerId == 0) ? Color.Lerp(ownerColor, new Color(1.0f, 0.86f, 0.22f), 0.35f) : ownerColor;
                ApplyBlockColor(ownerBadgeBorderRenderer, borderCol);
                ApplyBlockColor(ownerBadgeSwatchRenderer, ownerColor);

                if (ownerBadgeTextMesh != null)
                {
                    string ownerTag = ownerId == 0 ? "VOUS" : $"IA {ownerId}";
                    string lvlTag = buildingLevel > 0 ? $" · N{buildingLevel}" : "";
                    ownerBadgeTextMesh.text = ownerTag + lvlTag;
                    ownerBadgeTextMesh.color = (ownerId == 0) ? new Color(1.0f, 0.94f, 0.62f) : Color.white;
                    ownerBadgeTextMesh.characterSize = buildingLevel > 0 ? 0.038f : 0.044f;
                }
            }
        }

        if (specialOwnerMarkerRoot != null)
        {
            specialOwnerMarkerRoot.SetActive(owned);
            if (owned)
            {
                for (int i = 0; i < specialOwnerRenderers.Length; i++)
                {
                    ApplyBlockColor(specialOwnerRenderers[i], ownerColor);
                }
            }
        }
    }

    /// <summary>
    /// Crée un marqueur visuel de propriété (bordure + fanion) pour les Gares et la Machine à café.
    /// Masqué tant que la case est libre, coloré aux couleurs du propriétaire dès l'achat.
    /// </summary>
    public void SetupSpecialOwnerMarker(float width, float depth, Material sharedMat)
    {
        if (buildingAnchor == null) return;

        Transform existing = buildingAnchor.Find("SpecialOwnerMarker");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject("SpecialOwnerMarker");
        root.transform.SetParent(buildingAnchor, false);
        root.transform.localPosition = Vector3.zero;

        List<MeshRenderer> rends = new List<MeshRenderer>();

        // 1. Cadre de sol coloré autour du kiosque / quai
        float bw = width * 0.78f;
        float bd = depth * 0.34f;
        float t = 0.09f;
        rends.Add(CreateMarkerPart(root.transform, "Border_Front", new Vector3(0f, 0.045f, -bd * 0.5f), new Vector3(bw, 0.07f, t), sharedMat));
        rends.Add(CreateMarkerPart(root.transform, "Border_Back", new Vector3(0f, 0.045f, bd * 0.5f), new Vector3(bw, 0.07f, t), sharedMat));
        rends.Add(CreateMarkerPart(root.transform, "Border_Left", new Vector3(-bw * 0.5f, 0.045f, 0f), new Vector3(t, 0.07f, bd), sharedMat));
        rends.Add(CreateMarkerPart(root.transform, "Border_Right", new Vector3(bw * 0.5f, 0.045f, 0f), new Vector3(t, 0.07f, bd), sharedMat));

        // 2. Mât + Fanion propriétaire bien visible en hauteur
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "FlagPole";
        pole.transform.SetParent(root.transform, false);
        pole.transform.localPosition = new Vector3(bw * 0.44f, 0.42f, -bd * 0.25f);
        pole.transform.localScale = new Vector3(0.06f, 0.42f, 0.06f);
        DisableCollider(pole);
        MeshRenderer poleMr = pole.GetComponent<MeshRenderer>();
        if (sharedMat != null) poleMr.sharedMaterial = sharedMat;
        ApplyBlockColor(poleMr, new Color(0.88f, 0.88f, 0.90f));

        rends.Add(CreateMarkerPart(
            root.transform,
            "OwnerFlag",
            new Vector3(bw * 0.44f - 0.20f, 0.72f, -bd * 0.25f),
            new Vector3(0.38f, 0.22f, 0.06f),
            sharedMat));

        specialOwnerMarkerRoot = root;
        specialOwnerRenderers = rends.ToArray();
        specialOwnerMarkerRoot.SetActive(false);
    }

    /// <summary>
    /// Met à jour la couleur du propriétaire sur une Gare ou une Compagnie (-1 = libre / masqué).
    /// </summary>
    public void SetSpecialOwnerVisual(int ownerId, Color ownerColor)
    {
        SetOwnerVisual(ownerId, ownerColor, 0);
    }

    /// <summary>
    /// Active ou désactive le surlignage doré lors de l'inspection d'une case au clic.
    /// </summary>
    public void SetHighlighted(bool highlighted)
    {
        isHighlighted = highlighted;
        if (highlightFrame != null)
        {
            highlightFrame.SetActive(isHighlighted);
        }
    }

    private MeshRenderer CreateMarkerPart(Transform parent, string partName, Vector3 pos, Vector3 scale, Material sharedMat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = partName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        DisableCollider(go);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (sharedMat != null) mr.sharedMaterial = sharedMat;
        return mr;
    }

    private void SetupHighlightIndicator(float width, float depth, float height, Material sharedMat)
    {
        Transform existing = transform.Find("SelectionHighlight");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject("SelectionHighlight");
        root.transform.SetParent(transform, false);
        float y = height + 0.058f;
        float t = 0.09f;
        Color gold = new Color(1.0f, 0.84f, 0.16f);

        MeshRenderer[] bars = new MeshRenderer[4];
        bars[0] = CreateMarkerPart(root.transform, "HL_Front", new Vector3(0f, y, -depth * 0.5f + t * 0.5f), new Vector3(width, 0.05f, t), sharedMat);
        bars[1] = CreateMarkerPart(root.transform, "HL_Back", new Vector3(0f, y, depth * 0.5f - t * 0.5f), new Vector3(width, 0.05f, t), sharedMat);
        bars[2] = CreateMarkerPart(root.transform, "HL_Left", new Vector3(-width * 0.5f + t * 0.5f, y, 0f), new Vector3(t, 0.05f, depth), sharedMat);
        bars[3] = CreateMarkerPart(root.transform, "HL_Right", new Vector3(width * 0.5f - t * 0.5f, y, 0f), new Vector3(t, 0.05f, depth), sharedMat);

        for (int i = 0; i < bars.Length; i++) ApplyBlockColor(bars[i], gold);
        root.SetActive(false);
        highlightFrame = root;
    }

    private static void DisableCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c != null) c.enabled = false;
    }

    private void ApplyBlockColor(MeshRenderer mr, Color col)
    {
        if (mr == null) return;
        if (propBlock == null) propBlock = new MaterialPropertyBlock();
        mr.GetPropertyBlock(propBlock);
        propBlock.SetColor(BaseColorId, col);
        propBlock.SetColor(ColorId, col);
        mr.SetPropertyBlock(propBlock);
    }

    private void BuildProceduralTileMesh(float width, float depth, float height)
    {
        if (tileMesh == null)
        {
            tileMesh = new Mesh { name = $"TileMesh_{tileIndex}" };
        }
        else
        {
            tileMesh.Clear();
        }

        vertices.Clear();
        uvs.Clear();
        trisBaseSlab.Clear();
        trisHeaderBand.Clear();

        AddBeveledBox(Vector3.zero, width, depth, 0f, height, 0.06f, trisBaseSlab);

        float bandYMin = height;
        float bandYMax = height + 0.05f;

        if (category == TileCategory.Property)
        {
            float bandDepth = depth * 0.34f;
            Vector3 bandCenter = new Vector3(0f, 0f, (depth * 0.5f) - (bandDepth * 0.5f) - 0.05f);
            AddBeveledBox(bandCenter, width * 0.92f, bandDepth, bandYMin, bandYMax, 0.02f, trisHeaderBand);
        }
        else if (category == TileCategory.Corner)
        {
            AddBeveledBox(Vector3.zero, width * 0.86f, depth * 0.86f, bandYMin, bandYMax + 0.03f, 0.03f, trisHeaderBand);
        }
        else
        {
            AddBeveledBox(new Vector3(0f, 0f, depth * 0.18f), width * 0.76f, depth * 0.24f, bandYMin, bandYMax, 0.02f, trisHeaderBand);
        }

        tileMesh.SetVertices(vertices);
        tileMesh.SetUVs(0, uvs);
        tileMesh.subMeshCount = 2;
        tileMesh.SetTriangles(trisBaseSlab, 0);
        tileMesh.SetTriangles(trisHeaderBand, 1);

        tileMesh.RecalculateNormals();
        tileMesh.RecalculateBounds();

        meshFilter.sharedMesh = tileMesh;
    }

    private void ApplyTileColors()
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        Color slabColor = (category == TileCategory.Corner)
            ? new Color(0.86f, 0.84f, 0.78f)
            : new Color(0.92f, 0.93f, 0.95f);

        Color headerColor;
        switch (category)
        {
            case TileCategory.Property:
                headerColor = ProceduralBuildingGenerator.GetColorForCampusGroup(propertyGroup);
                break;
            case TileCategory.Station:
                headerColor = new Color(0.18f, 0.22f, 0.30f);
                break;
            case TileCategory.EventCard:
                headerColor = new Color(0.55f, 0.25f, 0.85f);
                break;
            case TileCategory.Company:
                headerColor = new Color(0.42f, 0.26f, 0.14f);
                break;
            case TileCategory.Tax:
                headerColor = new Color(0.75f, 0.15f, 0.20f);
                break;
            case TileCategory.Special:
                headerColor = new Color(0.95f, 0.72f, 0.10f);
                break;
            default:
                headerColor = new Color(0.25f, 0.60f, 0.52f);
                break;
        }

        SetSubmeshColor(0, slabColor);
        SetSubmeshColor(1, headerColor);
    }

    private void SetSubmeshColor(int submeshIndex, Color col)
    {
        if (meshRenderer == null || submeshIndex >= meshRenderer.sharedMaterials.Length) return;
        meshRenderer.GetPropertyBlock(propBlock, submeshIndex);
        propBlock.SetColor(BaseColorId, col);
        propBlock.SetColor(ColorId, col);
        meshRenderer.SetPropertyBlock(propBlock, submeshIndex);
    }

    private void SetupAnchorsAndLabel(float width, float depth, float height)
    {
        float topY = height + 0.06f;

        buildingAnchor = GetOrCreateChild("BuildingAnchor");
        buildingAnchor.localPosition = new Vector3(0f, topY, depth * 0.28f);
        buildingAnchor.localRotation = Quaternion.identity;

        float pawnZ = (category == TileCategory.Property) ? -depth * 0.34f : -depth * 0.29f;
        float spacingX = width * 0.26f;

        for (int i = 0; i < 3; i++)
        {
            pawnSlots[i] = GetOrCreateChild($"PawnSlot_{i}");
            float offsetX = (i - 1) * spacingX;
            pawnSlots[i].localPosition = new Vector3(offsetX, topY, pawnZ);

            collePrisonSlots[i] = GetOrCreateChild($"ColleSlot_{i}");
            collePrisonSlots[i].localPosition = new Vector3(offsetX * 0.8f, topY + 0.03f, depth * 0.20f);
        }

        Transform labelTr = GetOrCreateChild("TileLabel3D");
        // Sur les coins, le bandeau couvre le centre (hauteur + 0.08) : on place le texte juste au-dessus pour éviter tout z-fighting
        float labelY = (category == TileCategory.Corner) ? (height + 0.105f) : (topY + 0.035f);
        float labelZ = (category == TileCategory.Corner) ? -depth * 0.04f : -depth * 0.13f;
        labelTr.localPosition = new Vector3(0f, labelY, labelZ);
        labelTr.localRotation = Quaternion.Euler(90f, 0f, 0f);

        labelTextMesh = labelTr.GetComponent<TextMesh>();
        if (labelTextMesh == null)
        {
            labelTextMesh = labelTr.gameObject.AddComponent<TextMesh>();
        }

        string formattedName = FormatTileName(tileName);
        labelTextMesh.text = price > 0
            ? $"{formattedName}\n{price} €"
            : $"{formattedName}";

        // Police plus grande (64), en gras, et dimensionnée automatiquement à la largeur/profondeur de la case sans débordement
        const int targetFontSize = 64;
        labelTextMesh.fontSize = targetFontSize;
        labelTextMesh.fontStyle = FontStyle.Bold;
        labelTextMesh.lineSpacing = 0.92f;

        string[] lines = labelTextMesh.text.Split('\n');
        int maxLineLen = GetLongestLineLength(labelTextMesh.text);
        int lineCount = Mathf.Max(1, lines.Length);

        float usableWidth = width * (category == TileCategory.Corner ? 0.80f : 0.90f);
        float usableDepth = depth * (category == TileCategory.Corner ? 0.56f : 0.44f);
        float charWidthFactor = 0.56f * targetFontSize * 0.1f;
        float lineHeightFactor = 1.08f * targetFontSize * 0.1f;

        float maxByWidth = usableWidth / Mathf.Max(1f, maxLineLen * charWidthFactor);
        float maxByDepth = usableDepth / Mathf.Max(1f, lineCount * lineHeightFactor);
        labelTextMesh.characterSize = Mathf.Clamp(Mathf.Min(maxByWidth, maxByDepth), 0.028f, 0.056f);

        labelTextMesh.anchor = TextAnchor.MiddleCenter;
        labelTextMesh.alignment = TextAlignment.Center;
        // Blanc très contrasté sur les cases de coin (fond sarcelle foncé), encre sombre nette sur les cases claires
        labelTextMesh.color = (category == TileCategory.Corner)
            ? new Color(0.98f, 0.99f, 1.0f)
            : new Color(0.06f, 0.07f, 0.11f);
    }

    private static string FormatTileName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        string s = raw
            .Replace(" – ", "\n")
            .Replace(" - ", "\n")
            .Replace(" de ", " de\n")
            .Replace(" du ", " du\n")
            .Replace(" à ", " à\n");

        // Découpe proprement les noms en 2 mots longs (ex. "Foyer étudiant", "Salle robotique") pour maximiser la taille de police
        string[] words = s.Split(' ');
        if (words.Length >= 2 && !s.Contains("\n") && s.Length > 10)
        {
            int mid = words.Length / 2;
            s = string.Join(" ", words, 0, mid) + "\n" + string.Join(" ", words, mid, words.Length - mid);
        }
        return s;
    }

    private static int GetLongestLineLength(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int max = 0;
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length > max) max = lines[i].Length;
        }
        return max;
    }

    private Transform GetOrCreateChild(string childName)
    {
        Transform existing = transform.Find(childName);
        if (existing != null) return existing;

        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        return go.transform;
    }

    public Vector3 GetStudentPawnPosition(int playerId, bool isLockedInColle = false)
    {
        int clampedId = Mathf.Clamp(playerId, 0, 2);
        if (isLockedInColle && collePrisonSlots[clampedId] != null)
        {
            return collePrisonSlots[clampedId].position;
        }
        return pawnSlots[clampedId] != null ? pawnSlots[clampedId].position : transform.position + Vector3.up * 0.3f;
    }

    private void AddBeveledBox(Vector3 center, float w, float d, float yMin, float yMax, float bevel, List<int> targetTris)
    {
        float hw = w * 0.5f;
        float hd = d * 0.5f;
        float b = Mathf.Min(bevel, hw * 0.3f, hd * 0.3f);
        float cx = center.x;
        float cz = center.z;

        Vector3 bBL = new Vector3(cx - hw, yMin, cz - hd);
        Vector3 bTL = new Vector3(cx - hw, yMin, cz + hd);
        Vector3 bTR = new Vector3(cx + hw, yMin, cz + hd);
        Vector3 bBR = new Vector3(cx + hw, yMin, cz - hd);

        Vector3 tBL = new Vector3(cx - hw + b, yMax, cz - hd + b);
        Vector3 tTL = new Vector3(cx - hw + b, yMax, cz + hd - b);
        Vector3 tTR = new Vector3(cx + hw - b, yMax, cz + hd - b);
        Vector3 tBR = new Vector3(cx + hw - b, yMax, cz - hd + b);

        AddQuad(bBL, tBL, tBR, bBR, targetTris);
        AddQuad(bTR, tTR, tTL, bTL, targetTris);
        AddQuad(bTL, tTL, tBL, bBL, targetTris);
        AddQuad(bBR, tBR, tTR, bTR, targetTris);
        AddQuad(tBL, tTL, tTR, tBR, targetTris);
    }

    private void AddQuad(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, List<int> targetTris)
    {
        int i = vertices.Count;
        vertices.Add(v0); vertices.Add(v1); vertices.Add(v2); vertices.Add(v3);
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));

        targetTris.Add(i); targetTris.Add(i + 1); targetTris.Add(i + 2);
        targetTris.Add(i); targetTris.Add(i + 2); targetTris.Add(i + 3);
    }
}
