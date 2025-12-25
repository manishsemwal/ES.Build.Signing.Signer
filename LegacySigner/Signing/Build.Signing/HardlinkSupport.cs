// ----------------------------------------------------------------------------------------
// <copyright file="HardlinkSupport.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Runtime.InteropServices;
    using System.Text;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    public static class HardlinkSupport
    {
        internal static class NtKernel
        {
            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            public static extern IntPtr FindFirstFileNameW(
                string lpFileName,
                uint dwFlags,
                ref uint stringLength,
                StringBuilder fileName);

            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool FindNextFileNameW(
                IntPtr hFindStream,
                ref uint stringLength,
                StringBuilder fileName);

            [DllImport("kernel32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool FindClose(IntPtr fFindHandle);
        }

        /// <summary>
        /// Breaks hardlink on file
        /// </summary>
        /// <param name="fileName">Path to file to remove hardlink from</param>
        public static void BreakHardlink(string fileName)
        {
            // There is risk here as we're making the filename slightly longer
            string tempPath = LongPath.ChangeExtension(fileName, LongPath.GetExtension(fileName) + "brk");
            LongFile.Copy(fileName, tempPath, true);
            LongFile.Delete(fileName);
            LongFile.Move(tempPath, fileName);
        }

        /// <summary>
        /// Determines if a file is part of a hardlink set
        /// </summary>
        /// <param name="fileName">Path to file to test for hardlink</param>
        /// <returns>true is file is hardlinked, else false</returns>
        public static bool IsFileHardlinked(string fileName)
        {
            try
            {
                var details = LongFile.GetFileDetails(fileName);
                return details.NumberOfLinks > 1;
            }
            catch (Exception e)
            {
                Trace.TraceInformation("Getting hardlink status on file '{0}' threw exception '{1}'", fileName, e);
            }
            return false;
        }

        /// <summary>
        /// Gets the set of sibling hardlink file names
        /// </summary>
        /// <param name="fileName">Path to file to test for hardlink</param>
        /// <returns>true is file is hardlinked, else false</returns>
        public static List<string> HardlinkSiblings(string fileName)
        {
            List<string> result = new List<string>();
            var stringBuilder = new StringBuilder(256);
            var stringLength = (uint)stringBuilder.Capacity;

            var findHandle = NtKernel.FindFirstFileNameW(fileName, 0, ref stringLength, stringBuilder);
            if (findHandle.ToInt32() != -1)
            {
                do
                {
                    result.Add(LongPath.GetFullPath(stringBuilder.ToString()));
                    stringBuilder.Clear();
                } while (NtKernel.FindNextFileNameW(findHandle, ref stringLength, stringBuilder));
                NtKernel.FindClose(findHandle);
            }
            return result;
        }
    }
}
