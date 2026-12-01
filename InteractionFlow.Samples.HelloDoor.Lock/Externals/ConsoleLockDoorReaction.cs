using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using InteractionFlow.Samples.HelloDoor.Lock.Entities;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.Lock.Externals
{
    public sealed class ConsoleLockDoorReaction : Reaction, IDoorReaction
    {
        public override void ForceResetMemoryState()
        {
        }

        public ValueTask<ReactionEnd> ReactDoorAsync(DoorState state, DoorCommand command)
        {
            if (state is not DoorLockState lockState)
                throw new ArgumentException($"Lock対応の応答には {nameof(DoorLockState)} が必要です。", nameof(state));
            if (command is not DoorLockCommand lockCommand)
                throw new ArgumentException($"Lock対応の応答には {nameof(DoorLockCommand)} が必要です。", nameof(command));

            var message = lockState.ApplyCommand(lockCommand);
            Console.WriteLine(message);
            return ValueTask.FromResult(GetEnd());
        }
    }
}
