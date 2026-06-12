using UnityEngine;

/// <summary>
/// WorldBuilder - Utility script untuk setup scene 3D HD secara otomatis.
/// Gunakan menu [Tools → World → Setup HD Scene] di Unity Editor.
/// Juga berisi helper untuk spawn dan konfigurasi elemen dunia.
///
/// CARA PAKAI DI EDITOR:
///   Attach ke empty GO, lalu klik "Setup Scene" di Inspector (custom editor button)
///   atau gunakan menu Tools → World Builder.
/// </summary>
public class WorldBuilder : MonoBehaviour
{
    [Header("Scene Setup")]
    [Tooltip("Klik Setup Scene di Inspector untuk apply semua pengaturan")]
    public bool AutoSetupOnPlay = false;

    [Header("Ground")]
    public Material GroundMaterial;
    public Vector2  GroundSize     = new Vector2(100f, 100f);
    public float    GroundY        = 0f;

    [Header("Boundary Walls (invisible)")]
    public bool CreateBoundaries   = true;
    public Vector2 BoundarySize    = new Vector2(95f, 95f);

    [Header("Spawn Points")]
    public Transform PlayerSpawnPoint;

    [Header("Light Probes")]
    public bool GenerateLightProbeGrid = true;
    public int  ProbeGridX = 5;
    public int  ProbeGridZ = 5;
    public float ProbeHeight = 1.5f;
    public float ProbeSpacing = 8f;

    void Start()
    {
        if (AutoSetupOnPlay)
            SetupScene();

        SpawnPlayer();
    }

    // ── Setup ─────────────────────────────────────────────────────────────────
    public void SetupScene()
    {
        CreateGround();
        if (CreateBoundaries) CreateInvisibleWalls();
        SetupRenderSettings();
    }

    private void CreateGround()
    {
        var existing = GameObject.Find("_Ground");
        if (existing != null) return;

        var go  = GameObject.CreatePrimitive(PrimitiveType.Plane);
        go.name = "_Ground";
        go.transform.position   = new Vector3(0, GroundY, 0);
        go.transform.localScale = new Vector3(GroundSize.x * 0.1f, 1f, GroundSize.y * 0.1f);
        go.layer = LayerMask.NameToLayer("Default");

        if (GroundMaterial != null)
            go.GetComponent<Renderer>().material = GroundMaterial;
    }

    private void CreateInvisibleWalls()
    {
        string[] names = { "_WallN", "_WallS", "_WallE", "_WallW" };
        Vector3[] positions =
        {
            new Vector3(0,  5f,  BoundarySize.y * 0.5f),
            new Vector3(0,  5f, -BoundarySize.y * 0.5f),
            new Vector3( BoundarySize.x * 0.5f, 5f, 0),
            new Vector3(-BoundarySize.x * 0.5f, 5f, 0),
        };
        Vector3[] scales =
        {
            new Vector3(BoundarySize.x, 10f, 1f),
            new Vector3(BoundarySize.x, 10f, 1f),
            new Vector3(1f, 10f, BoundarySize.y),
            new Vector3(1f, 10f, BoundarySize.y),
        };

        for (int i = 0; i < 4; i++)
        {
            if (GameObject.Find(names[i]) != null) continue;
            var go  = new GameObject(names[i]);
            go.transform.position   = positions[i];
            go.transform.localScale = scales[i];
            var col = go.AddComponent<BoxCollider>();
        }
    }

    private void SetupRenderSettings()
    {
        RenderSettings.ambientMode      = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor  = new Color(0.5f, 0.6f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.45f);
        RenderSettings.ambientGroundColor  = new Color(0.15f, 0.15f, 0.12f);
        RenderSettings.reflectionIntensity = 0.7f;
    }

    // ── Player Spawn ──────────────────────────────────────────────────────────
    private void SpawnPlayer()
    {
        if (PlayerSpawnPoint == null) return;
        var player = GameObject.FindWithTag("Player");
        if (player == null) return;
        player.transform.position = PlayerSpawnPoint.position;
        player.transform.rotation = PlayerSpawnPoint.rotation;
    }
}
