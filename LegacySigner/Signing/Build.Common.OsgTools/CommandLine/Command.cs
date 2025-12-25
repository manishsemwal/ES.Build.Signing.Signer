// ----------------------------------------------------------------------------------------
// <copyright file="Command.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.IO;

    /// <summary>
    ///    Base class for all commands.
    /// </summary>
    public abstract class Command : IDisposable
    {
        #region Fields

        #endregion

        #region Constructor/Destructor

        /// <summary>
        ///    Destructor for command object.  Calls dispose.
        /// </summary>
        ~Command()
        {
            this.Dispose(false);
        }

        #endregion

        #region Properties

        /// <summary>
        ///    Gets the return code for the command.
        /// </summary>
        public int ReturnCode
        {
            get;
            set;
        }

        /// <summary>
        ///    Gets or sets the command output.  Output of the command is written to this text writer.
        /// </summary>
        public TextWriter Output
        {
            get;
            set;
        }

        /// <summary>
        ///    Gets or sets the command error stream.  Errors are output to this.
        /// </summary>
        public TextWriter Error
        {
            get;
            set;
        }

        /// <summary>
        ///    Gets or sets the commands specification.
        /// </summary>
        public CommandSpecification Specification
        {
            get;
            set;
        }

        #endregion

        /// <summary>
        ///    Runs command given the command line options.
        /// </summary>
        public void Run()
        {
            if (this.Output == null)
            {
                throw new CommandException("No output writer has been given for the command.");
            }

            this.OnRun();
        }

        /// <summary>
        /// Initializes the command from settings on the command line.
        /// </summary>
        /// <param name="options">The options.</param>
        public void Initialize(CommandOptionCollection options)
        {
            // if not displaying help load the implementation.
            this.OnInitialize(options);
        }

        /// <summary>
        ///    Subclasses implement this method for the run implementation.
        /// </summary>
        protected abstract void OnRun();

        /// <summary>
        ///    Subclasses implement this method for the load implementation.
        /// </summary>
        /// <param name="options">
        ///    Command line options.
        /// </param>
        protected virtual void OnInitialize(CommandOptionCollection options)
        {
        }

        /// <summary>
        ///    Dispose method used by Destructor and Dispose method.
        /// </summary>
        /// <param name="disposing">true to dispose managed and unmanaged objects, false to only dispose unmanaged objects.</param>
        protected virtual void Dispose(bool disposing)
        {
        }

        #region IDisposable Members

        /// <summary>
        ///    Dispose method used to implement IDisposable.
        /// </summary>
        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
