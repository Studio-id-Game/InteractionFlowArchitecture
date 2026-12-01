namespace InteractionFlow.Samples.HelloDoor.Entities
{
    public class DoorCommand(DoorCommand.Kind action)
    {
        public enum Kind
        {
            Open,
            Close,
            Exit,
            Unknown,
        }

        public Kind Action { get; } = action;
    }
}
