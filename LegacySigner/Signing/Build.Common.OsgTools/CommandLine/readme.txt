This tool originated from http://toolbox/sites/23831/default.aspx and is a forked version.

The CommandLine framework allows a program to easily implement command line parsing through CLR attributes.  
All that is needed is to derive from the Command class and attribute the class with the different options
avialable on that command.  Then in the Main() of the program create the command using the CommandFactory
passing in the command line arguments given to the class.

Here is an example of how to call the infrastructure.  This assumes that the Command objects are in the executing
assembly.

static int Main(string[] arguments)
{
    Command command = null ;

    CommandFactory factory = new CommandFactory(Assembly.GetExecutingAssembly(), new SimpleCommandOptionParser());

    using (Command command = factory.Create(arguments))
	{
		command.Run();
		return command.ReturnCode;
	}
}

You can also use the more robust build in application starter:

static int Main(string[] arguments)
{
	return CommandLineApplication.StartApplication(commandLineArgs, CommandAssemblies[]);
}

If a user does not provide a help command (a command marked with the command attribute and defining name 'help'), a default will be provided.

Additional Examples:
	
	ExampleCommand.txt
		An example command implementation