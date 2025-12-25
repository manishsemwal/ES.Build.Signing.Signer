// <copyright file="Program.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace SignCertInstaller.AdminHelper;

internal class Program
{
    static int Main(string[] args)
    {
        try
        {
            return AdminHelperCommand.Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"An error occurred: {ex.Message}");
            return 1;
        }
    }
}