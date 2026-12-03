using System.Collections.Generic;
using UnityEngine;

public class Enemy
{
    public int Id { get; private set; }
    public int MatrixIndex { get; private set; }
    public Vector3 Position => position;

    private readonly float minX;
    private readonly float maxX;
    private readonly float speed;
    private readonly Vector3 size;
    private Vector3 position;
    private float direction;

    public Enemy(int id, int matrixIndex, Vector3 startPosition, Vector3 size,
                 float minX, float maxX, float speed)
    {
        Id = id;
        MatrixIndex = matrixIndex;
        position = startPosition;
        this.size = size;
        this.minX = minX;
        this.maxX = maxX;
        this.speed = speed;
        direction = Random.value > 0.5f ? 1f : -1f; //start left or right
    }

    public void Tick(float dt)
    {
        float nextX = position.x + direction * speed * dt;

        //turn around at the edges or at a wall
        if (nextX <= minX || nextX >= maxX || HitsWall(new Vector3(nextX, position.y, position.z)))
        {
            direction = -direction;
            return;
        }

        position.x = nextX;
        CollisionManager.Instance.UpdateCollider(Id, position, size);
    }

    //only obstacles and instakill blocks count as walls
    private bool HitsWall(Vector3 testPos)
    {
        if (!CollisionManager.Instance.CheckCollision(Id, testPos, out List<int> hits)) return false;

        for (int i = 0; i < hits.Count; i++)
        {
            BoxKind kind = BoxWorld.GetKind(hits[i]);
            if (kind == BoxKind.Obstacle || kind == BoxKind.Instakill) return true;
        }
        return false;
    }
}
