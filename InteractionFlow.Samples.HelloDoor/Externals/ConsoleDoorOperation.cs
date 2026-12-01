using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.Externals
{
    public sealed class ConsoleDoorOperation : Operation, IDoorOperation
    {
        public override void ForceResetMemoryState()
        {
        }

        public ValueTask<DoorCommand> ReadDoorCommandAsync()
        {
            Console.Write("Door command (Open/Close, Enter to exit): ");
            var text = Console.ReadLine()?.Trim();
            var command = new DoorCommand(text?.ToUpperInvariant() switch
            {
                "OPEN" => DoorCommand.Kind.Open,
                "CLOSE" => DoorCommand.Kind.Close,
                "" or null => DoorCommand.Kind.Exit,
                _ => DoorCommand.Kind.Unknown,
            });
            return ValueTask.FromResult(command);
        }
    }
}
