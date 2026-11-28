using ClassroomSeating.App;

// Entry point: wire the menu to the real console. Piped input is echoed so the output reads like a session.
new ConsoleMenu(Console.In, Console.Out, echoInput: Console.IsInputRedirected).Run();
