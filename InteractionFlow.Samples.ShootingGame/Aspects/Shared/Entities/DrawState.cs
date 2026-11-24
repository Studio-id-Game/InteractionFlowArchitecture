namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public readonly record struct DrawState(bool Init, GameObjectLifeTime PreviousState, GameObjectLifeTime CurrentState)
    {
        public bool OnChangeEvent => PreviousState != CurrentState;
        public bool OnLiving => CurrentState == GameObjectLifeTime.Living;
        public bool OnDestroy => CurrentState == GameObjectLifeTime.Destroy;
        public bool OnRemove => CurrentState == GameObjectLifeTime.Remove;
    }
}
