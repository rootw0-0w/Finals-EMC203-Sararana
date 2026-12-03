using System.Collections.Generic;
using UnityEngine;

public class BoxWorld
{
    //gameplay uses for spawning and functions
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> TriangleMatrices { get; } = new List<Matrix4x4>();

    // the objects solid form in game
    public List<Matrix4x4> RenderMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> RenderTriangleMatrices { get; } = new List<Matrix4x4>();

    //change colors
    public List<Matrix4x4> RenderLifeMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> RenderStarMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> RenderFireMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> RenderKillMatrices { get; } = new List<Matrix4x4>();

    public int PlayerId { get; private set; } = -1;
    public static int PlayerGlobalId { get; private set; } = -1; //fireball ignores player

    private const float PlayerScale = 0.8f;
    private const float CullMargin = 2f;
    private static readonly Vector3 FireballScale = new Vector3(0.6f, 0.6f, 0.6f);
    private static readonly Matrix4x4 Hidden = Collapsed(new Vector3(9999f, 9999f, 9999f));

    private readonly Dictionary<int, BoxKind> kinds = new Dictionary<int, BoxKind>();
    private readonly Dictionary<int, int> matrixIndexOf = new Dictionary<int, int>();
    private static Dictionary<int, BoxKind> kindsGlobal;

    private readonly List<float> boxRadius = new List<float>();
    private readonly List<float> triRadius = new List<float>();
    private readonly List<BoxKind> slotKind = new List<BoxKind>();
    private readonly Stack<int> freeBoxSlots = new Stack<int>(); //empty slots get reused

    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<Fireball> fireballs = new List<Fireball>();
    private readonly List<int> killed = new List<int>(); //reused every fireball tick

    private readonly Vector3 meshSize;
    private int playerSlot = -1;

    public BoxWorld(float width, float height, float depth)
    {
        meshSize = new Vector3(width, height, depth);
        kindsGlobal = kinds;
    }

    // Spawn

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(position, Vector3.one * PlayerScale, BoxKind.Player);
        PlayerGlobalId = PlayerId;
        playerSlot = matrixIndexOf[PlayerId];
    }

    public void CreateGround(Vector3 position, float groundWidth, float groundDepth)
        => AddBox(position, new Vector3(groundWidth, 1f, groundDepth), BoxKind.Ground, true);

    public void SpawnPlatform(Vector3 pos) => AddBox(pos, Vector3.one, BoxKind.Obstacle);

    public void SpawnInstakill(Vector3 pos) => AddBox(pos, Vector3.one, BoxKind.Instakill);

    public void SpawnPowerup(Vector3 pos, BoxKind kind) => AddBox(pos, Vector3.one * 0.6f, kind);

    public void SpawnGoal(Vector3 pos, float size) => AddBox(pos, Vector3.one * size, BoxKind.Goal);

    public void SpawnEnemy(Vector3 pos, float minX, float maxX, float speed)
    {
        int id = CollisionManager.Instance.RegisterCollider(pos, meshSize, false);
        Matrix4x4 m = TriangleMatrix(pos);

        TriangleMatrices.Add(m);
        RenderTriangleMatrices.Add(m);
        triRadius.Add(meshSize.magnitude + CullMargin);
        int slot = TriangleMatrices.Count - 1;

        kinds[id] = BoxKind.Enemy;
        matrixIndexOf[id] = slot;
        enemies.Add(new Enemy(id, slot, pos, meshSize, minX, maxX, speed));
    }

    public void SpawnFireball(Vector3 pos, Vector3 vel)
    {
        Vector3 colliderSize = ScaledSize(FireballScale);
        int id = CollisionManager.Instance.RegisterCollider(pos, colliderSize, false);
        int slot = AllocBoxSlot(BoxMatrix(pos, FireballScale), colliderSize.magnitude + CullMargin, BoxKind.Fireball);

        kinds[id] = BoxKind.Fireball;
        matrixIndexOf[id] = slot;
        fireballs.Add(new Fireball(id, slot, pos, colliderSize, vel, 3f));
    }

    // each frame

    public void MovePlayer(Vector3 position)
    {
        Vector3 scale = Vector3.one * PlayerScale;
        Matrices[playerSlot] = BoxMatrix(position, scale);
        CollisionManager.Instance.UpdateCollider(PlayerId, position, ScaledSize(scale));
    }

    public void Tick(float dt)
    {
        //enemies
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy e = enemies[i];
            e.Tick(dt);
            TriangleMatrices[e.MatrixIndex] = TriangleMatrix(e.Position);
        }

        //fireballs
        for (int i = fireballs.Count - 1; i >= 0; i--)
        {
            Fireball fb = fireballs[i];
            killed.Clear();
            bool done = fb.Tick(dt, killed);

            for (int k = 0; k < killed.Count; k++) KillBox(killed[k]);

            if (done)
            {
                KillBox(fb.Id);
                fireballs.RemoveAt(i);
            }
            else
            {
                Matrices[fb.MatrixIndex] = BoxMatrix(fb.Position, FireballScale);
            }
        }
    }

    public void CheckPlayerHits(PlayerController player) //collider checker
    {
        if (!CollisionManager.Instance.CheckCollision(PlayerId, player.Position, out List<int> hits)) return;

        for (int i = 0; i < hits.Count; i++)
        {
            int hit = hits[i];
            if (!kinds.TryGetValue(hit, out BoxKind k)) continue;

            switch (k)
            {
                case BoxKind.Instakill:
                    if (player.IsInvincible) KillBox(hit);
                    else player.Instakill();
                    break;
                case BoxKind.Enemy:
                    if (player.IsInvincible) KillBox(hit);
                    else player.TakeDamage();
                    break;
                case BoxKind.PowerupLife:
                    player.AddLife();
                    KillBox(hit);
                    break;
                case BoxKind.PowerupInvincible:
                    player.GiveInvincibility(5f);
                    KillBox(hit);
                    break;
                case BoxKind.PowerupFireball:
                    player.GiveFireball(10f);
                    KillBox(hit);
                    break;
                case BoxKind.Goal:
                    player.ReachGoal();
                    break;
            }

            if (player.IsDead || player.ReachedGoal) break;
        }
    }

    public void KillBox(int id)
    {
        bool known = kinds.TryGetValue(id, out BoxKind k);

        if (known && matrixIndexOf.TryGetValue(id, out int mi))
        {
            if (k == BoxKind.Enemy)
            {
                TriangleMatrices[mi] = Hidden;
                triRadius[mi] = 0f;
            }
            else
            {
                Matrices[mi] = Hidden;
                boxRadius[mi] = 0f;
                freeBoxSlots.Push(mi);
            }
            matrixIndexOf.Remove(id);
        }

        CollisionManager.Instance.RemoveCollider(id);
        kinds.Remove(id);

        if (known && k == BoxKind.Enemy)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (enemies[i].Id == id) { enemies.RemoveAt(i); break; }
        }
    }



    private const float ViewWidth = 20f;   //left/right
    private const float ViewHeight = 12f;  //up/down
    private const float ViewDepth = 60f;   //in front of the camera

    //sets scale to 0 if far from camers
    public void Cull(Camera cam)
    {
        for (int i = 0; i < Matrices.Count; i++)
        {
            Matrix4x4 m = Matrices[i];
            Matrix4x4 hidden = Collapsed(Position(m));
            Matrix4x4 shown = IsVisible(cam, m, boxRadius[i]) ? m : hidden;

            //each box is only drawn in one list
            BoxKind kind = slotKind[i];
            bool isColored = kind == BoxKind.PowerupLife || kind == BoxKind.PowerupInvincible
                          || kind == BoxKind.PowerupFireball || kind == BoxKind.Instakill;

            RenderMatrices[i] = isColored ? hidden : shown;
            RenderLifeMatrices[i] = kind == BoxKind.PowerupLife ? shown : hidden;
            RenderStarMatrices[i] = kind == BoxKind.PowerupInvincible ? shown : hidden;
            RenderFireMatrices[i] = kind == BoxKind.PowerupFireball ? shown : hidden;
            RenderKillMatrices[i] = kind == BoxKind.Instakill ? shown : hidden;
        }

        for (int i = 0; i < TriangleMatrices.Count; i++)
        {
            Matrix4x4 m = TriangleMatrices[i];
            RenderTriangleMatrices[i] = IsVisible(cam, m, triRadius[i]) ? m : Collapsed(Position(m));
        }
    }

    private bool IsVisible(Camera cam, Matrix4x4 m, float radius)
    {
        if (cam == null) return true;

        Transform t = cam.transform;
        Vector3 toObject = Position(m) - t.position;

        //dot product = how far the object is along each camera direction
        float forward = Vector3.Dot(toObject, t.forward); //in front / behind
        float side = Vector3.Dot(toObject, t.right);      //left / right
        float up = Vector3.Dot(toObject, t.up);           //above / below

        if (forward < -radius || forward > ViewDepth + radius) return false;
        if (Mathf.Abs(side) > ViewWidth + radius) return false;
        if (Mathf.Abs(up) > ViewHeight + radius) return false;
        return true;
    }

    //tag users

    public static BoxKind GetKind(int id)
    {
        if (kindsGlobal != null && kindsGlobal.TryGetValue(id, out BoxKind k)) return k;
        return BoxKind.Obstacle;
    }

    //things that block the player
    public static bool IsSolid(BoxKind k) => k == BoxKind.Ground || k == BoxKind.Obstacle;

    private static Vector3 Position(Matrix4x4 m) => new Vector3(m.m03, m.m13, m.m23);

    private Vector3 ScaledSize(Vector3 scale) => Vector3.Scale(meshSize, scale);

    //cube mesh starts at a corner, so shift it back half its size to line up with the collider
    private Matrix4x4 BoxMatrix(Vector3 center, Vector3 scale)
        => Matrix4x4.TRS(center - Vector3.Scale(scale, meshSize) * 0.5f, Quaternion.identity, scale);

    //triangle mesh is centered on x/z with its base at y = 0
    private Matrix4x4 TriangleMatrix(Vector3 center)
        => Matrix4x4.TRS(center - Vector3.up * (meshSize.y * 0.5f), Quaternion.identity, Vector3.one);

    //scale 0 matrix that keeps its position
    private static Matrix4x4 Collapsed(Vector3 p)
    {
        Matrix4x4 m = Matrix4x4.zero;
        m.m03 = p.x; m.m13 = p.y; m.m23 = p.z; m.m33 = 1f;
        return m;
    }

    private int AllocBoxSlot(Matrix4x4 m, float radius, BoxKind kind)
    {
        //reuse an empty slot if there is one
        if (freeBoxSlots.Count > 0)
        {
            int slot = freeBoxSlots.Pop();
            Matrices[slot] = m;
            boxRadius[slot] = radius;
            slotKind[slot] = kind;
            return slot;
        }

        Matrices.Add(m);
        RenderMatrices.Add(m);
        RenderLifeMatrices.Add(m);
        RenderStarMatrices.Add(m);
        RenderFireMatrices.Add(m);
        RenderKillMatrices.Add(m);
        boxRadius.Add(radius);
        slotKind.Add(kind);
        return Matrices.Count - 1;
    }

    private int AddBox(Vector3 center, Vector3 scale, BoxKind kind, bool alwaysVisible = false)
    {
        Vector3 colliderSize = ScaledSize(scale);
        int id = CollisionManager.Instance.RegisterCollider(center, colliderSize, kind == BoxKind.Player);
        float radius = alwaysVisible ? float.PositiveInfinity : colliderSize.magnitude + CullMargin;

        int slot = AllocBoxSlot(BoxMatrix(center, scale), radius, kind);
        kinds[id] = kind;
        matrixIndexOf[id] = slot;
        return id;
    }
}
