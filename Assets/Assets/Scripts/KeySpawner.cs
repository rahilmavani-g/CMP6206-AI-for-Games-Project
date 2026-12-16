using System.Collections.Generic;
using UnityEngine;

public class KeySpawner : MonoBehaviour
{
    public GameObject keyPrefab;
    public Transform[] spawnPoints;
    public int keyCount = 3;

    //the keys that spawned
    public List<Transform> keys = new List<Transform>();

    void Awake()
    {
        //copy the points into a list to avoid spawn sharing
        List<Transform> available = new List<Transform>(spawnPoints);

        for (int i = 0; i < keyCount; i++)
        {
            int r = Random.Range(0, available.Count);
            Transform point = available[r];
            available.Remove(point);

            GameObject key = Instantiate(keyPrefab, point.position, Quaternion.identity);
            keys.Add(key.transform);
        }
    }
}
