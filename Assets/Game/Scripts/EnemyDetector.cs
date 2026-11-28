using UnityEngine;

public class EnemyDetector : Enemy
{
    [Header("Detector Settings")]
    [SerializeField] private float detectRadius = 4f;

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;

        RevealBuildings();
    }

    private void RevealBuildings()
    {
        Building[] buildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings)
        {
            if (b.IsInvisible)
            {
                if (Vector2.Distance(transform.position, b.transform.position) <= detectRadius)
                {
                    b.IsRevealed = true;
                }
                else
                {
                    b.IsRevealed = false;
                }
            }
        }
    }

    // Чтобы при смерти детектора здания снова скрывались
    protected override void Die()
    {
        Building[] buildings = FindObjectsByType<Building>(FindObjectsSortMode.None);
        foreach (var b in buildings) b.IsRevealed = false;

        base.Die();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, detectRadius);
    }
}