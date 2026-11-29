using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows
{
    using GameScene = GameSystemControll.GameScene;

    internal sealed class SystemLoop(StartMenu startMenu, MainGameplay gameplay) : SystemFlow(startMenu, gameplay)
    {
        private readonly ReadOnlyDictionary<GameScene, SystemFlow> steps = new Dictionary<GameScene, SystemFlow>()
        {
            [GameScene.StartMenu] = startMenu,
            [GameScene.MainGameplay] = gameplay,
        }.AsReadOnly();

        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var controllView = context.GetRequired<ControllView>();
            var controll = context.GetRequired<Controll>();
            var timer = new GameSystemTimer();
            var systemControll = new GameSystemControll(timer);
            using var systemContext = new FlowContext(context)
                .With(systemControll);

            await controll.WaitForViewReadyAsync();
            timer.Start();
            try
            {
                var currentStep = steps[GameScene.StartMenu];

                while (true)
                {
                    var stepEnd = await currentStep.ExecuteAsync(systemContext);
                    var next = systemControll.NextScene;

                    if (stepEnd.HasException)
                    {
                        timer.Stop();
                        return stepEnd;
                    }
                    else if (next == GameScene.None)
                    {
                        continue;
                    }
                    else if (next == GameScene.ExitGame)
                    {
                        timer.Stop();
                        return stepEnd;
                    }
                    else if (steps.TryGetValue(next, out var nextStep))
                    {
                        currentStep = nextStep;
                        timer.SceneRestart();
                        continue;
                    }
                    else
                    {
                        throw new InvalidOperationException($"Invalid next scene: {(int)next} ({Enum.GetName(next)})");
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
