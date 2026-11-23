using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Numerics;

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

        public GameObjectLifeTime State { get; protected set; } = GameObjectLifeTime.Awaik;
        public DrawState DrawState { get; private set; } = new(true, GameObjectLifeTime.Awaik, GameObjectLifeTime.Awaik);
        public GameObjectId ObjectId { get; } = objectId;
        public abstract float Radius { get; }

        public bool IsCompletelyRemoved => State == GameObjectLifeTime.Removed && DrawState.CurrentState == GameObjectLifeTime.Removed;

        protected virtual void OnCreate(GameObjectUpdateInfo info)
        {
        }

        protected virtual void OnDestroy(GameObjectUpdateInfo info)
        {
        }

        protected virtual void OnRemove(GameObjectUpdateInfo info)
        {
        }

        protected abstract void OnCollision(GameObjectCollisionInfo info, GameObject other);
        protected abstract void OnUpdate(GameObjectUpdateInfo info);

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
            var init = DrawState.Init;
            var drawState = new DrawState(false, DrawState.CurrentState, State);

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

            DrawState = drawState;
        }

        public void Update(GameObjectUpdateInfo info)
        {
            switch (State)
            {
                case GameObjectLifeTime.Awaik:
                    OnCreate(info);
                    State = GameObjectLifeTime.Living;
                    OnUpdate(info);
                    break;
                case GameObjectLifeTime.Living:
                    OnUpdate(info);
                    break;
                case GameObjectLifeTime.Destroy:
                    OnDestroy(info);
                    break;
                case GameObjectLifeTime.Remove:
                    OnRemove(info);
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
