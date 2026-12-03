using System.Collections.Generic;
using UnityEngine;

public class Fireball
{
    public int Id { get; private set; }
    public int MatrixIndex { get; private set; }
    public Vector3 Position => position;

    private readonly Vector3 velocity;
    private readonly Vector3 size;
    private Vector3 position;
    private float life;

    public Fireball(int id, int matrixIndex, Vector3 startPosition, Vector3 size,
                    Vector3 velocity, float life)
    {
        Id = id;
        MatrixIndex = matrixIndex;
        position = startPosition;
        this.size = size;
        this.velocity = velocity;
        this.life = life;
    }

    public bool Tick(float dt, List<int> hitsToKill)
    {
        position += velocity * dt;
        life -= dt;
        if (life <= 0f) return true;

        bool hitWall = false;

        if (CollisionManager.Instance.CheckCollision(Id, position, out List<int> hits))
        {
            for (int i = 0; i < hits.Count; i++)
            {
                int hit = hits[i];
                if (hit == BoxWorld.PlayerGlobalId) continue; //ignore player

                BoxKind kind = BoxWorld.GetKind(hit);

                if (kind == BoxKind.Enemy || kind == BoxKind.Instakill)
                    hitsToKill.Add(hit);
                else if (kind == BoxKind.Obstacle || kind == BoxKind.Ground)
                    hitWall = true; //fireball stops, wall stays
            }
        }

        if (hitWall || hitsToKill.Count > 0) return true;

        CollisionManager.Instance.UpdateCollider(Id, position, size);
        return false;
    }
}
