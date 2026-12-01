namespace InteractionFlow.Samples.HelloDoor.Entities
{
    public class DoorState
    {
        public bool IsOpen { get; set; }

        public bool ExitRequested { get; set; }

        public virtual string ApplyCommand(DoorCommand command)
        {
            if (IsOpen)
            {
                switch (command.Action)
                {
                    case DoorCommand.Kind.Open:
                        return "The door is already open.";

                    case DoorCommand.Kind.Close:
                        IsOpen = false;
                        return "The door closed.";

                    case DoorCommand.Kind.Exit:
                        ExitRequested = true;
                        return "Welcome to the world of Interaction Flow! Enjoy your adventure!";
                }
            }
            else
            {
                switch (command.Action)
                {
                    case DoorCommand.Kind.Open:
                        IsOpen = true;
                        return "The door opened.";

                    case DoorCommand.Kind.Close:
                        return "The door is already closed.";

                    case DoorCommand.Kind.Exit:
                        return "You need to open the door to exit!";
                }
            }

            return "Use Open or Close.";
        }
    }
}
