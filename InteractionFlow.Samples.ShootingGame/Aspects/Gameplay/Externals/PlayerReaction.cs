using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{

    internal sealed class PlayerReaction(IGameObjectStorage gameObjectStorage) : Reaction(gameObjectStorage), IPlayerReactionPort
    {
        public override void ForceResetMemoryState()
        {
        }

        private readonly record struct ApplayInfo(Player Player, ControllData Controll);

        public ReactionEnd ApplyControll(Player player, ControllData controll)
        {
            var retult = new ApplayInfo(player, controll).AsResult()
                .Then(TryMove)
                .Then(TryShoot);

            return GetEnd(retult.WithoutValue);
        }

        private Result<ApplayInfo> TryMove(ApplayInfo info)
        {
            var move = info.Controll.Move;
            if (move.LengthSquared() > 0.001f * 0.001)
            {
                info.Player.Move(move);
            }

            return info.AsResult();
        }

        private Result<ApplayInfo> TryShoot(ApplayInfo info)
        {
            if (info.Controll.Action1)
            {
                var bullets = info.Player.CreateBulletIDs();

                foreach (var bullet in bullets)
                {
                    var create = gameObjectStorage.GetOrCreateSafe(bullet).WithoutValue;
                    if (create.HasError(out var e)) return e;
                }
            }

            return info.AsResult();
        }
    }
}
