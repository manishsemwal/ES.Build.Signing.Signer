using Microsoft.Internal.Windows.Tools.Build.Utilities;

using System;

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    class Program
    {

         /// <summary>
         ///     The public entry point for a command line tool
         /// </summary>
         /// <param name="args">arguments to the program</param>
         /// <returns>
         ///     Returns an exit code
         /// </returns>
         /// <remarks>
         ///     This one like method is how the standard command line parser
         ///     feature is used.  All real work happens there and in the Run()
         ///     method above.  One should not do anything else within Main()
         ///     other than what is needed to create the object and run the
         ///     parser with the given arguments.
         /// </remarks>
        static int Main(string[] args)
        {
            return OptionsParser.Execute<
                CabResign,
                InfResign
            >(args);
        }
    }
}