using InteractionFlow.Samples.HelloDoor.Entities;

namespace InteractionFlow.Samples.HelloDoor.Lock.Entities
{
    public sealed class DoorLockState : DoorState
    {
        public bool IsLocked { get; set; } = true;

        public override string ApplyCommand(DoorCommand command)
        {
            if (command is DoorLockCommand lockCommand)
            {
                switch (lockCommand.LockAction)
                {
                    case DoorLockCommand.LockKind.Lock:
                        if (IsLocked)
                            return "The door is already locked.";
                        IsLocked = true;
                        return IsOpen ? "The door locked... but it's still open." : "The door locked.";

                    case DoorLockCommand.LockKind.Unlock:
                        if (!IsLocked)
                            return "The door is already unlocked.";
                        IsLocked = false;
                        return "The door unlocked.";
                }
            }

            if (command.Action == DoorCommand.Kind.Open && !IsOpen && IsLocked)
                return "The door is locked!";

            return command.Action == DoorCommand.Kind.Unknown
                ? "Use Open, Close, Lock or Unlock."
                : base.ApplyCommand(command);
        }
    }
}
