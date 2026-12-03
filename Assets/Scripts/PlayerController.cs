using System.Collections.Generic;
using UnityEngine;

public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;
    private float starTimer;     //invincibility duration
    private float hurtTimer;     //safe duration after taking damage
    private float fireballTimer; //fireball duration

    //jump: fast up, slow down
    private const float JumpForce = 12f;
    private const float FallMultiplier = 3f;   //falling gravity = gravity * this
    private const float AirSpeedFactor = 0.5f; //half speed in the air
    private const float MaxFallSpeed = 30f;
    private const float HurtDelaySeconds = 1f;
    private const int BisectSteps = 6;

    public int Lives { get; private set; } = 10;
    public bool IsDead { get; private set; }
    public bool ReachedGoal { get; private set; }
    public bool IsInvincible => starTimer > 0f;
    public bool HasFireball => fireballTimer > 0f;
    public Vector3 Position => position;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition, float speed, float gravity)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        position = startPosition;
    }

    public void Tick(float dt)
    {
        if (IsDead || ReachedGoal) return;

        //count down timers
        if (starTimer > 0f) starTimer -= dt;
        if (hurtTimer > 0f) hurtTimer -= dt;
        if (fireballTimer > 0f) fireballTimer -= dt;

        Jump();
        ApplyGravity(dt);
        MoveHorizontal(dt);
        MoveVertical(dt);

        world.MovePlayer(position);
        if (cameraFollow != null) cameraFollow.SetPlayerPosition(position);

        world.CheckPlayerHits(this);
    }

    private void Jump()
    {
        if (!isGrounded) return;
        if (!Input.GetKeyDown(KeyCode.W)) return;

        velocity.y = JumpForce;
        isGrounded = false;
    }

    private void ApplyGravity(float dt)
    {
        float g = velocity.y < 0f ? gravity * FallMultiplier : gravity;
        velocity.y = Mathf.Max(velocity.y - g * dt, -MaxFallSpeed);
    }

    private void MoveHorizontal(float dt)
    {
        float input = 0f;
        if (Input.GetKey(KeyCode.A)) input -= 1f;
        if (Input.GetKey(KeyCode.D)) input += 1f;
        if (input == 0f) return;

        float factor = isGrounded ? 1f : AirSpeedFactor;
        TryMove(new Vector3(input * speed * factor * dt, 0f, 0f));
    }

    private void MoveVertical(float dt)
    {
        bool blocked = TryMove(new Vector3(0f, velocity.y * dt, 0f));

        //grounded when falling and hit object
        isGrounded = blocked && velocity.y <= 0f;
        if (blocked) velocity.y = 0f; //landed or hit a ceiling
    }

    //moves by delta, if blocked moves very far so player touches surface
    private bool TryMove(Vector3 delta)
    {
        Vector3 target = position + delta;
        if (!IsBlocked(target))
        {
            position = target;
            return false;
        }

        float low = 0f, high = 1f;
        for (int i = 0; i < BisectSteps; i++)
        {
            float mid = (low + high) * 0.5f;
            if (IsBlocked(position + delta * mid)) high = mid;
            else low = mid;
        }
        position += delta * low;
        return true;
    }

    //only ground and obstacles block the player
    private bool IsBlocked(Vector3 proposed)
    {
        if (!CollisionManager.Instance.CheckCollision(world.PlayerId, proposed, out List<int> hits)) return false;

        for (int i = 0; i < hits.Count; i++)
            if (BoxWorld.IsSolid(BoxWorld.GetKind(hits[i]))) return true;

        return false;
    }

    //powerups and damage

    public void AddLife() { Lives++; }

    public void GiveInvincibility(float seconds) { starTimer = Mathf.Max(starTimer, seconds); }

    public void GiveFireball(float seconds) { fireballTimer = Mathf.Max(fireballTimer, seconds); }

    public void TakeDamage()
    {
        if (IsDead || IsInvincible || hurtTimer > 0f) return;

        Lives--;
        hurtTimer = HurtDelaySeconds;
        if (Lives <= 0) IsDead = true;
    }

    public void Instakill()
    {
        if (IsInvincible) return;
        Lives = 0;
        IsDead = true;
    }

    public void ReachGoal() { ReachedGoal = true; }
}
