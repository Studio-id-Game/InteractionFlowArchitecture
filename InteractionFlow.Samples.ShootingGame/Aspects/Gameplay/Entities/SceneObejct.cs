using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public abstract class SceneObejct(GameObjectId objectId) : GameObject(objectId)
    {
        private bool shouldRemove;

        protected override bool ShouldRemove => shouldRemove;

        public void RemoveSelfFromScene()
        {
            shouldRemove = true;
        }
    }
}
