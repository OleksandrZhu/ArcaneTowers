using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    public sealed class ObjectPool : IDisposable
    {
        private readonly VisualProjectile prefab;
        private readonly GameObject root;
        private readonly Stack<VisualProjectile> available = new Stack<VisualProjectile>();
        private bool disposed;

        public ObjectPool(VisualProjectile prefab)
        {
            this.prefab = prefab;
            root = new GameObject("Visual Projectile Pool");
        }

        public void Launch(Vector3 start, Vector3 end)
        {
            if (disposed) return;
            VisualProjectile projectile = available.Count > 0
                ? available.Pop() : UnityEngine.Object.Instantiate(prefab, root.transform);
            projectile.Launch(start, end, Return);
        }

        private void Return(VisualProjectile projectile)
        {
            if (disposed || projectile == null) return;
            projectile.gameObject.SetActive(false);
            available.Push(projectile);
        }

        public void Dispose()
        {
            disposed = true;
            available.Clear();
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
