using UnityEngine;

public class SmartEnemy : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Returning
    }

    [Header("Referencias")]
    [SerializeField] private Transform[] patrolPoints = new Transform[4]; // 4 posiciones
    [SerializeField] private Transform targetCharacter;

    [Header("Movimiento")]
    [SerializeField] private float speed = 4f;
    [SerializeField] private float minDistance = 2f;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Detección (Producto punto)")]
    [SerializeField] private float viewAngle = 90f; // Ángulo total del cono de visión
    [SerializeField] private float maxDetectionDistance = 10f;

    [Header("Abandono de persecución")]
    [SerializeField] private float maxDistanceFromPatrolArea = 12f;

    private EnemyState currentState = EnemyState.Patrol;
    private int currentPatrolIndex = 0;
    private Vector3 returnPoint;
    private int returnNextIndex = 0;

    private void Start()
    {
        if (HasValidPatrolPoints())
        {
            currentPatrolIndex = 1 % patrolPoints.Length;
        }
    }

    private void Update()
    {
        switch (currentState)
        {
            case EnemyState.Patrol:
                PingPong();
                if (Looking())
                {
                    currentState = EnemyState.Chase;
                }
                break;

            case EnemyState.Chase:
                Follower();
                if (ShouldDropChase())
                {
                    returnPoint = GetClosestPointOnPatrolRoute(out returnNextIndex);
                    currentState = EnemyState.Returning;
                }
                break;

            case EnemyState.Returning:
                ReturnToPatrol();
                break;
        }
    }

    // 01 / Patrullaje secuencial entre las 4 posiciones
    private void PingPong()
    {
        if (!HasValidPatrolPoints()) return;

        Transform targetTransform = patrolPoints[currentPatrolIndex];
        Vector3 target = targetTransform.position;

        FaceTowards(target);
        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            speed * Time.deltaTime
        );

        Vector3 goals = target - transform.position;
        if (goals.sqrMagnitude < 0.001f)
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        }
    }

    // 02 / Seguimiento con distancia mínima
    private void Follower()
    {
        if (targetCharacter == null) return;

        Vector3 direction = targetCharacter.position - transform.position;
        FaceTowards(targetCharacter.position);

        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetCharacter.position,
                speed * Time.deltaTime
            );
        }
    }

    // Parte A / Detección con producto punto
    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toTarget = targetCharacter.position - transform.position;
        float sqrDist = toTarget.sqrMagnitude;

        if (sqrDist <= 0.0001f) return true;
        if (sqrDist > maxDetectionDistance * maxDetectionDistance) return false;

        Vector3 dirToTarget = toTarget / Mathf.Sqrt(sqrDist);
        float dot = Vector3.Dot(transform.forward, dirToTarget);
        float threshold = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);

        return dot >= threshold;
    }

    // Parte B / Condición de abandono (distancia al circuito de 4 puntos)
    private bool ShouldDropChase()
    {
        if (targetCharacter == null || !HasValidPatrolPoints()) return true;

        int unusedNextIndex;
        Vector3 closestPoint = GetClosestPointOnPatrolRoute(out unusedNextIndex);
        float sqrDistFromArea = (transform.position - closestPoint).sqrMagnitude;

        return sqrDistFromArea > maxDistanceFromPatrolArea * maxDistanceFromPatrolArea;
    }

    // Retorno físico al circuito sin reiniciar persecución a mitad de camino
    private void ReturnToPatrol()
    {
        FaceTowards(returnPoint);
        transform.position = Vector3.MoveTowards(
            transform.position,
            returnPoint,
            speed * Time.deltaTime
        );

        Vector3 toReturn = returnPoint - transform.position;
        if (toReturn.sqrMagnitude < 0.001f)
        {
            currentPatrolIndex = returnNextIndex;
            currentState = EnemyState.Patrol;
        }
    }

    private Vector3 GetClosestPointOnPatrolRoute(out int nextIndex)
    {
        nextIndex = 0;
        if (!HasValidPatrolPoints()) return transform.position;

        int count = patrolPoints.Length;
        float bestSqrDist = float.MaxValue;
        Vector3 bestPoint = patrolPoints[0].position;

        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            Vector3 a = patrolPoints[i].position;
            Vector3 b = patrolPoints[next].position;

            Vector3 candidate = GetClosestPointOnSegment(transform.position, a, b);
            float sqrDist = (transform.position - candidate).sqrMagnitude;

            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                bestPoint = candidate;
                nextIndex = next;
            }
        }

        return bestPoint;
    }

    private static Vector3 GetClosestPointOnSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float abSqr = ab.sqrMagnitude;
        if (abSqr <= 0.0001f) return a;

        float t = Vector3.Dot(point - a, ab) / abSqr;
        t = Mathf.Clamp01(t);
        return a + ab * t;
    }

    private void FaceTowards(Vector3 worldPoint)
    {
        Vector3 dir = worldPoint - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.0001f) return;

        Quaternion desiredRotation = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private bool HasValidPatrolPoints()
    {
        if (patrolPoints == null || patrolPoints.Length < 2) return false;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            if (patrolPoints[i] == null) return false;
        }
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (HasValidPatrolPoints())
        {
            Gizmos.color = Color.cyan;
            int count = patrolPoints.Length;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = patrolPoints[i].position;
                Vector3 b = patrolPoints[(i + 1) % count].position;
                Gizmos.DrawLine(a, b);
                Gizmos.DrawSphere(a, 0.2f);
            }
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, maxDetectionDistance);

        Vector3 leftBoundary = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, leftBoundary * maxDetectionDistance);
        Gizmos.DrawRay(transform.position, rightBoundary * maxDetectionDistance);

        if (Application.isPlaying && currentState == EnemyState.Returning)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(returnPoint, 0.25f);
            Gizmos.DrawLine(transform.position, returnPoint);
        }
    }
}