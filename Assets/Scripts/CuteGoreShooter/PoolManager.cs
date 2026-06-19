using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace CuteGoreShooter
{
[DefaultExecutionOrder(-150)]
    public partial class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        public List<PoolEntry> pools = new List<PoolEntry>();
        private readonly Dictionary<string, Queue<GameObject>> inactive = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            foreach (PoolEntry entry in pools)
            {
                if (entry == null || string.IsNullOrEmpty(entry.key) || entry.prefab == null)
                {
                    continue;
                }
                prefabs[entry.key] = entry.prefab;
                Queue<GameObject> queue = new Queue<GameObject>();
                inactive[entry.key] = queue;
                for (int i = 0; i < Mathf.Max(0, entry.prewarm); i++)
                {
                    GameObject go = Instantiate(entry.prefab, transform);
                    go.SetActive(false);
                    queue.Enqueue(go);
                }
            }
        }

        public GameObject Spawn(string key, Vector3 position, Quaternion rotation)
        {
            if (!prefabs.TryGetValue(key, out GameObject prefab))
            {
                return null;
            }
            if (!inactive.TryGetValue(key, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                inactive[key] = queue;
            }
            GameObject go = queue.Count > 0 ? queue.Dequeue() : Instantiate(prefab, transform);
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            StartCoroutine(ReturnWhenInactive(key, go));
            return go;
        }

        private IEnumerator ReturnWhenInactive(string key, GameObject go)
        {
            yield return null;
            while (go != null && go.activeSelf)
            {
                yield return null;
            }
            if (go != null)
            {
                inactive[key].Enqueue(go);
            }
        }

        [Serializable]
        public class PoolEntry
        {
            public string key;
            public GameObject prefab;
            public int prewarm = 16;
        }
    }
}
