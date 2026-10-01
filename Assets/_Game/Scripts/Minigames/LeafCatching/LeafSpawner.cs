using System;
using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.LeafCatching
{
    /// <summary>
    /// Spawns pooled leaves at random positions across the canopy width.
    /// </summary>
    public class LeafSpawner : MonoBehaviour
    {
        [SerializeField] LeafMotion leafPrefab;
        [SerializeField] int poolSize = 24;
        [SerializeField] Transform canopyCenter;
        [SerializeField] float canopyWidth = 9f;
        [SerializeField] Transform groundLine;

        readonly Stack<LeafMotion> pool = new Stack<LeafMotion>();
        readonly List<LeafMotion> active = new List<LeafMotion>();
        LeafCatchingConfig config;
        float timer;
        bool spawning;

        public IReadOnlyList<LeafMotion> Active => active;
        public event Action<LeafMotion> OnSpawned;

        void Awake()
        {
            for (int i = 0; i < poolSize; i++)
            {
                LeafMotion leaf = Instantiate(leafPrefab, transform);
                leaf.gameObject.SetActive(false);
                pool.Push(leaf);
            }
        }

        public void StartSpawning(LeafCatchingConfig config)
        {
            this.config = config;
            timer = 0f;
            spawning = true;
        }

        public void StopSpawning()
        {
            spawning = false;
            for (int i = active.Count - 1; i >= 0; i--)
                Release(active[i]);
        }

        public void Release(LeafMotion leaf)
        {
            if (!active.Remove(leaf))
                return;

            leaf.gameObject.SetActive(false);
            pool.Push(leaf);
        }

        void Update()
        {
            if (!spawning)
                return;

            timer -= Time.deltaTime;
            if (timer > 0f)
                return;

            timer = config.spawnInterval;
            if (pool.Count == 0)
                return;

            LeafMotion leaf = pool.Pop();
            Vector3 position = canopyCenter.position;
            position.x += UnityEngine.Random.Range(-0.5f, 0.5f) * canopyWidth;
            leaf.gameObject.SetActive(true);
            leaf.Launch(this, config, position, groundLine.position.y);
            active.Add(leaf);
            OnSpawned?.Invoke(leaf);
        }

        void OnDrawGizmosSelected()
        {
            if (canopyCenter == null)
                return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(canopyCenter.position, new Vector3(canopyWidth, 0.2f, 0.2f));
        }
    }
}
