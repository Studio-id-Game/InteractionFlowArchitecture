using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    // Game-thread-owned scratch memory. Positions, radii and collision membership
    // must remain unchanged between Build and the end of collision dispatch.
    internal sealed class CollisionGrid
    {
        private const int Columns = 64;
        private const int Rows = 64;
        private const double MinimumCellSize = 10;
        private readonly int[] heads = new int[Columns * Rows];
        private int[] next = [];
        private int[] cells = [];
        private int count;
        private int outsideHead = -1;

        public bool IsParticipating(int index) => cells[index] != -2;

        public void Clear()
        {
            count = 0;
            outsideHead = -1;
        }

        public void Collision(List<GameObject> gameObjectsCopy, GameObjectCollisionInfo collisionInfo)
        {
            var collisionGrid = this;
            var useGrid = collisionGrid.Build(gameObjectsCopy, collisionInfo.World);
            Span<int> candidateCursors = stackalloc int[10];
            for (int i = 0; i < gameObjectsCopy.Count; i++)
            {
                var go_i = gameObjectsCopy[i];

                if (useGrid)
                {
                    if (!collisionGrid.IsParticipating(i))
                        continue;
                    foreach (var j in collisionGrid.FindCandidates(i, candidateCursors))
                    {
                        GameObject.Collision(collisionInfo, go_i, gameObjectsCopy[j]);
                    }
                    continue;
                }

                if (go_i.State != GameObjectLifeTime.Living)
                    continue;

                for (int j = i + 1; j < gameObjectsCopy.Count; j++)
                {
                    var go_j = gameObjectsCopy[j];

                    if (go_j.State != GameObjectLifeTime.Living)
                        continue;

                    GameObject.Collision(collisionInfo, go_i, go_j);
                }
            }
        }

        public bool Build(List<GameObject> objects, in WorldData world)
        {
            Clear();
            Array.Fill(heads, -1);
            count = objects.Count;
            if (next.Length < count)
            {
                var capacity = Math.Max(count, Math.Max(16, next.Length * 2));
                next = new int[capacity];
                cells = new int[capacity];
            }

            double maximumRadius = 0;
            for (int i = 0; i < count; i++)
            {
                var obj = objects[i];
                cells[i] = -2; // Not participating in this collision phase.
                if (obj.State != GameObjectLifeTime.Living)
                    continue;
                var radius = obj.HitRadius;
                var position = obj.Position;
                if (!float.IsFinite(radius) || radius < 0 ||
                    !float.IsFinite(position.X) || !float.IsFinite(position.Y))
                    return false; // Preserve the reference implementation for unsupported geometry.
                maximumRadius = Math.Max(maximumRadius, radius);
                cells[i] = -1;
            }

            if (!float.IsFinite(world.Size.X) || !float.IsFinite(world.Size.Y) ||
                !float.IsFinite(world.Pivot.X) || !float.IsFinite(world.Pivot.Y) ||
                world.Size.X < 0 || world.Size.Y < 0)
                return false;

            var cellSize = Math.Max(MinimumCellSize, maximumRadius * 2);
            cellSize = Math.Max(cellSize, Math.Max(world.Size.X / (Columns - 2d), world.Size.Y / (Rows - 2d)));
            var originX = -(double)world.Size.X * world.Pivot.X - cellSize;
            var originY = -(double)world.Size.Y * world.Pivot.Y - cellSize;

            // Reverse insertion keeps each cell's indices in ascending object order.
            for (int i = count - 1; i >= 0; i--)
            {
                if (cells[i] == -2)
                    continue;
                var position = objects[i].Position;
                var x = Math.Floor((position.X - originX) / cellSize);
                var y = Math.Floor((position.Y - originY) / cellSize);
                if (x < 0 || x >= Columns || y < 0 || y >= Rows)
                {
                    next[i] = outsideHead;
                    outsideHead = i;
                    continue;
                }
                var cell = (int)y * Columns + (int)x;
                cells[i] = cell;
                next[i] = heads[cell];
                heads[cell] = i;
            }
            return true;
        }

        // Caller supplies ten integers: nine neighboring cells and the outside chain.
        public CandidateEnumerator FindCandidates(int index, Span<int> scratch)
        {
            var cell = cells[index];
            if (cell == -1)
            {
                return new(next, cells.AsSpan(0, count), default, index);
            }
            var chainCount = 0;
            if (cell >= 0)
            {
                var x = cell % Columns;
                var y = cell / Columns;
                for (int row = Math.Max(0, y - 1); row <= Math.Min(Rows - 1, y + 1); row++)
                    for (int column = Math.Max(0, x - 1); column <= Math.Min(Columns - 1, x + 1); column++)
                        AddChain(heads[row * Columns + column], index, scratch, ref chainCount);
                AddChain(outsideHead, index, scratch, ref chainCount);
            }
            return new(next, default, scratch[..chainCount], -1);
        }

        private void AddChain(int head, int index, Span<int> scratch, ref int chainCount)
        {
            while (head >= 0 && head <= index)
                head = next[head];
            if (head >= 0)
                scratch[chainCount++] = head;
        }

        // Merge ascending cell chains without materializing or sorting candidate lists.
        public ref struct CandidateEnumerator
        {
            private readonly ReadOnlySpan<int> next;
            private readonly ReadOnlySpan<int> cells;
            private Span<int> heap;
            private int linearIndex;
            public int Current { get; private set; }

            public CandidateEnumerator(ReadOnlySpan<int> next, ReadOnlySpan<int> cells,
                Span<int> heap, int linearIndex)
            {
                this.next = next;
                this.cells = cells;
                this.heap = heap;
                this.linearIndex = linearIndex;
                Current = -1;
                for (int i = heap.Length / 2 - 1; i >= 0; i--)
                    SiftDown(heap, i);
            }

            public readonly CandidateEnumerator GetEnumerator() => this;

            public bool MoveNext()
            {
                if (linearIndex >= 0)
                {
                    while (++linearIndex < cells.Length)
                    {
                        if (cells[linearIndex] == -2)
                            continue;
                        Current = linearIndex;
                        return true;
                    }
                    return false;
                }
                if (heap.IsEmpty)
                    return false;
                Current = heap[0];
                var successor = next[Current];
                if (successor >= 0)
                    heap[0] = successor;
                else
                {
                    heap[0] = heap[^1];
                    heap = heap[..^1];
                }
                SiftDown(heap, 0);
                return true;
            }

            private static void SiftDown(Span<int> heap, int index)
            {
                if (index >= heap.Length)
                    return;
                var value = heap[index];
                while (index * 2 + 1 < heap.Length)
                {
                    var child = index * 2 + 1;
                    if (child + 1 < heap.Length && heap[child + 1] < heap[child])
                        child++;
                    if (heap[child] >= value)
                        break;
                    heap[index] = heap[child];
                    index = child;
                }
                heap[index] = value;
            }
        }
    }
}
