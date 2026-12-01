using InteractionFlow.Samples.HelloDoor.Entities;

namespace InteractionFlow.Samples.HelloDoor.Lock.Entities
{
    public sealed class DoorLockCommand(DoorCommand.Kind action, DoorLockCommand.LockKind lockAction)
        : DoorCommand(action)
    {
        public enum LockKind
        {
            Lock,
            Unlock,
            Unknown,
        }

        public LockKind LockAction { get; } = lockAction;
    }
}
