using System;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public readonly record struct WorldData(Vector2 Size, Vector2 Pivot, float DeltaSeconds)
    {
        public TimeSpan DeltaTime => TimeSpan.FromSeconds(DeltaSeconds);

        public readonly Vector2 PositionToWorld(Vector2 position)
        {
            return Size * Pivot + position;
        }

        public readonly Vector2 WorldToPosition(Vector2 world)
        {
            return world - Size * Pivot;
        }

        public readonly bool IsInsideWorld(Vector2 position)
        {
            var view = PositionToWorld(position);

            return view.X >= 0 && view.Y >= 0 && view.X <= Size.X && view.Y <= Size.Y;
        }

        public readonly bool IsInsideWorld(Vector2 position, Vector2 itemHalfSize)
        {
            var view = PositionToWorld(position);
            var left = view.X - itemHalfSize.X;
            var right = view.X + itemHalfSize.X;
            var bottom = view.Y - itemHalfSize.Y;
            var top = view.Y + itemHalfSize.Y;

            return right >= 0 && left <= Size.X && top >= 0 && bottom <= Size.Y;
        }

        public readonly Vector2 GetInsideWorldPosition(Vector2 position, Vector2 itemHalfSize)
        {
            var view = PositionToWorld(position);
            var left = view.X - itemHalfSize.X;
            var right = view.X + itemHalfSize.X;
            var bottom = view.Y - itemHalfSize.Y;
            var top = view.Y + itemHalfSize.Y;

            if (left < 0)
                view = view with { X = itemHalfSize.X };
            else if (right > Size.X)
                view = view with { X = Size.X - itemHalfSize.X };

            if (bottom < 0)
                view = view with { Y = itemHalfSize.Y };
            else if (top > Size.Y)
                view = view with { Y = Size.Y - itemHalfSize.Y };

            return WorldToPosition(view);
        }
    }
}
