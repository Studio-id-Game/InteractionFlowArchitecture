using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public abstract class GameObject(GameObjectId objectId)
    {
        private readonly Lock stateGate = new();
        private GameObjectLifeTime state = GameObjectLifeTime.Awaik;
        private DrawState drawState = new(true, GameObjectLifeTime.Awaik, GameObjectLifeTime.Awaik);

        public GameObjectId ObjectId { get; } = objectId;

        public GameObjectTransform Transform { get; } = new() { ObjectId = objectId };

        public abstract float HitRadius { get; }

        public ObjectTimer LivingTimer { get; } = new() { MaxTime = -1f };

        public ObjectTimer DestroyingTimer { get; } = new();

        public Vector2 Position
        {
            get => Transform.WorldPosition;
            set => Transform.WorldPosition = value;
        }

        public Vector2 Scale
        {
            get => Transform.ObjectScale;
            set => Transform.ObjectScale = value;
        }

        public float RotateDegree
        {
            get => Transform.ObjectAngleDegree;
            set => Transform.ObjectAngleDegree = value;
        }

        public GameObjectLifeTime State
        {
            get
            {
                lock (stateGate)
                    return state;
            }
            private set
            {
                lock (stateGate)
                    state = value;
            }
        }

        public DrawState DrawState
        {
            get
            {
                lock (stateGate)
                    return drawState;
            }
        }

        public bool IsCompletelyRemoved
        {
            get
            {
                lock (stateGate)
                    return state == GameObjectLifeTime.Removed && drawState.CurrentState == GameObjectLifeTime.Removed;
            }
        }

        protected virtual bool ShouldDestroy => false;

        protected virtual bool ShouldRemove => false;

        protected virtual void OnCreate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
        }

        protected virtual void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
        }

        protected virtual void OnRemove(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
        }

        protected abstract void OnCollision(GameObjectCollisionInfo info, GameObject other);

        protected abstract void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions);

        protected virtual void OnInitDraw(IDrawWriter writer)
        {
        }

        protected virtual void OnCreateDraw(IDrawWriter writer)
        {
        }

        protected virtual void OnDestroyDraw(IDrawWriter writer)
        {
        }

        protected virtual void OnEndDraw(IDrawEndWriter writer)
        {
        }

        protected virtual void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
        }

        public void Draw(IDrawSystemWriter writer)
        {
            bool init;
            DrawState drawState;
            lock (stateGate)
            {
                init = this.drawState.Init;
                drawState = new DrawState(false, this.drawState.CurrentState, state);
            }

            if (init)
            {
                OnInitDraw(writer);
            }

            if (drawState.OnChangeEvent)
            {
                switch (drawState.CurrentState)
                {
                    case GameObjectLifeTime.Living:
                        OnCreateDraw(writer);
                        OnUpdateDraw(writer, drawState);
                        break;
                    case GameObjectLifeTime.Destroy:
                        OnDestroyDraw(writer);
                        OnUpdateDraw(writer, drawState);
                        break;
                    case GameObjectLifeTime.Removed:
                        OnEndDraw(writer);
                        writer.RemoveObject();
                        break;
                }
            }
            else
            {
                switch (drawState.CurrentState)
                {
                    case GameObjectLifeTime.Living:
                    case GameObjectLifeTime.Destroy:
                        OnUpdateDraw(writer, drawState);
                        break;
                }
            }

            // Publish completion only after callbacks and drawing registration cleanup succeed.
            lock (stateGate)
            {
                this.drawState = drawState;
            }
        }

        // additions is a frame-owned append-only output; callbacks must not clear or retain it.
        public void Update(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            var deltaSeconds = info.World.DeltaSeconds;
            switch (State)
            {
                case GameObjectLifeTime.Awaik:

                    OnCreate(info, additions);
                    State = GameObjectLifeTime.Living;
                    OnUpdate(info, additions);
                    break;

                case GameObjectLifeTime.Living:

                    OnUpdate(info, additions);

                    if (ShouldRemove || (LivingTimer.IsEnd && DestroyingTimer.IsEnd))
                    {
                        State = GameObjectLifeTime.Remove;
                        OnRemove(info, additions);
                        State = GameObjectLifeTime.Removed;
                    }
                    else if (ShouldDestroy || LivingTimer.IsEnd)
                    {
                        State = GameObjectLifeTime.Destroy;
                    }

                    LivingTimer.Update(deltaSeconds);
                    break;

                case GameObjectLifeTime.Destroy:
                    OnDestroy(info, additions);

                    if (ShouldRemove || DestroyingTimer.IsEnd)
                    {
                        State = GameObjectLifeTime.Remove;
                        OnRemove(info, additions);
                        State = GameObjectLifeTime.Removed;
                    }

                    DestroyingTimer.Update(deltaSeconds);
                    break;

                case GameObjectLifeTime.Remove:

                    OnRemove(info, additions);
                    State = GameObjectLifeTime.Removed;
                    break;
            }
        }

        public static void Collision(GameObjectCollisionInfo info, GameObject go1, GameObject go2)
        {
            var def = go1.Position - go2.Position;
            var rad = go1.HitRadius + go2.HitRadius;
            if (def.LengthSquared() < rad * rad)
            {
                go1.OnCollision(info, go2);
                go2.OnCollision(info, go1);
            }
        }
    }
}
