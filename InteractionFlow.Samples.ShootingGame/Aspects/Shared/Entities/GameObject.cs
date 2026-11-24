using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public readonly record struct DrawState(bool Init, GameObjectLifeTime PreviousState, GameObjectLifeTime CurrentState)
    {
        public bool OnChangeEvent => PreviousState != CurrentState;
        public bool OnLiving => CurrentState == GameObjectLifeTime.Living;
        public bool OnDestroy => CurrentState == GameObjectLifeTime.Destroy;
        public bool OnRemove => CurrentState == GameObjectLifeTime.Remove;
    }

    public abstract class GameObject(GameObjectId objectId)
    {
        private readonly Lock stateGate = new();
        private GameObjectLifeTime state = GameObjectLifeTime.Awaik;
        private DrawState drawState = new(true, GameObjectLifeTime.Awaik, GameObjectLifeTime.Awaik);

        public GameObjectTransform Transform { get; } = new() { ObjectId = objectId };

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
            protected set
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
        public GameObjectId ObjectId { get; } = objectId;
        public abstract float Radius { get; }

        public bool IsCompletelyRemoved
        {
            get
            {
                lock (stateGate)
                    return state == GameObjectLifeTime.Removed && drawState.CurrentState == GameObjectLifeTime.Removed;
            }
        }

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
            switch (State)
            {
                case GameObjectLifeTime.Awaik:
                    OnCreate(info, additions);
                    State = GameObjectLifeTime.Living;
                    OnUpdate(info, additions);
                    break;
                case GameObjectLifeTime.Living:
                    OnUpdate(info, additions);
                    break;
                case GameObjectLifeTime.Destroy:
                    OnDestroy(info, additions);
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
            var rad = go1.Radius + go2.Radius;
            if (def.LengthSquared() < rad * rad)
            {
                go1.OnCollision(info, go2);
                go2.OnCollision(info, go1);
            }
        }
    }
}
