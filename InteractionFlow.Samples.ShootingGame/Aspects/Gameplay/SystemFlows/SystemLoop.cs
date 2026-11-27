using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows
{
    using GameStep = GameSystemControll.GameStep;

    internal sealed class SystemLoop(StartMenu startMenu, MainGameplay gameplay) : SystemFlow(startMenu, gameplay)
    {
        private readonly ReadOnlyDictionary<GameStep, SystemFlow> steps = new Dictionary<GameStep, SystemFlow>()
        {
            [GameStep.StartMenu] = startMenu,
            [GameStep.MainGameplay] = gameplay,
        }.AsReadOnly();

        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var controllView = context.GetRequired<ControllView>();
            var systemControll = new GameSystemControll();
            using var systemContext = new FlowContext(context)
                .With(systemControll);

            try
            {
                var currentStep = steps[GameStep.MainGameplay];

                while (true)
                {
                    var stepEnd = await currentStep.ExecuteAsync(systemContext);
                    var next = systemControll.NextStep;

                    if (stepEnd.HasException || next == GameStep.ExitGame)
                    {
                        return stepEnd;
                    }
                    else if (steps.TryGetValue(next, out var nextStep))
                    {
                        currentStep = nextStep;
                        continue;
                    }
                    else
                    {
                        continue;
                    }
                }
            }
            finally
            {
                controllView?.Write(close: true);
            }
        }
    }
}
