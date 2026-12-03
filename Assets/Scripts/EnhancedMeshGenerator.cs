using UnityEngine;

public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material material;
    public int instanceCount = 15; 
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Powerup Colors")]
    public Color lifeColor = Color.green;
    public Color invincibleColor = Color.yellow;
    public Color fireballColor = new Color(1f, 0.45f, 0f);
    public Color instakillColor = Color.red;

    [Header("Player")]
    public float movementSpeed = 8f;
    public float gravity = 25f; 
    
    [Header("Combat")]
    public float fireballCooldown = 0.8f; 
    private float fireballTimer;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    public float constantZPosition = 0f;

    [Header("Ground")]
    public float groundY = -5f;
    public float groundWidth = 1000f; 
    public float groundDepth = 1000f; 

    private BoxWorld world;
    private PlayerController player;
    private InstancedBoxRenderer boxRenderer;
    private InstancedBoxRenderer triangleRenderer; 
    private InstancedBoxRenderer lifeRenderer; 
    private InstancedBoxRenderer starRenderer;
    private InstancedBoxRenderer fireRenderer;
    private InstancedBoxRenderer killRenderer;
    private Camera viewCamera;

    public PlayerController Player => player;

    void Start()
    {
        material.enableInstancing = true;

        SetupCamera();
        viewCamera = cameraFollow.GetComponent<Camera>();

        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        boxRenderer = new InstancedBoxRenderer(mesh, material);

        // gets its own color but same cube mesh
        lifeRenderer = new InstancedBoxRenderer(mesh, MakeColored(lifeColor));
        starRenderer = new InstancedBoxRenderer(mesh, MakeColored(invincibleColor));
        fireRenderer = new InstancedBoxRenderer(mesh, MakeColored(fireballColor));
        killRenderer = new InstancedBoxRenderer(mesh, MakeColored(instakillColor));

        Mesh triMesh = TriangleMeshBuilder.Build(width, height, depth); 
        triangleRenderer = new InstancedBoxRenderer(triMesh, material); 

        world = new BoxWorld(width, height, depth);

        //ground
        world.CreateGround(new Vector3(0, groundY - 0.5f, constantZPosition), groundWidth, groundDepth);

        //player 
        Vector3 playerStart = new Vector3(0f, groundY + 2f, constantZPosition);
        world.CreatePlayer(playerStart);

        // air platforms
        world.SpawnPlatform(new Vector3(9f, groundY + 3f, constantZPosition));
        world.SpawnPlatform(new Vector3(10f, groundY + 3f, constantZPosition));
        world.SpawnPlatform(new Vector3(15f, groundY + 3f, constantZPosition));
        world.SpawnPlatform(new Vector3(16f, groundY + 3f, constantZPosition));
        world.SpawnPlatform(new Vector3(25f, groundY + 3f, constantZPosition));
        world.SpawnPlatform(new Vector3(26f, groundY + 3f, constantZPosition));

        //land obstacle
        world.SpawnPlatform(new Vector3(35f, groundY + 0.5f, constantZPosition));

        //insta kill block
        world.SpawnInstakill(new Vector3(20, groundY + 0.5f, constantZPosition));
        world.SpawnInstakill(new Vector3(40, groundY + 0.5f, constantZPosition));

        //triangle enemy
        float[] enemyPositions = { 10f, 22f, 35f };
        foreach (float x in enemyPositions)
        {
            world.SpawnEnemy(new Vector3(x, groundY + 0.5f, constantZPosition), x - 3f, x + 3f, 3f);
        }

        //Spawn Powerups
        world.SpawnPowerup(new Vector3(15f, groundY + 4.5f, constantZPosition), BoxKind.PowerupLife);
        world.SpawnPowerup(new Vector3(25f, groundY + 4.5f, constantZPosition), BoxKind.PowerupInvincible);
        world.SpawnPowerup(new Vector3(9f, groundY + 4.5f, constantZPosition), BoxKind.PowerupLife);
        world.SpawnPowerup(new Vector3(5f, groundY + 1f, constantZPosition), BoxKind.PowerupFireball);
        
        //Win Consition
        world.SpawnGoal(new Vector3(45f, groundY + 1.5f, constantZPosition), 3f);

        player = new PlayerController(world, cameraFollow, playerStart, movementSpeed, gravity);
        fireballTimer = fireballCooldown;
    }

    void Update()
    {
        world.Tick(Time.deltaTime);
        player.Tick(Time.deltaTime);

        // shoot when fireball 
        fireballTimer -= Time.deltaTime;
        if (player.HasFireball && !player.IsDead && !player.ReachedGoal)
        {
            if (Input.GetKeyDown(KeyCode.Space) && fireballTimer <= 0f)
            {
                world.SpawnFireball(player.Position, Vector3.right * 25f);
                fireballTimer = fireballCooldown;
            }
        }

        world.Cull(viewCamera);
        boxRenderer.Render(world.RenderMatrices); //renderers
        triangleRenderer.Render(world.RenderTriangleMatrices);
        lifeRenderer.Render(world.RenderLifeMatrices);   
        starRenderer.Render(world.RenderStarMatrices);  
        fireRenderer.Render(world.RenderFireMatrices);   
        killRenderer.Render(world.RenderKillMatrices); 
    }

    // for powerups have different colors at play
    private Material MakeColored(Color color)
    {
        Material copy = new Material(material);
        copy.color = color;
        copy.enableInstancing = true;
        return copy;
    }

    private void SetupCamera() //camera setup with camerafollow confirm
    {
        if (cameraFollow != null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
        }

        cameraFollow.offset = new Vector3(0, 2, -15f);
        cameraFollow.smoothSpeed = 0.1f;
    }
}
