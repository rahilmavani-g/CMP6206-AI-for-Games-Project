using UnityEngine;

public class BoidSpawner : MonoBehaviour
{
    public Boid boidPrefab;
    public int count = 20;
    public float spawnRadius = 2f;

    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-spawnRadius, spawnRadius), 0, Random.Range(-spawnRadius, spawnRadius));
            Instantiate(boidPrefab, transform.position + offset, Quaternion.identity);
        }
    }
}
