using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using InteractionFlow.Samples.HelloDoor.Lock.Entities;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.Lock.Externals
{
    public sealed class ConsoleLockDoorOperation : Operation, IDoorOperation
    {
        public override void ForceResetMemoryState()
        {
        }

        public ValueTask<DoorCommand> ReadDoorCommandAsync()
        {
            Console.Write("Door command (Open/Close/Lock/Unlock, Enter to exit): ");
            var text = Console.ReadLine()?.Trim().ToUpperInvariant();
            var action = text switch
            {
                "OPEN" => DoorCommand.Kind.Open,
                "CLOSE" => DoorCommand.Kind.Close,
                "" or null => DoorCommand.Kind.Exit,
                _ => DoorCommand.Kind.Unknown,
            };
            var lockAction = text switch
            {
                "LOCK" => DoorLockCommand.LockKind.Lock,
                "UNLOCK" => DoorLockCommand.LockKind.Unlock,
                _ => DoorLockCommand.LockKind.Unknown,
            };
            return ValueTask.FromResult<DoorCommand>(new DoorLockCommand(action, lockAction));
        }
    }
}
